using System.Collections.Generic;
using System;
using UnityEngine;

public partial class WaveSpawner : MonoBehaviour
{
    private const float TransitionSceneLoadShare = 0.65f;
    private const float WarmupCompletionTarget = 0.95f;
    private const int DefaultMaxConcurrentWaveEnemies = 5;

    [Header("Infinite Waves")]
    [SerializeField] private WaveSetConfig waveSetConfig;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private EnemyVariantSetConfig enemyVariantSet;
    [SerializeField] private EnemyVariantSpawnConfig[] enemyVariants;
    [SerializeField, Range(0f, 1f)] private float commonVariantMinimumShare = 0.45f;
    [SerializeField] [Min(1)] private int firstRoundEnemyCount = 3;
    [Tooltip("Order clips from calm to intense. 1-9 enemies use the first clip, 10-19 the second, 20-29 the third, and higher counts stay on the last clip.")]
    [SerializeField] private AudioClip[] waveMusicClips;
    [SerializeField, HideInInspector] private Wave[] waves;

    [Header("Spawn Points")]
    [SerializeField] private SpawnPoint[] spawnPoints;

    [Header("Wave Timing")]
    [SerializeField] private float timeBetweenWaves = 3f;
    [SerializeField] private bool startFirstWaveOnStart = true;

    [Header("Performance Limits")]
    [SerializeField] [Min(1)] private int maxAliveEnemies = 36;
    [SerializeField] [Min(1)] private int maxConcurrentWaveEnemies = DefaultMaxConcurrentWaveEnemies;
    [SerializeField] [Min(1)] private int maxEnemiesPerWave = 45;
    [SerializeField] [Min(0.05f)] private float minSpawnInterval = 0.6f;
    [SerializeField] private bool logWavePerformanceStats;

    [Header("UI")]
    [SerializeField] private UIWave uiWave;
    [SerializeField] private UILoading loadingPanel;
    [SerializeField] private GameplayHudVisibility gameplayHudVisibility;
    [SerializeField] private UIBuildingObjective buildingObjectiveUI;
    [SerializeField] private GameOverMenuController gameOverMenuController;

    [Header("Buildings")]
    [SerializeField] private DefendableBuilding[] defendableBuildings;
    [SerializeField] private int activeTargetsPerWave = 2;
    [SerializeField] private int extraEnemiesPerDestroyedBuilding = 0;

    [Header("Presentation")]
    [SerializeField] private EnemySpawnFeedback spawnFeedback;

    [Header("Audio")]
    [SerializeField] private MainMenuMusicPlayer musicPlayer;
    [SerializeField] [Range(0f, 1f)] private float roundMusicVolume = 0.1f;
    [SerializeField] private AudioSource defenseSelectionAudioSource;
    [SerializeField] private AudioClip defenseSelectionClip;
    [SerializeField] [Range(0f, 1f)] private float defenseSelectionVolume = 1f;
    [SerializeField] [Min(0f)] private float defenseTargetRevealDelay = 0.6f;
    [SerializeField] private bool preloadWaveMusicOnStart = true;
    [SerializeField] private bool warmupWaveAssetsInBackground = true;

    [Header("Preloading")]
    [SerializeField] [Min(0)] private int enemyPoolWarmupCount = 24;
    [SerializeField] [Min(0)] private int gameplayVfxWarmupCount = 8;
    [SerializeField] [Min(1)] private int preloadBudgetPerFrame = 1;
    [SerializeField] private PlayerShootFeedback[] playerShootFeedbacks;
    [SerializeField] private PlayerDamageVFXFeedback[] playerDamageFeedbacks;

    [Header("Upgrades")]
    [SerializeField] private UpgradeManager upgradeManager;
    [SerializeField] [Min(1)] private int roundsBetweenUpgrades = 2;

    public event Action<EnemySpawnData> OnEnemySpawned;
    public event Action<int> OnWaveCompleted;

    private Coroutine activeWaveCoroutine;
    private WaveEnemyRoster enemyRoster;
    private WaveExecutionCoordinator executionCoordinator;
    private WaveObjectiveDirector objectiveDirector;
    private WaveProgressionCoordinator progressionCoordinator;
    private WaveStartupCoordinator startupCoordinator;
    private PlayerHealth playerHealth;
    private AudioClip lastWaveMusicClip;
    private bool playerWasKilled;
    private int activeWaveNumber;
    private Wave activeWave;
    private readonly List<DefendableBuilding> aliveBuildingsBuffer = new List<DefendableBuilding>(8);

    private void Awake()
    {
        ApplyConfigIfAssigned();
        NormalizeDefenseObjectiveSettings();
        NormalizeWavePerformanceSettings();
        NormalizePreloadSettings();
        ResolveSceneReferences();
        SubscribeToPlayerDeath();
        RebuildEnemyRoster();
        RebuildStaticCoordinators();
        RebuildRuntimeCoordinators();
    }

}
