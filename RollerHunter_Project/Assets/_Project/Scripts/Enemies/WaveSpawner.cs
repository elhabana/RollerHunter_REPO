using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.Profiling;

public class WaveSpawner : MonoBehaviour
{
    private const float TransitionSceneLoadShare = 0.65f;
    private const float WarmupCompletionTarget = 0.95f;

    public struct EnemySpawnData
    {
        public GameObject EnemyInstance;
        public SpawnPoint SpawnPoint;
        public Vector3 Position;
        public Quaternion Rotation;
    }

    [System.Serializable]
    public class Wave
    {
        public string waveName;
        public GameObject enemyPrefab;
        public int enemyCount = 5;
        public float timeBetweenSpawns = 0.5f;
        public AudioClip musicClip;
    }

    [Header("Infinite Waves")]
    [SerializeField] private WaveSetConfig waveSetConfig;
    [SerializeField] private GameObject enemyPrefab;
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
    [SerializeField] [Min(1)] private int maxEnemiesPerWave = 45;
    [SerializeField] [Min(0.05f)] private float minSpawnInterval = 0.6f;
    [SerializeField] private bool logWavePerformanceStats;

    [Header("UI")]
    [SerializeField] private UIWave uiWave;
    [SerializeField] private UILoading loadingPanel;
    [SerializeField] private UIBuildingObjective buildingObjectiveUI;
    [SerializeField] private GameOverMenuController gameOverMenuController;

    [Header("Buildings")]
    [SerializeField] private DefendableBuilding[] defendableBuildings;
    [SerializeField] private int activeTargetsPerWave = 2;
    [SerializeField] private int extraEnemiesPerDestroyedBuilding = 0;

    [Header("Enemy Tactics")]
    [SerializeField] private Vector2Int assaultGroupSizeRange = new Vector2Int(3, 5);
    [SerializeField] private float supportPointDistanceFromTarget = 8f;
    [SerializeField] private float supportPointRandomOffset = 3f;
    [SerializeField] private float destroyedBuildingAvoidanceRadius = 10f;
    [SerializeField] private float assaultSurroundRadius = 4f;
    [SerializeField] private float assaultPointRandomOffset = 18f;

    [Header("Presentation")]
    [SerializeField] private EnemySpawnFeedback spawnFeedback;

    [Header("Audio")]
    [SerializeField] private MainMenuMusicPlayer musicPlayer;
    [SerializeField] [Range(0f, 1f)] private float roundMusicVolume = 0.1f;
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

    public event Action<EnemySpawnData> OnEnemySpawned;
    public event Action<int> OnWaveCompleted;

    private Coroutine activeWaveCoroutine;
    private WaveEnemyRoster enemyRoster;
    private WaveExecutionCoordinator executionCoordinator;
    private WaveFormationPlanner formationPlanner;
    private WaveObjectiveDirector objectiveDirector;
    private WaveProgressionCoordinator progressionCoordinator;
    private WaveStartupCoordinator startupCoordinator;
    private PlayerHealth playerHealth;
    private AudioClip lastWaveMusicClip;
    private bool playerWasKilled;
    private int activeWaveNumber;
    private Wave activeWave;
    private readonly List<EnemyChase> formationChasesBuffer = new List<EnemyChase>(64);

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

    private IEnumerator Start()
    {
        ResolveRuntimeReferences();
        RebuildRuntimeCoordinators();

        if (loadingPanel != null)
        {
            bool continuingSceneTransition = loadingPanel.IsPersistentTransitionInstance;

            if (continuingSceneTransition)
            {
                loadingPanel.UpdateMessage("Cargando...");
            }
            else
            {
                loadingPanel.Show();
            }

            yield return StartupWarmupCoroutine();
            yield return FinishLoadingPanelCoroutine();
            if (continuingSceneTransition)
            {
                loadingPanel.HideAndReleasePersistentTransition();
            }
            else
            {
                loadingPanel.Hide();
            }
        }

        if (startFirstWaveOnStart)
        {
            StartNextWave();
        }

        if (loadingPanel != null)
            yield break;

        if (preloadWaveMusicOnStart || warmupWaveAssetsInBackground)
        {
            int preloadStartIndex = startFirstWaveOnStart ? 1 : 0;
            StartCoroutine(PreloadUpcomingWaveContentCoroutine(preloadStartIndex));
        }
    }

