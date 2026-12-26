using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;

public partial class WaveSpawner
{
    private void RebuildStaticCoordinators()
    {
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
            enemyRoster.Clear();
        }

        enemyRoster = new WaveEnemyRoster();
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
            defenseTargetRevealDelay,
            maxAliveEnemies,
            maxConcurrentWaveEnemies,
            HandleBeforeMusicChange
        );
    }

    private void RebuildObjectiveDirector()
    {
        if (objectiveDirector != null)
        {
            objectiveDirector.OnActiveTargetDestroyed -= HandleActiveWaveTargetDestroyed;
            objectiveDirector.ClearActiveTarget();
        }

        objectiveDirector = new WaveObjectiveDirector(
            defendableBuildings,
            buildingObjectiveUI,
            defenseSelectionAudioSource,
            defenseSelectionClip,
            defenseSelectionVolume);
        objectiveDirector.OnActiveTargetDestroyed += HandleActiveWaveTargetDestroyed;
    }

    private void RebuildProgressionCoordinator()
    {
        if (progressionCoordinator == null)
        {
            progressionCoordinator = new WaveProgressionCoordinator(
                enemyPrefab,
                enemyVariants,
                commonVariantMinimumShare,
                firstRoundEnemyCount,
                waveMusicClips,
                maxEnemiesPerWave,
                minSpawnInterval);
            return;
        }

        progressionCoordinator.SetConfig(
            enemyPrefab,
            enemyVariants,
            commonVariantMinimumShare,
            firstRoundEnemyCount,
            waveMusicClips,
            maxEnemiesPerWave,
            minSpawnInterval);
    }

    private void RebuildStartupCoordinator()
    {
        startupCoordinator = new WaveStartupCoordinator(
            enemyPrefab,
            enemyVariants,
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
}
