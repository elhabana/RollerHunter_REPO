using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;

public partial class WaveSpawner
{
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