    public void StartNextWave()
    {
        if (executionCoordinator != null && executionCoordinator.IsWaveRunning)
            return;

        if (progressionCoordinator == null ||
            !progressionCoordinator.TryGetNextWave(out Wave nextWave, out int nextWaveIndex, out int waveNumber))
        {
            objectiveDirector?.ClearActiveTarget();

            if (uiWave != null)
            {
                uiWave.HideWaveUI();
            }

            objectiveDirector?.HideObjective();

            return;
        }

        if (objectiveDirector != null && !objectiveDirector.HasAliveBuildings())
        {
            objectiveDirector.ClearActiveTarget();
            gameOverMenuController?.ShowGameOverFromExternal();
            return;
        }

        activeWaveCoroutine = StartCoroutine(SpawnWaveCoroutine(nextWave, waveNumber, nextWaveIndex));
    }

    private IEnumerator SpawnWaveCoroutine(Wave wave, int waveNumber, int waveIndex)
    {
        if (executionCoordinator == null)
            yield break;

        activeWaveNumber = waveNumber;
        activeWave = wave;
        LogWavePerformanceSnapshot("Start", wave, waveNumber);

        yield return executionCoordinator.RunWave(
            wave,
            waveNumber,
            waveIndex,
            objectiveDirector,
            RegisterSpawnedEnemyChase,
            HandleEnemySpawnedEvent,
            RegisterSpawnedEnemyHealth,
            PruneDeadEnemyReferencesAndGetAliveCount,
            HandleWaveCompleted,
            HandleWaveAborted
        );
    }

    private void OnDestroy()
    {
        if (objectiveDirector != null)
        {
            objectiveDirector.OnActiveTargetDestroyed -= HandleActiveWaveTargetDestroyed;
            objectiveDirector.ClearActiveTarget();
        }

        UnsubscribeFromPlayerDeath();
        enemyRoster?.Clear();
    }

    private void HandleActiveWaveTargetDestroyed(DefendableBuilding destroyedBuilding)
    {
        if (executionCoordinator == null || !executionCoordinator.IsWaveRunning || destroyedBuilding == null || objectiveDirector == null)
            return;

        if (!objectiveDirector.HasActiveTargets())
        {
            DefendableBuilding nextTargetBuilding = objectiveDirector.SelectNextAliveTarget();

            if (nextTargetBuilding != null)
            {
                objectiveDirector.SetActiveTargetBuilding(nextTargetBuilding);
                objectiveDirector.ShowActiveTargets();
                enemyRoster?.AssignTargetBuildingToAliveEnemies(nextTargetBuilding);
                RefreshEnemyFormation();
                return;
            }

            executionCoordinator.CancelActiveWaveState();
            objectiveDirector.HideObjective();
            enemyRoster?.AssignTargetBuildingToAliveEnemies(null);

            if (playerWasKilled)
            {
                enemyRoster?.SendAliveEnemiesToSpawnAndDespawn(spawnPoints, spawnFeedback);
            }
            else
            {
                enemyRoster?.SendAliveEnemiesToControlledIdle(formationPlanner, destroyedBuilding);
                enemyRoster?.PlayVictoryFlexForAliveEnemies();
            }

            if (activeWaveCoroutine != null)
            {
                StopCoroutine(activeWaveCoroutine);
                activeWaveCoroutine = null;
            }

            if (!playerWasKilled)
            {
                gameOverMenuController?.ShowGameOverFromExternal();
            }
            return;
        }

        int extraSpawnsForDestroyedTarget = activeTargetsPerWave > 1 ? 0 : extraEnemiesPerDestroyedBuilding;
        executionCoordinator.AddPendingSpawns(extraSpawnsForDestroyedTarget);
        objectiveDirector.ShowActiveTargets();
        objectiveDirector.ReassignAliveEnemiesAcrossActiveTargets(enemyRoster);
        RefreshEnemyFormation();
    }

    private IEnumerator StartupWarmupCoroutine()
    {
        if (startupCoordinator == null)
            yield break;

        yield return startupCoordinator.RunStartupWarmup();
    }

    private IEnumerator FinishLoadingPanelCoroutine()
    {
        if (startupCoordinator == null)
            yield break;

        yield return startupCoordinator.FinishLoadingPanel();
    }

    private IEnumerator PreloadUpcomingWaveContentCoroutine(int startIndex)
    {
        if (startupCoordinator == null)
            yield break;

        yield return startupCoordinator.PreloadUpcomingContent(startIndex);
    }

    private void RefreshEnemyFormation()
    {
        if (formationPlanner == null || objectiveDirector == null || enemyRoster == null)
            return;

        enemyRoster.CopyAliveEnemyChasesTo(formationChasesBuffer);
        formationPlanner.AssignFormation(formationChasesBuffer, objectiveDirector.ActiveTargetBuildings);
    }

