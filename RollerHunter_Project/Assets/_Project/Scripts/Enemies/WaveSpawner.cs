using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;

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
        public DefendableBuilding targetBuilding;
        public int enemyCount = 5;
        public float timeBetweenSpawns = 0.5f;
        public AudioClip musicClip;
    }

    [Header("Waves")]
    [SerializeField] private Wave[] waves;
    [SerializeField] private WaveSetConfig waveSetConfig;

    [Header("Spawn Points")]
    [SerializeField] private SpawnPoint[] spawnPoints;

    [Header("Wave Timing")]
    [SerializeField] private float timeBetweenWaves = 3f;
    [SerializeField] private bool startFirstWaveOnStart = true;

    [Header("UI")]
    [SerializeField] private UIWave uiWave;
    [SerializeField] private UILoading loadingPanel;
    [SerializeField] private UIBuildingObjective buildingObjectiveUI;
    [SerializeField] private GameOverMenuController gameOverMenuController;

    [Header("Buildings")]
    [SerializeField] private DefendableBuilding[] defendableBuildings;
    [SerializeField] private int extraEnemiesPerDestroyedBuilding = 10;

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
    private bool playerWasKilled;
    private int activeWaveNumber;

    private void Awake()
    {
        ApplyConfigIfAssigned();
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

        if (preloadWaveMusicOnStart)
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
        if (executionCoordinator == null || !executionCoordinator.IsWaveRunning || destroyedBuilding == null || objectiveDirector == null || destroyedBuilding != objectiveDirector.ActiveTargetBuilding)
            return;

        DefendableBuilding nextTargetBuilding = objectiveDirector.SelectNextAliveTarget();

        if (nextTargetBuilding == null)
        {
            executionCoordinator.CancelActiveWaveState();
            objectiveDirector.ClearActiveTarget();
            objectiveDirector.HideObjective();

            enemyRoster?.AssignTargetBuildingToAliveEnemies(null);
            if (playerWasKilled)
            {
                enemyRoster?.SendAliveEnemiesToSpawnAndDespawn(spawnPoints, spawnFeedback);
            }
            else
            {
                enemyRoster?.SendAliveEnemiesToControlledIdle(formationPlanner, destroyedBuilding);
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

        executionCoordinator.AddPendingSpawns(extraEnemiesPerDestroyedBuilding);
        objectiveDirector.SetActiveTargetBuilding(nextTargetBuilding);
        objectiveDirector.ShowActiveTarget();
        enemyRoster?.AssignTargetBuildingToAliveEnemies(objectiveDirector.ActiveTargetBuilding);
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

        List<EnemyChase> chases = new List<EnemyChase>(enemyRoster.AliveEnemyChases);
        formationPlanner.AssignFormation(chases, objectiveDirector.ActiveTargetBuilding);
    }

    private void OnValidate()
    {
        ApplyConfigIfAssigned();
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
                FindFirstObjectByType<UIBuildingObjective>(FindObjectsInactive.Include);
        }

        if (gameOverMenuController == null)
        {
            gameOverMenuController = GetComponentInChildren<GameOverMenuController>(true) ??
                GetComponentInParent<GameOverMenuController>() ??
                FindFirstObjectByType<GameOverMenuController>(FindObjectsInactive.Include);
        }

        if (playerHealth == null)
        {
            playerHealth = GetComponentInChildren<PlayerHealth>(true) ??
                GetComponentInParent<PlayerHealth>() ??
                FindFirstObjectByType<PlayerHealth>(FindObjectsInactive.Include);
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
                FindFirstObjectByType<MainMenuMusicPlayer>();
        }

        loadingPanel = UILoading.ResolveActiveInstance() ?? loadingPanel;

        if (loadingPanel == null)
        {
            loadingPanel = GetComponentInChildren<UILoading>(true) ??
                GetComponentInParent<UILoading>() ??
                FindFirstObjectByType<UILoading>(FindObjectsInactive.Include);
        }
    }

    private void EnsureDefendableBuildingsFromConfig()
    {
        if ((defendableBuildings == null || defendableBuildings.Length == 0) && waveSetConfig != null)
        {
            defendableBuildings = WaveConfigMapper.BuildUniqueBuildingsFromConfig(waveSetConfig);
        }
    }

    private void ApplyConfigIfAssigned()
    {
        if (waveSetConfig == null)
            return;

        timeBetweenWaves = waveSetConfig.timeBetweenWaves;
        startFirstWaveOnStart = waveSetConfig.startFirstWaveOnStart;
        roundMusicVolume = waveSetConfig.roundMusicVolume;
        preloadWaveMusicOnStart = waveSetConfig.preloadWaveMusicOnStart;
        warmupWaveAssetsInBackground = waveSetConfig.warmupWaveAssetsInBackground;
        waves = WaveConfigMapper.BuildWavesFromConfig(waveSetConfig);
        defendableBuildings = WaveConfigMapper.BuildUniqueBuildingsFromConfig(waveSetConfig);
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
            roundMusicVolume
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
            progressionCoordinator = new WaveProgressionCoordinator(waves);
            return;
        }

        progressionCoordinator.SetWaves(waves);
    }

    private void RebuildStartupCoordinator()
    {
        startupCoordinator = new WaveStartupCoordinator(
            waves,
            spawnPoints,
            spawnFeedback,
            loadingPanel,
            preloadWaveMusicOnStart,
            warmupWaveAssetsInBackground,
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
        OnEnemySpawned?.Invoke(spawnData);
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
        OnWaveCompleted?.Invoke(activeWaveNumber);
        activeWaveCoroutine = null;
        StartNextWave();
    }

    private void HandleWaveAborted()
    {
        activeWaveCoroutine = null;
        gameOverMenuController?.ShowGameOverFromExternal();
    }

}
