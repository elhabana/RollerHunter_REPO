using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class EnemyChase : MonoBehaviour, IPooledObjectLifecycle
{
    private static readonly List<EnemyChase> ActiveEnemyChases = new List<EnemyChase>();

    private enum ChaseTargetKind
    {
        None,
        Player,
        Building
    }

    [Header("References")]
    [SerializeField] private EnemyDetection detectionRange;
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private Rigidbody rb;
    [SerializeField] private EnemyConfig enemyConfig;
    [SerializeField] private DefendableBuilding targetBuilding;

    [Header("Chase")]
    [SerializeField] private float updateRate = 0.05f;
    [SerializeField] private float stopDistance = 1.5f;
    [SerializeField] private float navMeshRecoveryRadius = 1.5f;
    [SerializeField] private float fallbackTargetRefreshInterval = 0.5f;

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 8f;
    [SerializeField] private float destinationRefreshDistance = 0.35f;

    [Header("Open Space Preference")]
    [SerializeField] private bool preferOpenSpaces = true;
    [SerializeField] private float openSpaceSearchRadius = 5f;
    [SerializeField] private float openSpaceMinClearance = 2.25f;
    [SerializeField] private int openSpaceCandidateSamples = 12;
    [SerializeField] private int openSpaceProbeCount = 8;
    [SerializeField] private float openSpaceRepathInterval = 0.25f;

    [Header("Spawn Return")]
    [SerializeField] private float spawnReturnArrivalDistance = 1.2f;
    [SerializeField] private float spawnReturnRepathInterval = 0.5f;

    [Header("Stuck Recovery")]
    [SerializeField] private float stuckCheckInterval = 0.5f;
    [SerializeField] private float stuckVelocityThreshold = 0.15f;
    [SerializeField] private float stuckDistanceEpsilon = 0.2f;
    [SerializeField] private float stuckRepathDelay = 1.5f;
    [SerializeField] private float stuckRedirectSearchRadius = 4f;
    [SerializeField] private int stuckRedirectCandidateSamples = 12;

    [Header("Hit Recoil")]
    [SerializeField] private float hitRecoilDistance = 2f;
    [SerializeField] private float hitRetreatDuration = 0.6f;

    private float nextUpdateTime;
    private float nextFallbackTargetResolveTime;
    private float retreatUntilTime;
    private float alertUntilTime;
    private float nextOpenSpaceResolveTime;
    private Vector3 retreatDestination;
    private Vector3 lastRequestedDestination;
    private Vector3 lastRawDestination;
    private Vector3 spawnReturnDestination;
    private Vector3 lastStuckCheckPosition;
    private NavMeshPath openSpacePath;
    private NavMeshPath destinationValidationPath;
    private float baseAgentSpeed;
    private float appliedDifficultySpeedMultiplier = 1f;
    private float stuckElapsedTime;
    private float nextStuckCheckTime;
    private float nextStuckRepathTime;
    private bool hasRequestedDestination;
    private bool hasResolvedOpenSpaceDestination;
    private bool isReturningToSpawn;
    private PlayerHealth forcedPlayerTarget;
    private ChaseTargetKind activeTargetKind;
    private Transform activeTargetTransform;
    private SpawnPoint spawnReturnPoint;
    private EnemySpawnFeedback spawnReturnFeedback;

    public bool IsReturningToSpawn => isReturningToSpawn;

    private void Reset()
    {
        agent = GetComponent<NavMeshAgent>();
        rb = GetComponent<Rigidbody>();
    }

    private void Awake()
    {
        ApplyConfigIfAssigned();
        EnsureRuntimeReferences();

        if (agent != null)
        {
            agent.updatePosition = true;
            agent.updateRotation = false;
            baseAgentSpeed = agent.speed;
        }

        lastStuckCheckPosition = FlattenPosition(transform.position);

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }

    private void OnEnable()
    {
        if (!ActiveEnemyChases.Contains(this))
        {
            ActiveEnemyChases.Add(this);
        }
    }

    private void OnDisable()
    {
        ActiveEnemyChases.Remove(this);
    }

    public void OnSpawnedFromPool()
    {
        EnsureRuntimeReferences();
        ResetRuntimeState();

        if (agent != null)
        {
            agent.updatePosition = true;
            agent.updateRotation = false;

            if (baseAgentSpeed <= 0f)
            {
                baseAgentSpeed = agent.speed;
            }

            appliedDifficultySpeedMultiplier = 1f;
            agent.speed = baseAgentSpeed;
            ClearPath();
        }
    }

    public void OnReleasedToPool()
    {
        EnsureRuntimeReferences();
        ClearPath();
        ResetRuntimeState();
    }

    public static void GetActiveChases(List<EnemyChase> results)
    {
        if (results == null)
            return;

        results.Clear();

        for (int i = 0; i < ActiveEnemyChases.Count; i++)
        {
            EnemyChase enemyChase = ActiveEnemyChases[i];

            if (enemyChase == null || !enemyChase.isActiveAndEnabled)
                continue;

            results.Add(enemyChase);
        }
    }

    public void ApplySpeedMultiplier(float multiplier)
    {
        if (multiplier <= 0f || agent == null)
            return;

        if (baseAgentSpeed <= 0f)
        {
            baseAgentSpeed = agent.speed;
        }

        appliedDifficultySpeedMultiplier = multiplier;
        agent.speed = baseAgentSpeed * appliedDifficultySpeedMultiplier;
    }

    private void OnValidate()
    {
        ApplyConfigIfAssigned();
        NormalizeOpenSpaceSettings();
    }

    private void Update()
    {
        if (agent == null)
            return;

        if (!agent.isOnNavMesh && !TryRecoverToNavMesh())
            return;

        if (isReturningToSpawn)
        {
            UpdateSpawnReturn();
            return;
        }

        PlayerHealth playerTarget = ResolvePlayerTarget();

        if (playerTarget != null)
        {
            UpdateChase(playerTarget.transform, ChaseTargetKind.Player, true);
            return;
        }

        DefendableBuilding buildingTarget = ResolveBuildingTarget();

        if (buildingTarget != null)
        {
            UpdateChase(buildingTarget.transform, ChaseTargetKind.Building, true);
            return;
        }

        SetActiveTarget(ChaseTargetKind.None, null);
        ClearPath();
    }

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
        nextUpdateTime = 0f;
        ClearPath();
        agent.stoppingDistance = 0f;
        RequestDestination(retreatDestination, true, true);
    }

    public void SetTargetBuilding(DefendableBuilding building)
    {
        targetBuilding = building != null && !building.IsDestroyed ? building : null;
        isReturningToSpawn = false;
        nextUpdateTime = 0f;
        ResetDestinationState();
    }

    public void ForceAggroOnPlayer(PlayerHealth playerTarget, float duration)
    {
        if (playerTarget == null || playerTarget.IsDead)
            return;

        isReturningToSpawn = false;
        forcedPlayerTarget = playerTarget;
        alertUntilTime = Mathf.Max(alertUntilTime, Time.time + Mathf.Max(0f, duration));
        nextUpdateTime = 0f;
        ResetDestinationState();
    }

    public DefendableBuilding GetTargetBuilding()
    {
        return targetBuilding != null && !targetBuilding.IsDestroyed ? targetBuilding : null;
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

        nextUpdateTime = Time.time + updateRate;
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

    private DefendableBuilding ResolveTargetBuildingFromTransform(Transform target)
    {
        if (targetBuilding != null && !targetBuilding.IsDestroyed && targetBuilding.transform == target)
            return targetBuilding;

        DefendableBuilding building = target.GetComponent<DefendableBuilding>();

        if (building != null && !building.IsDestroyed)
            return building;

        building = target.GetComponentInParent<DefendableBuilding>();

        if (building != null && !building.IsDestroyed)
            return building;

        building = target.GetComponentInChildren<DefendableBuilding>();

        return building != null && !building.IsDestroyed ? building : null;
    }

    private float ResolveBuildingApproachDistance()
    {
        float agentRadius = agent != null ? agent.radius : 0.5f;
        return Mathf.Max(agentRadius + 0.25f, stopDistance * 0.5f);
    }

    private float ResolveStoppingDistance(ChaseTargetKind targetKind)
    {
        if (targetKind == ChaseTargetKind.Building)
            return Mathf.Min(stopDistance, 0.35f);

        return stopDistance;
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

        nextUpdateTime = Time.time + updateRate;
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

        nextUpdateTime = Time.time + spawnReturnRepathInterval;
        RequestDestination(spawnReturnDestination, false, false);
    }

    private PlayerHealth ResolvePlayerTarget()
    {
        if (forcedPlayerTarget != null)
        {
            if (forcedPlayerTarget.IsDead || Time.time > alertUntilTime)
            {
                forcedPlayerTarget = null;
            }
            else
            {
                return forcedPlayerTarget;
            }
        }

        PlayerHealth detectedTarget = detectionRange != null ? detectionRange.CurrentTarget : null;
        if (detectedTarget != null && !detectedTarget.IsDead)
            return detectedTarget;

        detectionRange?.ClearCurrentTarget();
        return null;
    }

    private DefendableBuilding ResolveBuildingTarget()
    {
        if (targetBuilding == null)
            return ResolveFallbackBuildingTarget();

        if (!targetBuilding.IsDestroyed)
            return targetBuilding;

        targetBuilding = null;
        return ResolveFallbackBuildingTarget();
    }

    private DefendableBuilding ResolveFallbackBuildingTarget()
    {
        if (targetBuilding != null && !targetBuilding.IsDestroyed)
            return targetBuilding;

        if (Time.time < nextFallbackTargetResolveTime && activeTargetKind != ChaseTargetKind.Player)
            return null;

        nextFallbackTargetResolveTime = Time.time + fallbackTargetRefreshInterval;
        DefendableBuilding[] buildings = FindObjectsByType<DefendableBuilding>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        DefendableBuilding nearestBuilding = null;
        float nearestSqrDistance = float.MaxValue;

        for (int i = 0; i < buildings.Length; i++)
        {
            DefendableBuilding building = buildings[i];

            if (building == null || building.IsDestroyed)
                continue;

            float sqrDistance = (building.transform.position - transform.position).sqrMagnitude;
            if (sqrDistance >= nearestSqrDistance)
                continue;

            nearestBuilding = building;
            nearestSqrDistance = sqrDistance;
        }

        targetBuilding = nearestBuilding;
        return targetBuilding;
    }

    private bool SetActiveTarget(ChaseTargetKind targetKind, Transform target)
    {
        if (activeTargetKind == targetKind && activeTargetTransform == target)
            return false;

        activeTargetKind = targetKind;
        activeTargetTransform = target;
        nextUpdateTime = 0f;
        ResetDestinationState();
        return targetKind != ChaseTargetKind.None && target != null;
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

        nextOpenSpaceResolveTime = Time.time + openSpaceRepathInterval;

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

    private void RotateTowardsMovementOrTarget(Transform target)
    {
        Vector3 desiredVelocity = agent.desiredVelocity;
        desiredVelocity.y = 0f;

        if (desiredVelocity.sqrMagnitude > 0.01f)
        {
            RotateTowardsDirection(desiredVelocity.normalized);
            return;
        }

        RotateTowardsTarget(target);
    }

    private void RotateTowardsTarget(Transform target)
    {
        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
            return;

        RotateTowardsDirection(direction.normalized);
    }

    private void RotateTowardsVelocity()
    {
        Vector3 direction = agent.desiredVelocity;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
            return;

        RotateTowardsDirection(direction.normalized);
    }

    private void RotateTowardsDirection(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.01f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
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

    private void EnsureRuntimeReferences()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (detectionRange == null)
        {
            detectionRange = GetComponentInChildren<EnemyDetection>(true);
        }

        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }

        if (openSpacePath == null)
        {
            openSpacePath = new NavMeshPath();
        }

        if (destinationValidationPath == null)
        {
            destinationValidationPath = new NavMeshPath();
        }
    }

    private void ResetRuntimeState()
    {
        nextUpdateTime = 0f;
        nextFallbackTargetResolveTime = 0f;
        retreatUntilTime = 0f;
        alertUntilTime = 0f;
        nextOpenSpaceResolveTime = 0f;
        retreatDestination = Vector3.zero;
        lastRequestedDestination = Vector3.zero;
        lastRawDestination = Vector3.zero;
        spawnReturnDestination = Vector3.zero;
        lastStuckCheckPosition = FlattenPosition(transform.position);
        spawnReturnPoint = null;
        spawnReturnFeedback = null;
        stuckElapsedTime = 0f;
        nextStuckCheckTime = 0f;
        nextStuckRepathTime = 0f;
        hasRequestedDestination = false;
        hasResolvedOpenSpaceDestination = false;
        isReturningToSpawn = false;
        forcedPlayerTarget = null;
        activeTargetKind = ChaseTargetKind.None;
        activeTargetTransform = null;
    }

    private void ApplyConfigIfAssigned()
    {
        if (enemyConfig == null)
            return;

        updateRate = enemyConfig.updateRate;
        stopDistance = enemyConfig.stopDistance;
        navMeshRecoveryRadius = enemyConfig.navMeshRecoveryRadius;
        rotationSpeed = enemyConfig.rotationSpeed;
        destinationRefreshDistance = enemyConfig.destinationRefreshDistance;
        preferOpenSpaces = enemyConfig.preferOpenSpaces;
        openSpaceSearchRadius = enemyConfig.openSpaceSearchRadius;
        openSpaceMinClearance = enemyConfig.openSpaceMinClearance;
        openSpaceCandidateSamples = enemyConfig.openSpaceCandidateSamples;
        openSpaceProbeCount = enemyConfig.openSpaceProbeCount;
        openSpaceRepathInterval = enemyConfig.openSpaceRepathInterval;
        hitRecoilDistance = enemyConfig.hitRecoilDistance;
        hitRetreatDuration = enemyConfig.hitRetreatDuration;
        NormalizeOpenSpaceSettings();
    }

    private void NormalizeOpenSpaceSettings()
    {
        updateRate = Mathf.Max(0.01f, updateRate);
        stopDistance = Mathf.Max(0f, stopDistance);
        navMeshRecoveryRadius = Mathf.Max(0.1f, navMeshRecoveryRadius);
        fallbackTargetRefreshInterval = Mathf.Max(0.05f, fallbackTargetRefreshInterval);
        destinationRefreshDistance = Mathf.Max(0.01f, destinationRefreshDistance);
        openSpaceSearchRadius = Mathf.Max(0f, openSpaceSearchRadius);
        openSpaceMinClearance = Mathf.Max(0.1f, openSpaceMinClearance);
        openSpaceCandidateSamples = Mathf.Clamp(openSpaceCandidateSamples, 1, 32);
        openSpaceProbeCount = Mathf.Clamp(openSpaceProbeCount, 4, 16);
        openSpaceRepathInterval = Mathf.Max(0f, openSpaceRepathInterval);
        spawnReturnArrivalDistance = Mathf.Max(0.1f, spawnReturnArrivalDistance);
        spawnReturnRepathInterval = Mathf.Max(0.05f, spawnReturnRepathInterval);
        stuckCheckInterval = Mathf.Max(0.1f, stuckCheckInterval);
        stuckVelocityThreshold = Mathf.Max(0.01f, stuckVelocityThreshold);
        stuckDistanceEpsilon = Mathf.Max(0.01f, stuckDistanceEpsilon);
        stuckRepathDelay = Mathf.Max(stuckCheckInterval, stuckRepathDelay);
        stuckRedirectSearchRadius = Mathf.Max(0.5f, stuckRedirectSearchRadius);
        stuckRedirectCandidateSamples = Mathf.Clamp(stuckRedirectCandidateSamples, 4, 32);
    }

    private Vector3 FlattenPosition(Vector3 position)
    {
        position.y = 0f;
        return position;
    }
}