    private void OnValidate()
    {
        ApplyConfigIfAssigned();
        NormalizeDefenseObjectiveSettings();
        NormalizeWavePerformanceSettings();
        NormalizePreloadSettings();
        EnsureDefendableBuildingsFromConfig();
        RebuildEnemyRoster();
        RebuildStaticCoordinators();
        RebuildRuntimeCoordinators();
    }

    private void ResolveSceneReferences()
    {
        if (buildingObjectiveUI == null)
        {
            buildingObjectiveUI = GetComponentInChildren<UIBuildingObjective>(true) ??
                GetComponentInParent<UIBuildingObjective>() ??
                GameplayReferenceCache.FindFirst<UIBuildingObjective>();
        }

        if (gameOverMenuController == null)
        {
            gameOverMenuController = GetComponentInChildren<GameOverMenuController>(true) ??
                GetComponentInParent<GameOverMenuController>() ??
                GameplayReferenceCache.FindFirst<GameOverMenuController>();
        }

        if (playerHealth == null)
        {
            playerHealth = GetComponentInChildren<PlayerHealth>(true) ??
                GetComponentInParent<PlayerHealth>() ??
                GameplayReferenceCache.GetPlayerHealth();
        }

        if (defendableBuildings == null || defendableBuildings.Length == 0)
        {
            defendableBuildings = GetComponentsInChildren<DefendableBuilding>(true);

            if (defendableBuildings == null || defendableBuildings.Length == 0)
            {
                defendableBuildings = FindObjectsByType<DefendableBuilding>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            }
        }
    }

