using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public partial class EnemyChase
{
    private Vector3 ResolveOpenSpaceDestination(Vector3 destination, bool force)
    {
        if (!preferOpenSpaces || agent == null || !agent.isOnNavMesh || openSpaceSearchRadius <= 0f)
            return destination;

        if (!force && hasResolvedOpenSpaceDestination && Time.time < nextOpenSpaceResolveTime)
            return lastRequestedDestination;

        if (!force && hasResolvedOpenSpaceDestination)
        {
            float sqrRawDelta = (destination - lastRawDestination).sqrMagnitude;

            if (sqrRawDelta < destinationRefreshDistance * destinationRefreshDistance)
                return lastRequestedDestination;
        }

        nextOpenSpaceResolveTime = Time.time + openSpaceRepathInterval + ResolveSmallNavigationJitter();

        if (!NavMesh.SamplePosition(destination, out NavMeshHit baseHit, openSpaceSearchRadius, GetAreaMask()))
            return destination;

        float distanceToTarget = Vector3.Distance(transform.position, baseHit.position);
        float nearTargetDistance = Mathf.Max(stopDistance + agent.radius, openSpaceMinClearance);

        if (distanceToTarget <= nearTargetDistance && HasCompletePath(baseHit.position))
            return baseHit.position;

        Vector3 bestPoint = baseHit.position;
        float bestScore = ScoreOpenSpaceCandidate(baseHit.position, destination);
        bool foundWideCandidate = bestScore >= openSpaceMinClearance;
        int samples = Mathf.Max(1, openSpaceCandidateSamples);

        for (int i = 0; i < samples; i++)
        {
            float angle = (360f / samples) * i;
            float radiusT = samples == 1 ? 1f : (float)(i + 1) / samples;
            float radius = Mathf.Lerp(openSpaceMinClearance, openSpaceSearchRadius, radiusT);
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
            Vector3 candidate = destination + offset;

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, openSpaceSearchRadius, GetAreaMask()))
                continue;

            float score = ScoreOpenSpaceCandidate(hit.position, destination);

            if (score < openSpaceMinClearance || score <= bestScore)
                continue;

            bestPoint = hit.position;
            bestScore = score;
            foundWideCandidate = true;
        }

        hasResolvedOpenSpaceDestination = true;

        if (foundWideCandidate)
            return bestPoint;

        if (TryFindWidePathApproach(baseHit.position, out Vector3 approachPoint))
            return approachPoint;

        if (HasCompletePath(baseHit.position))
            return baseHit.position;

        return hasRequestedDestination ? lastRequestedDestination : destination;
    }

    private void UpdateStuckRecovery(Vector3 targetPosition, bool resolveOpenSpace)
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh || agent.pathPending)
            return;

        if (Time.time < nextStuckCheckTime)
            return;

        nextStuckCheckTime = Time.time + stuckCheckInterval;

        Vector3 currentPosition = transform.position;
        currentPosition.y = 0f;
        Vector3 planarTargetPosition = targetPosition;
        planarTargetPosition.y = 0f;

        float sqrDistanceToTarget = (planarTargetPosition - currentPosition).sqrMagnitude;
        float closeEnoughDistance = agent.stoppingDistance + Mathf.Max(agent.radius, 0.25f);

        if (sqrDistanceToTarget <= closeEnoughDistance * closeEnoughDistance)
        {
            stuckElapsedTime = 0f;
            return;
        }

        float movedDistance = Vector3.Distance(currentPosition, lastStuckCheckPosition);
        lastStuckCheckPosition = currentPosition;

        float remainingDistance = agent.remainingDistance;
        bool hasUsefulRemainingDistance = agent.hasPath &&
            !float.IsInfinity(remainingDistance) &&
            remainingDistance > closeEnoughDistance;

        Vector3 velocity = agent.velocity;
        velocity.y = 0f;

        Vector3 desiredVelocity = agent.desiredVelocity;
        desiredVelocity.y = 0f;

        bool wantsToMove = desiredVelocity.sqrMagnitude > stuckVelocityThreshold * stuckVelocityThreshold;
        bool isNotMoving = velocity.sqrMagnitude <= stuckVelocityThreshold * stuckVelocityThreshold &&
            movedDistance <= stuckDistanceEpsilon;
        bool hasBadPath = !agent.hasPath || agent.pathStatus == NavMeshPathStatus.PathInvalid;

        if (!hasBadPath && (!hasUsefulRemainingDistance || !wantsToMove || !isNotMoving))
        {
            stuckElapsedTime = 0f;
            return;
        }

        stuckElapsedTime += stuckCheckInterval;

        if (stuckElapsedTime < stuckRepathDelay || Time.time < nextStuckRepathTime)
            return;

        stuckElapsedTime = 0f;
        nextStuckRepathTime = Time.time + stuckRepathDelay;

        if (TryRedirectStuckEnemy(targetPosition, out Vector3 redirectDestination))
        {
            agent.SetDestination(redirectDestination);
            lastRawDestination = targetPosition;
            lastRequestedDestination = redirectDestination;
            hasRequestedDestination = true;
            hasResolvedOpenSpaceDestination = false;
            return;
        }

        ResetDestinationState();
        RequestDestination(targetPosition, true, resolveOpenSpace);
    }

    private bool TryRedirectStuckEnemy(Vector3 targetPosition, out Vector3 redirectDestination)
    {
        redirectDestination = Vector3.zero;

        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return false;

        Vector3 currentPosition = transform.position;
        currentPosition.y = 0f;

        Vector3 directionToTarget = targetPosition - currentPosition;
        directionToTarget.y = 0f;

        if (directionToTarget.sqrMagnitude < 0.01f)
            return false;

        Vector3 forward = directionToTarget.normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        float currentDistanceToTarget = directionToTarget.magnitude;
        float bestScore = float.MinValue;
        Vector3 bestPartialDestination = Vector3.zero;
        bool hasPartialDestination = false;
        int samples = Mathf.Clamp(stuckRedirectCandidateSamples, 4, 32);
        float searchRadius = Mathf.Max(stuckRedirectSearchRadius, agent.radius * 4f, 1f);

        for (int ring = 1; ring <= 3; ring++)
        {
            float ringRadius = searchRadius * ring / 3f;

            for (int i = 0; i < samples; i++)
            {
                float t = samples == 1 ? 0f : (float)i / (samples - 1);
                float sideOffset = Mathf.Lerp(-ringRadius, ringRadius, t);
                Vector3 candidate = currentPosition + (forward * ringRadius) + (right * sideOffset);

                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, ringRadius, GetAreaMask()))
                    continue;

                if (!agent.CalculatePath(hit.position, destinationValidationPath))
                    continue;

                Vector3 candidateOffsetToTarget = targetPosition - hit.position;
                candidateOffsetToTarget.y = 0f;
                float candidateDistanceToTarget = candidateOffsetToTarget.magnitude;

                if (candidateDistanceToTarget >= currentDistanceToTarget - stuckDistanceEpsilon)
                    continue;

                float score = currentDistanceToTarget - candidateDistanceToTarget;

                if (destinationValidationPath.status == NavMeshPathStatus.PathComplete)
                {
                    if (score <= bestScore)
                        continue;

                    bestScore = score;
                    redirectDestination = hit.position;
                    hasPartialDestination = true;
                    continue;
                }

                if (destinationValidationPath.status == NavMeshPathStatus.PathPartial && !hasPartialDestination)
                {
                    bestPartialDestination = hit.position;
                    hasPartialDestination = true;
                }
            }
        }

        if (bestScore > float.MinValue)
            return true;

        if (!hasPartialDestination)
            return false;

        redirectDestination = bestPartialDestination;
        return true;
    }

    private float ScoreOpenSpaceCandidate(Vector3 point, Vector3 requestedDestination)
    {
        if (!HasWideCompletePath(point))
            return float.MinValue;

        float averageClearance;
        float minClearance = MeasureNavMeshClearance(point, out averageClearance);
        float destinationPenalty = Vector3.Distance(point, requestedDestination) * 0.15f;
        return (averageClearance * 0.75f) + (minClearance * 0.25f) - destinationPenalty;
    }

    private bool HasWideCompletePath(Vector3 destination)
    {
        if (agent == null || openSpacePath == null)
            return true;

        if (!HasCompletePath(destination))
            return false;

        return IsPathWideEnough(openSpacePath);
    }

    private bool IsPathWideEnough(NavMeshPath path)
    {
        if (!preferOpenSpaces || path == null || path.corners == null || path.corners.Length == 0)
            return true;

        float requiredClearance = GetRequiredPathClearance();
        float ignoredStartDistance = Mathf.Max(agent != null ? agent.radius * 2f : 0f, 0.5f);
        float traveledDistance = 0f;
        Vector3 previousPoint = transform.position;

        for (int cornerIndex = 0; cornerIndex < path.corners.Length; cornerIndex++)
        {
            Vector3 corner = path.corners[cornerIndex];
            float segmentLength = Vector3.Distance(previousPoint, corner);
            int steps = Mathf.Max(1, Mathf.CeilToInt(segmentLength / Mathf.Max(0.5f, requiredClearance * 0.5f)));

            for (int step = 1; step <= steps; step++)
            {
                float t = (float)step / steps;
                Vector3 samplePoint = Vector3.Lerp(previousPoint, corner, t);
                traveledDistance += segmentLength / steps;

                if (traveledDistance < ignoredStartDistance)
                    continue;

                if (MeasureMinimumNavMeshClearance(samplePoint) < requiredClearance)
                    return false;
            }

            previousPoint = corner;
        }

        return true;
    }

    private bool TryFindWidePathApproach(Vector3 destination, out Vector3 approachPoint)
    {
        approachPoint = transform.position;

        if (agent == null || openSpacePath == null || !agent.CalculatePath(destination, openSpacePath))
            return false;

        if (openSpacePath.status != NavMeshPathStatus.PathComplete)
            return false;

        float requiredClearance = GetRequiredPathClearance();
        float ignoredStartDistance = Mathf.Max(agent.radius * 2f, 0.5f);
        float traveledDistance = 0f;
        bool hasWidePoint = false;
        Vector3 previousPoint = transform.position;

        for (int cornerIndex = 0; cornerIndex < openSpacePath.corners.Length; cornerIndex++)
        {
            Vector3 corner = openSpacePath.corners[cornerIndex];
            float segmentLength = Vector3.Distance(previousPoint, corner);
            int steps = Mathf.Max(1, Mathf.CeilToInt(segmentLength / Mathf.Max(0.5f, requiredClearance * 0.5f)));

            for (int step = 1; step <= steps; step++)
            {
                float t = (float)step / steps;
                Vector3 samplePoint = Vector3.Lerp(previousPoint, corner, t);
                traveledDistance += segmentLength / steps;

                if (traveledDistance < ignoredStartDistance)
                    continue;

                if (MeasureMinimumNavMeshClearance(samplePoint) < requiredClearance)
                    return hasWidePoint;

                approachPoint = samplePoint;
                hasWidePoint = true;
            }

            previousPoint = corner;
        }

        return hasWidePoint;
    }

    private float MeasureNavMeshClearance(Vector3 point, out float averageClearance)
    {
        int probeCount = Mathf.Max(4, openSpaceProbeCount);
        float probeDistance = Mathf.Max(openSpaceMinClearance, openSpaceSearchRadius);
        float totalClearance = 0f;
        float minClearance = float.MaxValue;

        for (int i = 0; i < probeCount; i++)
        {
            float angle = (360f / probeCount) * i;
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Vector3 probeTarget = point + direction * probeDistance;
            float clearance = probeDistance;

            if (NavMesh.Raycast(point, probeTarget, out NavMeshHit hit, GetAreaMask()))
            {
                clearance = Mathf.Max(0f, Vector3.Distance(point, hit.position));
            }

            totalClearance += clearance;
            minClearance = Mathf.Min(minClearance, clearance);
        }

        averageClearance = totalClearance / probeCount;
        return minClearance;
    }

    private float MeasureMinimumNavMeshClearance(Vector3 point)
    {
        float averageClearance;
        return MeasureNavMeshClearance(point, out averageClearance);
    }

    private float GetRequiredPathClearance()
    {
        return Mathf.Max(0.1f, openSpaceMinClearance * 0.75f);
    }

    private int GetAreaMask()
    {
        return agent != null ? agent.areaMask : NavMesh.AllAreas;
    }
}
