using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;

public partial class WaveSpawner
{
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

    private void NormalizePreloadSettings()
    {
        enemyPoolWarmupCount = Mathf.Max(0, enemyPoolWarmupCount);
        gameplayVfxWarmupCount = Mathf.Max(0, gameplayVfxWarmupCount);
        preloadBudgetPerFrame = Mathf.Max(1, preloadBudgetPerFrame);

        int recommendedEnemyPoolSize = Mathf.Min(maxAliveEnemies, maxConcurrentWaveEnemies + preloadBudgetPerFrame);
        enemyPoolWarmupCount = Mathf.Max(enemyPoolWarmupCount, recommendedEnemyPoolSize);
    }

    private void NormalizeDefenseObjectiveSettings()
    {
        firstRoundEnemyCount = Mathf.Max(1, firstRoundEnemyCount);
        commonVariantMinimumShare = Mathf.Clamp01(commonVariantMinimumShare);
        NormalizeEnemyVariants(enemyVariants);
        activeTargetsPerWave = activeTargetsPerWave <= 0 ? 2 : activeTargetsPerWave;
        defenseSelectionVolume = Mathf.Clamp01(defenseSelectionVolume);
        defenseTargetRevealDelay = Mathf.Max(0f, defenseTargetRevealDelay);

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
        maxConcurrentWaveEnemies = maxConcurrentWaveEnemies <= 1
            ? DefaultMaxConcurrentWaveEnemies
            : maxConcurrentWaveEnemies;
        maxEnemiesPerWave = Mathf.Max(firstRoundEnemyCount, maxEnemiesPerWave);
        minSpawnInterval = Mathf.Max(0.05f, minSpawnInterval);
    }

    private void ApplyConfigIfAssigned()
    {
        if (waveSetConfig == null)
        {
            ApplyLegacyWaveFallbacks();
            ApplyDefaultEnemyVariantFallbacks();
            return;
        }

        enemyPrefab = waveSetConfig.enemyPrefab;
        enemyVariants = waveSetConfig.enemyVariants;
        commonVariantMinimumShare = waveSetConfig.commonVariantMinimumShare;
        firstRoundEnemyCount = waveSetConfig.firstRoundEnemyCount;
        waveMusicClips = waveSetConfig.waveMusicClips;
        timeBetweenWaves = waveSetConfig.timeBetweenWaves;
        startFirstWaveOnStart = waveSetConfig.startFirstWaveOnStart;
        maxAliveEnemies = waveSetConfig.maxAliveEnemies;
        maxConcurrentWaveEnemies = waveSetConfig.maxConcurrentWaveEnemies <= 1
            ? DefaultMaxConcurrentWaveEnemies
            : waveSetConfig.maxConcurrentWaveEnemies;
        maxEnemiesPerWave = waveSetConfig.maxEnemiesPerWave;
        minSpawnInterval = waveSetConfig.minSpawnInterval;
        logWavePerformanceStats = waveSetConfig.logWavePerformanceStats;
        activeTargetsPerWave = waveSetConfig.activeTargetsPerWave;
        roundMusicVolume = waveSetConfig.roundMusicVolume;
        preloadWaveMusicOnStart = waveSetConfig.preloadWaveMusicOnStart;
        warmupWaveAssetsInBackground = waveSetConfig.warmupWaveAssetsInBackground;
        defendableBuildings = WaveConfigMapper.BuildUniqueBuildingsFromConfig(waveSetConfig);
        ApplyDefaultEnemyVariantFallbacks();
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

    private void ApplyDefaultEnemyVariantFallbacks()
    {
        if (enemyVariants != null && enemyVariants.Length > 0)
            return;

        if (enemyVariantSet == null)
        {
            enemyVariantSet = Resources.Load<EnemyVariantSetConfig>("EnemyVariantSetConfig");
        }

        if (enemyVariantSet == null || enemyVariantSet.enemyVariants == null || enemyVariantSet.enemyVariants.Length == 0)
            return;

        enemyVariants = enemyVariantSet.enemyVariants;
        commonVariantMinimumShare = enemyVariantSet.commonVariantMinimumShare;
    }

    private static void NormalizeEnemyVariants(EnemyVariantSpawnConfig[] variants)
    {
        if (variants == null)
            return;

        for (int i = 0; i < variants.Length; i++)
        {
            variants[i]?.Normalize();
        }
    }
}