    private void ResolveRuntimeReferences()
    {
        if (spawnFeedback == null)
        {
            spawnFeedback = GetComponent<EnemySpawnFeedback>();
        }

        if (musicPlayer == null)
        {
            musicPlayer = GetComponentInChildren<MainMenuMusicPlayer>(true) ??
                GetComponentInParent<MainMenuMusicPlayer>() ??
                GameplayReferenceCache.GetMusicPlayer();
        }

        if (upgradeManager == null)
        {
            upgradeManager = GetComponentInChildren<UpgradeManager>(true) ??
                GetComponentInParent<UpgradeManager>() ??
                GameplayReferenceCache.FindFirst<UpgradeManager>();
        }

        if (upgradeManager == null)
        {
            upgradeManager = gameObject.AddComponent<UpgradeManager>();
        }

        if (playerShootFeedbacks == null || playerShootFeedbacks.Length == 0)
        {
            playerShootFeedbacks = FindObjectsByType<PlayerShootFeedback>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        if (playerDamageFeedbacks == null || playerDamageFeedbacks.Length == 0)
        {
            playerDamageFeedbacks = FindObjectsByType<PlayerDamageVFXFeedback>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        loadingPanel = GameplayReferenceCache.GetLoadingPanel() ?? loadingPanel;

        if (loadingPanel == null)
        {
            loadingPanel = GetComponentInChildren<UILoading>(true) ??
                GetComponentInParent<UILoading>() ??
                GameplayReferenceCache.FindFirst<UILoading>();
        }
    }

    private void EnsureDefendableBuildingsFromConfig()
    {
        if ((defendableBuildings == null || defendableBuildings.Length == 0) && waveSetConfig != null)
        {
            defendableBuildings = WaveConfigMapper.BuildUniqueBuildingsFromConfig(waveSetConfig);
        }
    }

    private void NormalizePreloadSettings()
    {
        enemyPoolWarmupCount = Mathf.Max(0, enemyPoolWarmupCount);
        gameplayVfxWarmupCount = Mathf.Max(0, gameplayVfxWarmupCount);
        preloadBudgetPerFrame = Mathf.Max(1, preloadBudgetPerFrame);

        int recommendedEnemyPoolSize = Mathf.Min(maxAliveEnemies, maxEnemiesPerWave);
        enemyPoolWarmupCount = Mathf.Max(enemyPoolWarmupCount, recommendedEnemyPoolSize);
    }

    private void NormalizeDefenseObjectiveSettings()
    {
        firstRoundEnemyCount = Mathf.Max(1, firstRoundEnemyCount);
        activeTargetsPerWave = activeTargetsPerWave <= 0 ? 2 : activeTargetsPerWave;

        if (activeTargetsPerWave > 1)
        {
            extraEnemiesPerDestroyedBuilding = 0;
        }
        else
        {
            extraEnemiesPerDestroyedBuilding = Mathf.Max(0, extraEnemiesPerDestroyedBuilding);
        }
    }

    private void NormalizeWavePerformanceSettings()
    {
        maxAliveEnemies = Mathf.Max(1, maxAliveEnemies);
        maxEnemiesPerWave = Mathf.Max(firstRoundEnemyCount, maxEnemiesPerWave);
        minSpawnInterval = Mathf.Max(0.05f, minSpawnInterval);
    }

    private void ApplyConfigIfAssigned()
    {
        if (waveSetConfig == null)
        {
            ApplyLegacyWaveFallbacks();
            return;
        }

        enemyPrefab = waveSetConfig.enemyPrefab;
        firstRoundEnemyCount = waveSetConfig.firstRoundEnemyCount;
        waveMusicClips = waveSetConfig.waveMusicClips;
        timeBetweenWaves = waveSetConfig.timeBetweenWaves;
        startFirstWaveOnStart = waveSetConfig.startFirstWaveOnStart;
        maxAliveEnemies = waveSetConfig.maxAliveEnemies;
        maxEnemiesPerWave = waveSetConfig.maxEnemiesPerWave;
        minSpawnInterval = waveSetConfig.minSpawnInterval;
        logWavePerformanceStats = waveSetConfig.logWavePerformanceStats;
        activeTargetsPerWave = waveSetConfig.activeTargetsPerWave;
        roundMusicVolume = waveSetConfig.roundMusicVolume;
        preloadWaveMusicOnStart = waveSetConfig.preloadWaveMusicOnStart;
        warmupWaveAssetsInBackground = waveSetConfig.warmupWaveAssetsInBackground;
        defendableBuildings = WaveConfigMapper.BuildUniqueBuildingsFromConfig(waveSetConfig);
    }

    private void ApplyLegacyWaveFallbacks()
    {
        if (waves == null || waves.Length == 0)
            return;

        if (enemyPrefab == null)
        {
            enemyPrefab = FindFirstLegacyEnemyPrefab();
        }

        if (waveMusicClips == null || waveMusicClips.Length == 0)
        {
            waveMusicClips = BuildLegacyMusicClipList();
        }
    }

    private GameObject FindFirstLegacyEnemyPrefab()
    {
        for (int i = 0; i < waves.Length; i++)
        {
            if (waves[i] != null && waves[i].enemyPrefab != null)
            {
                return waves[i].enemyPrefab;
            }
        }

        return null;
    }

    private AudioClip[] BuildLegacyMusicClipList()
    {
        List<AudioClip> clips = new List<AudioClip>();

        for (int i = 0; i < waves.Length; i++)
        {
            AudioClip clip = waves[i] != null ? waves[i].musicClip : null;

            if (clip != null && !clips.Contains(clip))
            {
                clips.Add(clip);
            }
        }

        return clips.ToArray();
    }

    private void RebuildStaticCoordinators()
    {
        RebuildFormationPlanner();
        RebuildObjectiveDirector();
        RebuildProgressionCoordinator();
    }

    private void RebuildRuntimeCoordinators()
    {
        RebuildExecutionCoordinator();
        RebuildStartupCoordinator();
    }

    private void RebuildEnemyRoster()
    {
        if (enemyRoster != null)
        {
            enemyRoster.RosterChanged -= RefreshEnemyFormation;
            enemyRoster.Clear();
        }

        enemyRoster = new WaveEnemyRoster();
        enemyRoster.RosterChanged += RefreshEnemyFormation;
    }

    private void RebuildExecutionCoordinator()
    {
        executionCoordinator = new WaveExecutionCoordinator(
            spawnPoints,
            timeBetweenWaves,
            uiWave,
            spawnFeedback,
            musicPlayer,
            roundMusicVolume,
            activeTargetsPerWave,
            maxAliveEnemies,
            HandleBeforeMusicChange
        );
    }

    private void RebuildFormationPlanner()
    {
        formationPlanner = new WaveFormationPlanner(
            defendableBuildings,
            assaultGroupSizeRange,
            supportPointDistanceFromTarget,
            supportPointRandomOffset,
            destroyedBuildingAvoidanceRadius,
            assaultSurroundRadius,
            assaultPointRandomOffset
        );
    }

    private void RebuildObjectiveDirector()
    {
        if (objectiveDirector != null)
        {
            objectiveDirector.OnActiveTargetDestroyed -= HandleActiveWaveTargetDestroyed;
            objectiveDirector.ClearActiveTarget();
        }

        objectiveDirector = new WaveObjectiveDirector(defendableBuildings, buildingObjectiveUI);
        objectiveDirector.OnActiveTargetDestroyed += HandleActiveWaveTargetDestroyed;
    }

    private void RebuildProgressionCoordinator()
    {
        if (progressionCoordinator == null)
        {
            progressionCoordinator = new WaveProgressionCoordinator(
                enemyPrefab,
                firstRoundEnemyCount,
                waveMusicClips,
                maxEnemiesPerWave,
                minSpawnInterval);
            return;
        }

        progressionCoordinator.SetConfig(
            enemyPrefab,
            firstRoundEnemyCount,
            waveMusicClips,
            maxEnemiesPerWave,
            minSpawnInterval);
    }

    private void RebuildStartupCoordinator()
    {
        startupCoordinator = new WaveStartupCoordinator(
            enemyPrefab,
            waveMusicClips,
            spawnFeedback,
            loadingPanel,
            playerShootFeedbacks,
            playerDamageFeedbacks,
            defendableBuildings,
            preloadWaveMusicOnStart,
            warmupWaveAssetsInBackground,
            enemyPoolWarmupCount,
            gameplayVfxWarmupCount,
            preloadBudgetPerFrame,
            TransitionSceneLoadShare,
            WarmupCompletionTarget
        );
    }

    private void RegisterSpawnedEnemyChase(EnemyChase enemyChase)
    {
        enemyRoster?.RegisterSpawnedEnemyChase(enemyChase);
    }

    private void HandleEnemySpawnedEvent(EnemySpawnData spawnData)
    {
        EnemyDifficultyScaler.Instance?.ApplyToEnemy(spawnData.EnemyInstance);
        OnEnemySpawned?.Invoke(spawnData);
    }

    private IEnumerator HandleBeforeMusicChange(AudioClip nextClip, int waveNumber)
    {
        bool musicWillChange = nextClip != null && nextClip != lastWaveMusicClip;
        bool canOfferUpgrade = waveNumber > 1 && musicWillChange && upgradeManager != null;

        if (canOfferUpgrade)
        {
            yield return upgradeManager.ShowUpgradeSelection();
        }

        if (musicWillChange)
        {
            lastWaveMusicClip = nextClip;
        }
    }

    private void RegisterSpawnedEnemyHealth(EnemyHealth enemyHealth)
    {
        enemyRoster?.RegisterSpawnedEnemyHealth(enemyHealth);
    }

    private int PruneDeadEnemyReferencesAndGetAliveCount()
    {
        return enemyRoster != null ? enemyRoster.PruneDeadEnemyReferencesAndGetAliveCount() : 0;
    }

    private void SubscribeToPlayerDeath()
    {
        if (playerHealth == null)
            return;

        playerHealth.OnDied -= HandlePlayerDied;
        playerHealth.OnDied += HandlePlayerDied;
    }

    private void UnsubscribeFromPlayerDeath()
    {
        if (playerHealth == null)
            return;

        playerHealth.OnDied -= HandlePlayerDied;
    }

    private void HandlePlayerDied()
    {
        playerWasKilled = true;
    }

    private void HandleWaveCompleted()
    {
        LogWavePerformanceSnapshot("Completed", activeWave, activeWaveNumber);
        OnWaveCompleted?.Invoke(activeWaveNumber);
        activeWaveCoroutine = null;
        activeWave = null;
        StartNextWave();
    }

    private void HandleWaveAborted()
    {
        LogWavePerformanceSnapshot("Aborted", activeWave, activeWaveNumber);
        activeWaveCoroutine = null;
        activeWave = null;
        gameOverMenuController?.ShowGameOverFromExternal();
    }

    private void LogWavePerformanceSnapshot(string label, Wave wave, int waveNumber)
    {
        if (!logWavePerformanceStats)
            return;

        int aliveEnemyCount = PruneDeadEnemyReferencesAndGetAliveCount();
        int poolAvailableCount = RuntimePrefabPool.GetAvailableCount(enemyPrefab);
        long allocatedMemoryMb = Profiler.GetTotalAllocatedMemoryLong() / (1024L * 1024L);
        int waveEnemyCount = wave != null ? wave.enemyCount : 0;

        Debug.Log(
            "[WavePerformance] " + label +
            " wave " + waveNumber +
            " | enemies=" + waveEnemyCount +
            " | alive=" + aliveEnemyCount +
            " | poolAvailable=" + poolAvailableCount +
            " | allocatedMemoryMB=" + allocatedMemoryMb +
            " | maxAlive=" + maxAliveEnemies +
            " | maxWaveEnemies=" + maxEnemiesPerWave +
            " | minSpawnInterval=" + minSpawnInterval.ToString("0.00"));
    }

}
