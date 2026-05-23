using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.Profiling;

public partial class WaveSpawner : MonoBehaviour
{
    private const float TransitionSceneLoadShare = 0.65f;
    private const float WarmupCompletionTarget = 0.95f;
    private const int DefaultMaxConcurrentWaveEnemies = 5;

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
        [Min(1)] public int waveNumber = 1;
        public GameObject enemyPrefab;
        public EnemyVariantSpawnConfig[] enemyVariants;
        [Range(0f, 1f)] public float commonVariantMinimumShare = 0.45f;
        public int enemyCount = 5;
        public float timeBetweenSpawns = 0.5f;
        public AudioClip musicClip;

        public GameObject SelectEnemyPrefabForSpawn()
        {
            if (enemyVariants == null || enemyVariants.Length == 0)
                return enemyPrefab;

            int resolvedWaveNumber = Mathf.Max(1, waveNumber);
            float totalWeight = 0f;
            int commonVariantIndex = -1;
            float commonWeight = 0f;

            for (int i = 0; i < enemyVariants.Length; i++)
            {
                EnemyVariantSpawnConfig variant = enemyVariants[i];
                float weight = variant != null ? variant.GetWeightForWave(resolvedWaveNumber) : 0f;

                if (weight <= 0f)
                    continue;

                if (commonVariantIndex < 0)
                {
                    commonVariantIndex = i;
                    commonWeight = weight;
                }

                totalWeight += weight;
            }

            if (totalWeight <= 0f)
                return enemyPrefab;

            float minimumCommonShare = Mathf.Clamp01(commonVariantMinimumShare);
            if (commonVariantIndex >= 0 && minimumCommonShare > 0f && commonWeight / totalWeight < minimumCommonShare)
            {
                if (UnityEngine.Random.value <= minimumCommonShare)
                    return enemyVariants[commonVariantIndex].prefab;

                return SelectWeightedEnemyPrefab(resolvedWaveNumber, commonVariantIndex);
            }

            return SelectWeightedEnemyPrefab(resolvedWaveNumber, -1);
        }

        private GameObject SelectWeightedEnemyPrefab(int waveNumber, int excludedVariantIndex)
        {
            float totalWeight = 0f;

            for (int i = 0; i < enemyVariants.Length; i++)
            {
                if (i == excludedVariantIndex)
                    continue;

                totalWeight += enemyVariants[i] != null ? enemyVariants[i].GetWeightForWave(waveNumber) : 0f;
            }

            if (totalWeight <= 0f)
                return enemyPrefab;

            float roll = UnityEngine.Random.Range(0f, totalWeight);

            for (int i = 0; i < enemyVariants.Length; i++)
            {
                if (i == excludedVariantIndex)
                    continue;

                EnemyVariantSpawnConfig variant = enemyVariants[i];
                float weight = variant != null ? variant.GetWeightForWave(waveNumber) : 0f;

                if (weight <= 0f)
                    continue;

                roll -= weight;

                if (roll <= 0f)
                    return variant.prefab;
            }

            return enemyPrefab;
        }
    }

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

    private IEnumerator Start()
    {
        ResolveRuntimeReferences();
        RebuildRuntimeCoordinators();
        EnsureGameplayHudVisibility();
        GameplayHudVisibility.HideGameplayIntroIconsForLoading();
        gameplayHudVisibility?.SetGameplayHudVisible(false);

        if (loadingPanel != null)
        {
            bool continuingSceneTransition = loadingPanel.IsPersistentTransitionInstance;
            UILoading persistentTransitionPanel = UILoading.PersistentTransitionInstance;

            if (continuingSceneTransition)
            {
                loadingPanel.UpdateMessage("Loading");
            }
            else
            {
                loadingPanel.Show();

                if (persistentTransitionPanel != null && persistentTransitionPanel != loadingPanel)
                {
                    persistentTransitionPanel.HideAndReleasePersistentTransition();
                }
            }

            loadingPanel.PreloadComicIfConfigured();
            yield return StartupWarmupCoroutine();
            yield return loadingPanel.PrimeComicFirstFrameIfConfigured();
            yield return FinishLoadingPanelCoroutine();
            yield return loadingPanel.PlayComicIfConfigured();

            if (continuingSceneTransition)
            {
                loadingPanel.HideAndReleasePersistentTransition();
            }
            else
            {
                loadingPanel.Hide();
            }
        }

        gameplayHudVisibility?.ShowAfterComicVideo();
        GameplayHudVisibility.ShowGameplayIntroIconsAfterComic();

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

    public void AbortGameplayAndClearEnemies()
    {
        if (activeWaveCoroutine != null)
        {
            StopCoroutine(activeWaveCoroutine);
            activeWaveCoroutine = null;
        }

        executionCoordinator?.CancelActiveWaveState();
        objectiveDirector?.ClearActiveTarget();
        objectiveDirector?.HideObjective();
        enemyRoster?.Clear();
        RuntimePrefabPool.ClearAll();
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
                return;
            }

            executionCoordinator.CancelActiveWaveState();
            objectiveDirector.HideObjective();
            enemyRoster?.AssignTargetBuildingToAliveEnemies(null);
            enemyRoster?.SendAliveEnemiesToSpawnAndDespawn(spawnPoints, spawnFeedback);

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
        int completedRounds = waveNumber - 1;
        bool canOfferUpgrade = upgradeManager != null &&
            completedRounds > 0 &&
            completedRounds % Mathf.Max(1, roundsBetweenUpgrades) == 0;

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
        int poolAvailableCount = GetWavePoolAvailableCount(wave);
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
            " | maxConcurrentWaveEnemies=" + maxConcurrentWaveEnemies +
            " | enemyPoolWarmup=" + enemyPoolWarmupCount +
            " | maxWaveEnemies=" + maxEnemiesPerWave +
            " | minSpawnInterval=" + minSpawnInterval.ToString("0.00"));
    }

    private int GetWavePoolAvailableCount(Wave wave)
    {
        if (wave != null && wave.enemyVariants != null && wave.enemyVariants.Length > 0)
        {
            int totalAvailable = 0;

            for (int i = 0; i < wave.enemyVariants.Length; i++)
            {
                GameObject variantPrefab = wave.enemyVariants[i] != null ? wave.enemyVariants[i].prefab : null;
                totalAvailable += RuntimePrefabPool.GetAvailableCount(variantPrefab);
            }

            return totalAvailable;
        }

        GameObject fallbackPrefab = wave != null && wave.enemyPrefab != null ? wave.enemyPrefab : enemyPrefab;
        return RuntimePrefabPool.GetAvailableCount(fallbackPrefab);
    }

}
