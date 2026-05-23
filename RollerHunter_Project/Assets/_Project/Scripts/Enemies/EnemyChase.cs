using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public partial class EnemyChase : MonoBehaviour, IPooledObjectLifecycle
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
    [SerializeField] private float initialRepathJitter = 0.15f;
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
    private readonly List<DefendableBuilding> aliveBuildingsBuffer = new List<DefendableBuilding>(8);

    public bool IsReturningToSpawn => isReturningToSpawn;

}
