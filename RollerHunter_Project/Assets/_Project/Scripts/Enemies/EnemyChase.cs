using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class EnemyChase : MonoBehaviour, IPooledObjectLifecycle
{
    private static readonly List<EnemyChase> ActiveEnemyChases = new List<EnemyChase>();

    public enum TacticalRole
    {
        Assault,
        Support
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

    [Header("Roaming")]
    [SerializeField] private bool roamWhenIdle = true;
    [SerializeField] private float roamRadius = 12f;
    [SerializeField] private float roamArrivalDistance = 1f;
    [SerializeField] private Vector2 roamPauseRange = new Vector2(0.5f, 1.5f);
    [SerializeField] private float controlledIdleRadius = 4f;
    [SerializeField] private float controlledIdlePause = 1.5f;

    [Header("Support")]
    [SerializeField] private float supportHoldDistance = 2f;
    [SerializeField] private float supportPointTolerance = 1.2f;
    [SerializeField] private float supportOrbitRadius = 2.5f;
    [SerializeField] private float supportRepathInterval = 0.75f;
    [SerializeField] private float supportPlayerFlankDistance = 4f;
    [SerializeField] private float supportPlayerFlankRefreshInterval = 0.5f;

    [Header("Assault")]
    [SerializeField] private float assaultHoldDistance = 1.5f;
    [SerializeField] private float assaultAnchorTolerance = 1.75f;
    [SerializeField] private float assaultOrbitRadius = 2f;
    [SerializeField] private float assaultRepathInterval = 0.6f;

    [Header("Spawn Return")]
    [SerializeField] private float spawnReturnArrivalDistance = 1.2f;
    [SerializeField] private float spawnReturnRepathInterval = 0.5f;

    [Header("Alert")]
    [SerializeField] private float alertChaseDuration = 6f;

    [Header("Hit Recoil")]
    [SerializeField] private float hitRecoilDistance = 2f;
    [SerializeField] private float hitRetreatDuration = 0.6f;

    private float nextUpdateTime;
    private float nextRoamTime;
    private float retreatUntilTime;
    private float nextSupportRefreshTime;
    private float nextAssaultRefreshTime;
    private float alertUntilTime;
    private Vector3 roamOrigin;
    private Vector3 retreatDestination;
    private Vector3 lastRequestedDestination;
    private Vector3 lastRawDestination;
    private Vector3 supportPosition;
    private Vector3 controlledIdleCenter;
    private NavMeshPath openSpacePath;
    private float nextOpenSpaceResolveTime;
    private float baseAgentSpeed;
    private float appliedDifficultySpeedMultiplier = 1f;
    private bool hasRequestedDestination;
    private bool hasResolvedOpenSpaceDestination;
    private bool hasSupportPosition;
    private bool isInControlledIdle;
    private bool isReturningToSpawn;
    private TacticalRole tacticalRole = TacticalRole.Assault;
    private TacticalRole roleBeforeForcedAggro = TacticalRole.Assault;
    private PlayerHealth forcedPlayerTarget;
    private Vector3 spawnReturnDestination;
    private SpawnPoint spawnReturnPoint;
    private EnemySpawnFeedback spawnReturnFeedback;

    private void Reset()
    {
        agent = GetComponent<NavMeshAgent>();
        rb = GetComponent<Rigidbody>();
    }

    private void Awake()
    {
        ApplyConfigIfAssigned();

        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (agent != null)
        {
            agent.updatePosition = true;
            agent.updateRotation = false;
            baseAgentSpeed = agent.speed;
        }

        openSpacePath = new NavMeshPath();

        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        roamOrigin = transform.position;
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
        roamOrigin = transform.position;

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

            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.ResetPath();
            }
        }
    }

    public void OnReleasedToPool()
    {
        EnsureRuntimeReferences();

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
        }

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

        PlayerHealth target = ResolvePlayerTarget();

        if (target != null && !target.IsDead)
        {
            UpdatePlayerChase(target.transform);
            return;
        }

        if (targetBuilding == null || targetBuilding.IsDestroyed)
        {
            if (isInControlledIdle)
            {
                UpdateControlledIdle();
                return;
            }

            UpdateRoaming();
            return;
        }

        UpdateAssaultBuildingChase();
    }

    private void UpdateRoaming()
    {
        if (!roamWhenIdle)
        {
            agent.ResetPath();
            return;
        }

        agent.stoppingDistance = 0f;

        if (agent.pathPending)
            return;

        if (HasReachedCurrentRoamDestination())
        {
            if (nextRoamTime <= 0f)
            {
                nextRoamTime = Time.time + Random.Range(roamPauseRange.x, roamPauseRange.y);
            }

            if (Time.time >= nextRoamTime)
            {
                TrySetNextRoamDestination();
            }

            return;
        }

        RotateTowardsVelocity();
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
        RequestDestination(retreatDestination, true);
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

    private bool HasReachedCurrentRoamDestination()
    {
        if (!agent.hasPath)
            return true;

        return agent.remainingDistance <= roamArrivalDistance;
    }

    private void TrySetNextRoamDestination()
    {
        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector2 randomCircle = Random.insideUnitCircle * roamRadius;
            Vector3 candidate = roamOrigin + new Vector3(randomCircle.x, 0f, randomCircle.y);

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, roamRadius, NavMesh.AllAreas))
                continue;

            RequestDestination(hit.position, true);
            nextRoamTime = 0f;
            return;
        }

        nextRoamTime = Time.time + 0.5f;
    }

    private void RequestControlledIdleDestination(bool force)
    {
        Vector3 idleCenter = controlledIdleCenter == Vector3.zero ? transform.position : controlledIdleCenter;

        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector2 randomCircle = Random.insideUnitCircle * controlledIdleRadius;
            Vector3 candidate = idleCenter + new Vector3(randomCircle.x, 0f, randomCircle.y);

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, controlledIdleRadius, NavMesh.AllAreas))
                continue;

            RequestDestination(hit.position, force);
            return;
        }

        RequestDestination(transform.position, force);
    }

    private void RotateTowardsTarget(Transform target)
    {
        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    private void RotateTowardsVelocity()
    {
        Vector3 direction = agent.desiredVelocity;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
            return;

        RotateTowardsDirection(direction.normalized);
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

        if (!NavMesh.SamplePosition(targetPosition, out NavMeshHit hit, hitRecoilDistance + 0.75f, NavMesh.AllAreas))
            return;

        retreatDestination = hit.position;
        retreatUntilTime = Time.time + hitRetreatDuration;
        nextUpdateTime = 0f;
        agent.ResetPath();
        agent.stoppingDistance = 0f;
        RequestDestination(retreatDestination, true);
    }

    public void SetTargetBuilding(DefendableBuilding building)
    {
        targetBuilding = building;
        isReturningToSpawn = false;

        if (targetBuilding != null)
        {
            isInControlledIdle = false;
        }
    }

    public void EnterControlledIdle(Vector3 regroupCenter)
    {
        controlledIdleCenter = regroupCenter == Vector3.zero ? transform.position : regroupCenter;
        isInControlledIdle = true;
        isReturningToSpawn = false;
        forcedPlayerTarget = null;
        targetBuilding = null;
        hasSupportPosition = false;
        hasRequestedDestination = false;
        hasResolvedOpenSpaceDestination = false;
        nextRoamTime = 0f;
        nextUpdateTime = 0f;
        RequestControlledIdleDestination(true);
    }

    public void ForceAggroOnPlayer(PlayerHealth playerTarget, float duration)
    {
        if (playerTarget == null || playerTarget.IsDead)
            return;

        isReturningToSpawn = false;
        if (forcedPlayerTarget == null)
        {
            roleBeforeForcedAggro = tacticalRole;
        }

        forcedPlayerTarget = playerTarget;
        tacticalRole = TacticalRole.Assault;
        hasSupportPosition = false;
        alertUntilTime = Mathf.Max(alertUntilTime, Time.time + Mathf.Max(0f, duration));
        nextUpdateTime = 0f;
        nextSupportRefreshTime = 0f;
    }

    public void SetTacticalRole(TacticalRole role, Vector3 supportAnchor, bool hasAnchor)
    {
        tacticalRole = role;
        hasSupportPosition = hasAnchor;
        supportPosition = supportAnchor;
        nextSupportRefreshTime = 0f;
        nextAssaultRefreshTime = 0f;
    }

    public DefendableBuilding GetTargetBuilding()
    {
        return targetBuilding;
    }

    public void BeginReturnToSpawnAndDespawn(Vector3 destination, SpawnPoint spawnPoint, EnemySpawnFeedback spawnFeedback)
    {
        isReturningToSpawn = true;
        isInControlledIdle = false;
        forcedPlayerTarget = null;
        targetBuilding = null;
        hasSupportPosition = false;
        hasRequestedDestination = false;
        hasResolvedOpenSpaceDestination = false;
        nextUpdateTime = 0f;
        nextSupportRefreshTime = 0f;
        nextAssaultRefreshTime = 0f;
        spawnReturnDestination = destination;
        spawnReturnPoint = spawnPoint;
        spawnReturnFeedback = spawnFeedback;
        RequestDestination(destination, true);
    }

    private void UpdatePlayerChase(Transform target)
    {
        if (Time.time < retreatUntilTime)
        {
            UpdateRetreat(target);
            return;
        }

        agent.stoppingDistance = stopDistance;
        RotateTowardsMovementOrTarget(target);

        if (Time.time < nextUpdateTime)
            return;

        nextUpdateTime = Time.time + updateRate;
        RequestDestination(target.position, false, false);
    }

    private void UpdateBuildingChase(Transform target)
    {
        agent.stoppingDistance = stopDistance;
        RotateTowardsMovementOrTarget(target);

        if (Time.time < nextUpdateTime)
            return;

        nextUpdateTime = Time.time + updateRate;
        RequestDestination(target.position, false);
    }

    private void UpdateAssaultBuildingChase()
    {
        if (targetBuilding == null)
        {
            UpdateRoaming();
            return;
        }

        if (!hasSupportPosition)
        {
            UpdateBuildingChase(targetBuilding.transform);
            return;
        }

        if (agent.pathPending)
            return;

        agent.stoppingDistance = assaultHoldDistance;

        Vector3 planarToAnchor = supportPosition - transform.position;
        planarToAnchor.y = 0f;

        if (planarToAnchor.sqrMagnitude <= assaultAnchorTolerance * assaultAnchorTolerance)
        {
            RotateTowardsTarget(targetBuilding.transform);

            if (Time.time >= nextAssaultRefreshTime)
            {
                nextAssaultRefreshTime = Time.time + assaultRepathInterval;
                Vector3 orbitPoint = GetAssaultOrbitPoint();
                RequestDestination(orbitPoint, true);
            }

            return;
        }

        RotateTowardsMovementOrTarget(targetBuilding.transform);

        if (Time.time < nextUpdateTime)
            return;

        nextUpdateTime = Time.time + updateRate;
        RequestDestination(supportPosition, false);
    }

    private void UpdateSupportPlayerChase(Transform target)
    {
        agent.stoppingDistance = stopDistance;
        RotateTowardsMovementOrTarget(target);

        if (Time.time < nextSupportRefreshTime)
            return;

        nextSupportRefreshTime = Time.time + supportPlayerFlankRefreshInterval;
        Vector3 flankDestination = GetFlankDestinationAroundPlayer(target);
        RequestDestination(flankDestination, true);
    }

    private void UpdateSupportPositioning()
    {
        if (!hasSupportPosition)
        {
            UpdateBuildingChase(targetBuilding.transform);
            return;
        }

        if (agent.pathPending)
            return;

        agent.stoppingDistance = supportHoldDistance;

        Vector3 planarToSupport = supportPosition - transform.position;
        planarToSupport.y = 0f;

        if (planarToSupport.sqrMagnitude <= supportPointTolerance * supportPointTolerance)
        {
            RotateTowardsTarget(targetBuilding.transform);

            if (Time.time >= nextSupportRefreshTime)
            {
                nextSupportRefreshTime = Time.time + supportRepathInterval;
                Vector3 orbitPoint = GetSupportOrbitPoint();
                RequestDestination(orbitPoint, true);
            }

            return;
        }

        RotateTowardsMovementOrTarget(targetBuilding.transform);

        if (Time.time < nextUpdateTime)
            return;

        nextUpdateTime = Time.time + updateRate;
        RequestDestination(supportPosition, false);
    }

    private void UpdateControlledIdle()
    {
        agent.stoppingDistance = 0f;

        if (agent.pathPending)
            return;

        if (HasReachedCurrentRoamDestination())
        {
            if (nextRoamTime <= 0f)
            {
                nextRoamTime = Time.time + controlledIdlePause;
            }

            Vector3 directionToCenter = controlledIdleCenter - transform.position;
            directionToCenter.y = 0f;

            if (directionToCenter.sqrMagnitude > 0.01f)
            {
                RotateTowardsDirection(directionToCenter.normalized);
            }

            if (Time.time >= nextRoamTime)
            {
                RequestControlledIdleDestination(true);
                nextRoamTime = 0f;
            }

            return;
        }

        RotateTowardsVelocity();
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

        if (Time.time < nextUpdateTime)
            return;

        nextUpdateTime = Time.time + spawnReturnRepathInterval;
        RequestDestination(spawnReturnDestination, false);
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

    private void RequestDestination(Vector3 destination, bool force)
    {
        RequestDestination(destination, force, true);
    }

    private void RequestDestination(Vector3 destination, bool force, bool resolveOpenSpace)
    {
        Vector3 requestedDestination = destination;

        if (!force && hasRequestedDestination)
        {
            float sqrDistance = (destination - lastRequestedDestination).sqrMagnitude;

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

        agent.SetDestination(destination);
        lastRawDestination = requestedDestination;
        lastRequestedDestination = destination;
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

        Vector3 bestPoint = baseHit.position;
        float baseScore = ScoreOpenSpaceCandidate(baseHit.position, destination, false);
        float bestScore = baseScore;
        bool foundWideCandidate = baseScore >= openSpaceMinClearance;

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

            float score = ScoreOpenSpaceCandidate(hit.position, destination, true);

            if (score < openSpaceMinClearance || score <= bestScore)
                continue;

            bestPoint = hit.position;
            bestScore = score;
            foundWideCandidate = true;
        }

        hasResolvedOpenSpaceDestination = true;
        return foundWideCandidate ? bestPoint : baseHit.position;
    }

    private float ScoreOpenSpaceCandidate(Vector3 point, Vector3 requestedDestination, bool requireCompletePath)
    {
        if (requireCompletePath && !HasCompletePath(point))
            return float.MinValue;

        int probeCount = Mathf.Max(4, openSpaceProbeCount);
        float totalClearance = 0f;
        float minClearance = float.MaxValue;

        for (int i = 0; i < probeCount; i++)
        {
            float angle = (360f / probeCount) * i;
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            float probeDistance = Mathf.Max(openSpaceMinClearance, openSpaceSearchRadius);
            Vector3 probeTarget = point + direction * probeDistance;
            float clearance = probeDistance;

            if (NavMesh.Raycast(point, probeTarget, out NavMeshHit hit, GetAreaMask()))
            {
                clearance = Mathf.Max(0f, Vector3.Distance(point, hit.position));
            }

            totalClearance += clearance;
            minClearance = Mathf.Min(minClearance, clearance);
        }

        float averageClearance = totalClearance / probeCount;
        float destinationPenalty = Vector3.Distance(point, requestedDestination) * 0.15f;
        return (averageClearance * 0.75f) + (minClearance * 0.25f) - destinationPenalty;
    }

    private bool HasCompletePath(Vector3 destination)
    {
        if (agent == null || openSpacePath == null)
            return true;

        if (!agent.CalculatePath(destination, openSpacePath))
            return false;

        return openSpacePath.status == NavMeshPathStatus.PathComplete;
    }

    private int GetAreaMask()
    {
        return agent != null ? agent.areaMask : NavMesh.AllAreas;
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

    private Vector3 GetSupportOrbitPoint()
    {
        if (targetBuilding == null)
            return supportPosition;

        Vector3 directionToBuilding = targetBuilding.transform.position - supportPosition;
        directionToBuilding.y = 0f;

        if (directionToBuilding.sqrMagnitude < 0.01f)
        {
            directionToBuilding = transform.forward;
            directionToBuilding.y = 0f;
        }

        Vector3 forward = directionToBuilding.normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        float lateralOffset = Random.Range(-supportOrbitRadius, supportOrbitRadius);
        Vector3 candidate = supportPosition + right * lateralOffset;

        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, supportOrbitRadius + 1f, NavMesh.AllAreas))
        {
            return hit.position;
        }

        return supportPosition;
    }

    private Vector3 GetAssaultOrbitPoint()
    {
        if (targetBuilding == null)
            return supportPosition;

        Vector3 directionToBuilding = targetBuilding.transform.position - supportPosition;
        directionToBuilding.y = 0f;

        if (directionToBuilding.sqrMagnitude < 0.01f)
        {
            directionToBuilding = transform.forward;
            directionToBuilding.y = 0f;
        }

        Vector3 forward = directionToBuilding.normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        float lateralOffset = Random.Range(-assaultOrbitRadius, assaultOrbitRadius);
        Vector3 candidate = supportPosition + right * lateralOffset;

        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, assaultOrbitRadius + 1f, NavMesh.AllAreas))
        {
            return hit.position;
        }

        return supportPosition;
    }

    private Vector3 GetFlankDestinationAroundPlayer(Transform playerTarget)
    {
        if (playerTarget == null)
            return transform.position;

        Vector3 toPlayer = playerTarget.position - transform.position;
        toPlayer.y = 0f;

        if (toPlayer.sqrMagnitude < 0.01f)
        {
            toPlayer = transform.forward;
            toPlayer.y = 0f;
        }

        Vector3 forward = toPlayer.normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        float lateralSign = Random.value < 0.5f ? -1f : 1f;
        float lateralDistance = supportPlayerFlankDistance * Random.Range(0.75f, 1.25f);
        Vector3 candidate = playerTarget.position + right * lateralDistance * lateralSign - forward * (supportPlayerFlankDistance * 0.35f);

        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, supportPlayerFlankDistance + 2f, NavMesh.AllAreas))
        {
            return hit.position;
        }

        return playerTarget.position;
    }

    private PlayerHealth ResolvePlayerTarget()
    {
        if (forcedPlayerTarget != null)
        {
            if (forcedPlayerTarget.IsDead || Time.time > alertUntilTime)
            {
                forcedPlayerTarget = null;
                tacticalRole = roleBeforeForcedAggro;
            }
            else
            {
                return forcedPlayerTarget;
            }
        }

        PlayerHealth detectedTarget = detectionRange != null ? detectionRange.CurrentTarget : null;

        if (detectedTarget != null && !detectedTarget.IsDead)
        {
            return detectedTarget;
        }

        return null;
    }

    private void CompleteSpawnReturn()
    {
        isReturningToSpawn = false;
        agent.ResetPath();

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

    private void EnsureRuntimeReferences()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }

        if (openSpacePath == null)
        {
            openSpacePath = new NavMeshPath();
        }
    }

    private void ResetRuntimeState()
    {
        nextUpdateTime = 0f;
        nextRoamTime = 0f;
        retreatUntilTime = 0f;
        nextSupportRefreshTime = 0f;
        nextAssaultRefreshTime = 0f;
        alertUntilTime = 0f;
        nextOpenSpaceResolveTime = 0f;
        retreatDestination = Vector3.zero;
        lastRequestedDestination = Vector3.zero;
        lastRawDestination = Vector3.zero;
        supportPosition = Vector3.zero;
        controlledIdleCenter = Vector3.zero;
        spawnReturnDestination = Vector3.zero;
        spawnReturnPoint = null;
        spawnReturnFeedback = null;
        hasRequestedDestination = false;
        hasResolvedOpenSpaceDestination = false;
        hasSupportPosition = false;
        isInControlledIdle = false;
        isReturningToSpawn = false;
        tacticalRole = TacticalRole.Assault;
        roleBeforeForcedAggro = TacticalRole.Assault;
        forcedPlayerTarget = null;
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
        roamWhenIdle = enemyConfig.roamWhenIdle;
        roamRadius = enemyConfig.roamRadius;
        roamArrivalDistance = enemyConfig.roamArrivalDistance;
        roamPauseRange = enemyConfig.roamPauseRange;
        supportHoldDistance = enemyConfig.supportHoldDistance;
        supportPointTolerance = enemyConfig.supportPointTolerance;
        supportOrbitRadius = enemyConfig.supportOrbitRadius;
        supportRepathInterval = enemyConfig.supportRepathInterval;
        supportPlayerFlankDistance = enemyConfig.supportPlayerFlankDistance;
        supportPlayerFlankRefreshInterval = enemyConfig.supportPlayerFlankRefreshInterval;
        preferOpenSpaces = enemyConfig.preferOpenSpaces;
        openSpaceSearchRadius = enemyConfig.openSpaceSearchRadius;
        openSpaceMinClearance = enemyConfig.openSpaceMinClearance;
        openSpaceCandidateSamples = enemyConfig.openSpaceCandidateSamples;
        openSpaceProbeCount = enemyConfig.openSpaceProbeCount;
        openSpaceRepathInterval = enemyConfig.openSpaceRepathInterval;
        alertChaseDuration = enemyConfig.alertChaseDuration;
        hitRecoilDistance = enemyConfig.hitRecoilDistance;
        hitRetreatDuration = enemyConfig.hitRetreatDuration;
        NormalizeOpenSpaceSettings();
    }

    private void NormalizeOpenSpaceSettings()
    {
        updateRate = Mathf.Max(0.01f, updateRate);
        destinationRefreshDistance = Mathf.Max(0.01f, destinationRefreshDistance);
        openSpaceSearchRadius = Mathf.Max(0f, openSpaceSearchRadius);
        openSpaceMinClearance = Mathf.Max(0.1f, openSpaceMinClearance);
        openSpaceCandidateSamples = Mathf.Clamp(openSpaceCandidateSamples, 1, 32);
        openSpaceProbeCount = Mathf.Clamp(openSpaceProbeCount, 4, 16);
        openSpaceRepathInterval = Mathf.Max(0f, openSpaceRepathInterval);
    }
}
