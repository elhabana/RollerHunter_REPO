using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public partial class EnemyChase
{
    public void ApplyHitRecoil(Vector3 sourcePosition)
    {
        if (agent == null || !agent.isOnNavMesh || hitRecoilDistance <= 0f)
            return;

        Vector3 directionToSource = sourcePosition - transform.position;
        directionToSource.y = 0f;

        if (directionToSource.sqrMagnitude < 0.001f)
            return;

        Vector3 forwardToSource = directionToSource.normalized;
        Vector3 lateralDirection = Vector3.Cross(Vector3.up, forwardToSource).normalized;
        float lateralSign = Random.value < 0.5f ? -1f : 1f;
        Vector3 targetPosition = transform.position + (lateralDirection * lateralSign * hitRecoilDistance);

        if (!NavMesh.SamplePosition(targetPosition, out NavMeshHit hit, hitRecoilDistance + 0.75f, GetAreaMask()))
            return;

        retreatDestination = hit.position;
        retreatUntilTime = Time.time + hitRetreatDuration;
        nextUpdateTime = Time.time;
        ClearPath();
        agent.stoppingDistance = 0f;
        RequestDestination(retreatDestination, true, true);
    }

    public void BeginReturnToSpawnAndDespawn(Vector3 destination, SpawnPoint spawnPoint, EnemySpawnFeedback spawnFeedback)
    {
        isReturningToSpawn = true;
        forcedPlayerTarget = null;
        targetBuilding = null;
        SetActiveTarget(ChaseTargetKind.None, null);
        ResetDestinationState();
        nextUpdateTime = 0f;
        spawnReturnDestination = destination;
        spawnReturnPoint = spawnPoint;
        spawnReturnFeedback = spawnFeedback;
        RequestDestination(destination, true, false);
    }

    private void UpdateChase(Transform target, ChaseTargetKind targetKind, bool resolveOpenSpace)
    {
        if (target == null)
            return;

        bool targetChanged = SetActiveTarget(targetKind, target);

        if (Time.time < retreatUntilTime)
        {
            UpdateRetreat(target);
            return;
        }

        Vector3 chaseDestination = ResolveChaseDestination(target, targetKind);
        bool shouldResolveOpenSpace = resolveOpenSpace && targetKind != ChaseTargetKind.Building;

        agent.stoppingDistance = ResolveStoppingDistance(targetKind);
        RotateTowardsMovementOrTarget(target);
        UpdateStuckRecovery(chaseDestination, shouldResolveOpenSpace);

        if (Time.time < nextUpdateTime)
            return;

        nextUpdateTime = Time.time + ResolveNextUpdateInterval();
        RequestDestination(chaseDestination, targetChanged, shouldResolveOpenSpace);
    }

    private Vector3 ResolveChaseDestination(Transform target, ChaseTargetKind targetKind)
    {
        if (target == null)
            return transform.position;

        if (targetKind != ChaseTargetKind.Building)
            return target.position;

        DefendableBuilding building = ResolveTargetBuildingFromTransform(target);

        if (building == null)
            return target.position;

        float desiredApproachDistance = ResolveBuildingApproachDistance();

        if (building.TryGetApproachPoint(transform.position, desiredApproachDistance, GetAreaMask(), out Vector3 approachPoint))
            return approachPoint;

        return target.position;
    }

    private void UpdateRetreat(Transform target)
    {
        agent.stoppingDistance = 0f;

        Vector3 directionFromTarget = transform.position - target.position;
        directionFromTarget.y = 0f;

        if (agent.desiredVelocity.sqrMagnitude > 0.01f)
        {
            RotateTowardsDirection(agent.desiredVelocity.normalized);
        }
        else if (directionFromTarget.sqrMagnitude > 0.01f)
        {
            RotateTowardsDirection(directionFromTarget.normalized);
        }

        if (Time.time < nextUpdateTime)
            return;

        nextUpdateTime = Time.time + ResolveNextUpdateInterval();
        RequestDestination(retreatDestination, true, true);
    }

    private void UpdateSpawnReturn()
    {
        agent.stoppingDistance = 0f;

        if (agent.pathPending)
            return;

        Vector3 planarToSpawn = spawnReturnDestination - transform.position;
        planarToSpawn.y = 0f;

        if (planarToSpawn.sqrMagnitude <= spawnReturnArrivalDistance * spawnReturnArrivalDistance)
        {
            CompleteSpawnReturn();
            return;
        }

        RotateTowardsVelocity();
        UpdateStuckRecovery(spawnReturnDestination, false);

        if (Time.time < nextUpdateTime)
            return;

        nextUpdateTime = Time.time + spawnReturnRepathInterval + ResolveSmallNavigationJitter();
        RequestDestination(spawnReturnDestination, false, false);
    }

    private bool TryRecoverToNavMesh()
    {
        if (!NavMesh.SamplePosition(transform.position, out NavMeshHit hit, navMeshRecoveryRadius, NavMesh.AllAreas))
            return false;

        bool warped = agent.Warp(hit.position);

        if (warped && rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        return warped;
    }

    private void RequestDestination(Vector3 destination, bool force, bool resolveOpenSpace)
    {
        Vector3 requestedDestination = destination;

        if (!force && hasRequestedDestination)
        {
            float sqrDistance = (destination - lastRawDestination).sqrMagnitude;

            if (sqrDistance < destinationRefreshDistance * destinationRefreshDistance)
                return;
        }

        if (resolveOpenSpace)
        {
            destination = ResolveOpenSpaceDestination(destination, force);
        }
        else
        {
            hasResolvedOpenSpaceDestination = false;
        }

        if (!TryResolveNavigableDestination(destination, out Vector3 navigableDestination))
            return;

        if (!agent.SetDestination(navigableDestination))
            return;

        lastRawDestination = requestedDestination;
        lastRequestedDestination = navigableDestination;
        hasRequestedDestination = true;
    }

    private bool TryResolveNavigableDestination(Vector3 destination, out Vector3 navigableDestination)
    {
        navigableDestination = destination;

        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return false;

        float sampleRadius = Mathf.Max(agent.radius * 2f, navMeshRecoveryRadius, openSpaceSearchRadius, 0.5f);

        if (!NavMesh.SamplePosition(destination, out NavMeshHit hit, sampleRadius, GetAreaMask()))
            return false;

        if (HasReachablePath(hit.position, destinationValidationPath))
        {
            navigableDestination = hit.position;
            return true;
        }

        if (TryFindReachableNearbyDestination(hit.position, sampleRadius, out navigableDestination))
            return true;

        if (hasRequestedDestination && HasReachablePath(lastRequestedDestination, destinationValidationPath))
        {
            navigableDestination = lastRequestedDestination;
            return true;
        }

        return false;
    }

    private bool TryFindReachableNearbyDestination(Vector3 center, float radius, out Vector3 reachableDestination)
    {
        reachableDestination = center;

        int samples = Mathf.Max(8, openSpaceCandidateSamples);
        float searchRadius = Mathf.Max(radius, agent != null ? agent.radius * 4f : 2f);
        Vector3 bestPartialDestination = Vector3.zero;
        bool hasPartialDestination = false;

        for (int ring = 1; ring <= 3; ring++)
        {
            float ringRadius = searchRadius * ring / 3f;

            for (int i = 0; i < samples; i++)
            {
                float angle = (360f / samples) * i;
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * ringRadius;
                Vector3 candidate = center + offset;

                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, ringRadius, GetAreaMask()))
                    continue;

                if (!agent.CalculatePath(hit.position, destinationValidationPath))
                    continue;

                if (destinationValidationPath.status == NavMeshPathStatus.PathComplete)
                {
                    reachableDestination = hit.position;
                    return true;
                }

                if (!hasPartialDestination && destinationValidationPath.status == NavMeshPathStatus.PathPartial)
                {
                    bestPartialDestination = hit.position;
                    hasPartialDestination = true;
                }
            }
        }

        if (!hasPartialDestination)
            return false;

        reachableDestination = bestPartialDestination;
        return true;
    }

    private bool HasCompletePath(Vector3 destination)
    {
        if (agent == null || openSpacePath == null)
            return true;

        if (!agent.CalculatePath(destination, openSpacePath))
            return false;

        return openSpacePath.status == NavMeshPathStatus.PathComplete;
    }

    private bool HasCompletePath(Vector3 destination, NavMeshPath path)
    {
        if (agent == null || path == null)
            return true;

        if (!agent.CalculatePath(destination, path))
            return false;

        return path.status == NavMeshPathStatus.PathComplete;
    }

    private bool HasReachablePath(Vector3 destination, NavMeshPath path)
    {
        if (agent == null || path == null)
            return true;

        if (!agent.CalculatePath(destination, path))
            return false;

        return path.status == NavMeshPathStatus.PathComplete ||
            path.status == NavMeshPathStatus.PathPartial;
    }

    private void CompleteSpawnReturn()
    {
        isReturningToSpawn = false;
        ClearPath();

        if (spawnReturnFeedback != null)
        {
            spawnReturnFeedback.PlaySpawnLikeFeedback(spawnReturnPoint, transform.position, transform.rotation);
        }

        GameObject owningEnemyObject = transform.root != null ? transform.root.gameObject : gameObject;
        PooledInstance pooledInstance = owningEnemyObject.GetComponent<PooledInstance>();

        if (pooledInstance != null)
        {
            pooledInstance.ReleaseNow();
        }
        else
        {
            Destroy(owningEnemyObject);
        }
    }

    private void ClearPath()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
        }

        hasRequestedDestination = false;
        hasResolvedOpenSpaceDestination = false;
    }

    private void ResetDestinationState()
    {
        hasRequestedDestination = false;
        hasResolvedOpenSpaceDestination = false;
        nextOpenSpaceResolveTime = 0f;
        lastRequestedDestination = Vector3.zero;
        lastRawDestination = Vector3.zero;
        lastStuckCheckPosition = FlattenPosition(transform.position);
        stuckElapsedTime = 0f;
        nextStuckCheckTime = 0f;
        nextStuckRepathTime = 0f;
    }

    private float ResolveNextUpdateInterval()
    {
        return updateRate + ResolveSmallNavigationJitter();
    }

    private float ResolveSmallNavigationJitter()
    {
        return updateRate > 0f ? Random.Range(0f, updateRate * 0.35f) : 0f;
    }
}
