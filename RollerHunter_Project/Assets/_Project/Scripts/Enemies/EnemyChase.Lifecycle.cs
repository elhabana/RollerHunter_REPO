using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public partial class EnemyChase
{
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
        StaggerNextNavigationChecks();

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
        nextUpdateTime = Time.time + ResolveInitialRepathJitter();
        nextFallbackTargetResolveTime = nextUpdateTime;
        retreatUntilTime = 0f;
        alertUntilTime = 0f;
        nextOpenSpaceResolveTime = nextUpdateTime;
        retreatDestination = Vector3.zero;
        lastRequestedDestination = Vector3.zero;
        lastRawDestination = Vector3.zero;
        spawnReturnDestination = Vector3.zero;
        lastStuckCheckPosition = FlattenPosition(transform.position);
        spawnReturnPoint = null;
        spawnReturnFeedback = null;
        stuckElapsedTime = 0f;
        nextStuckCheckTime = nextUpdateTime;
        nextStuckRepathTime = nextUpdateTime;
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
        initialRepathJitter = Mathf.Max(initialRepathJitter, enemyConfig.updateRate * 3f);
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
        initialRepathJitter = Mathf.Max(0f, initialRepathJitter);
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

    private float ResolveInitialRepathJitter()
    {
        if (initialRepathJitter <= 0f)
            return 0f;

        return Random.Range(0f, initialRepathJitter);
    }

    private void StaggerNextNavigationChecks()
    {
        float jitter = ResolveInitialRepathJitter();

        if (jitter <= 0f)
            return;

        float staggeredTime = Time.time + jitter;
        nextUpdateTime = Mathf.Max(nextUpdateTime, staggeredTime);
        nextFallbackTargetResolveTime = Mathf.Max(nextFallbackTargetResolveTime, staggeredTime);
        nextOpenSpaceResolveTime = Mathf.Max(nextOpenSpaceResolveTime, staggeredTime);
        nextStuckCheckTime = Mathf.Max(nextStuckCheckTime, staggeredTime);
        nextStuckRepathTime = Mathf.Max(nextStuckRepathTime, staggeredTime);
    }
}
