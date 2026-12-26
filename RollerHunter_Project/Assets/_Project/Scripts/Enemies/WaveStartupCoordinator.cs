using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class WaveStartupCoordinator
{
    private enum WarmupTaskKind
    {
        SpawnFeedback,
        PlayerShootFeedback,
        PlayerDamageFeedback,
        DefendableBuilding,
        EnemyPool
    }

    private struct WarmupTask
    {
        public WarmupTaskKind Kind;
        public Object Target;
        public int Weight;
        public int Count;
    }

    private readonly GameObject enemyPrefab;
    private readonly EnemyVariantSpawnConfig[] enemyVariants;
    private readonly AudioClip[] waveMusicClips;
    private readonly EnemySpawnFeedback spawnFeedback;
    private readonly UILoading loadingPanel;
    private readonly PlayerShootFeedback[] playerShootFeedbacks;
    private readonly PlayerDamageVFXFeedback[] playerDamageFeedbacks;
    private readonly DefendableBuilding[] defendableBuildings;
    private readonly bool preloadWaveMusicOnStart;
    private readonly bool warmupWaveAssetsInBackground;
    private readonly int enemyPoolWarmupCount;
    private readonly int gameplayVfxWarmupCount;
    private readonly int preloadBudgetPerFrame;
    private readonly float transitionSceneLoadShare;
    private readonly float warmupCompletionTarget;
    private readonly List<WarmupTask> warmupTasks = new List<WarmupTask>(16);

    public WaveStartupCoordinator(
        GameObject enemyPrefab,
        EnemyVariantSpawnConfig[] enemyVariants,
        AudioClip[] waveMusicClips,
        EnemySpawnFeedback spawnFeedback,
        UILoading loadingPanel,
        PlayerShootFeedback[] playerShootFeedbacks,
        PlayerDamageVFXFeedback[] playerDamageFeedbacks,
        DefendableBuilding[] defendableBuildings,
        bool preloadWaveMusicOnStart,
        bool warmupWaveAssetsInBackground,
        int enemyPoolWarmupCount,
        int gameplayVfxWarmupCount,
        int preloadBudgetPerFrame,
        float transitionSceneLoadShare,
        float warmupCompletionTarget)
    {
        this.enemyPrefab = enemyPrefab;
        this.enemyVariants = enemyVariants;
        this.waveMusicClips = waveMusicClips;
        this.spawnFeedback = spawnFeedback;
        this.loadingPanel = loadingPanel;
        this.playerShootFeedbacks = playerShootFeedbacks;
        this.playerDamageFeedbacks = playerDamageFeedbacks;
        this.defendableBuildings = defendableBuildings;
        this.preloadWaveMusicOnStart = preloadWaveMusicOnStart;
        this.warmupWaveAssetsInBackground = warmupWaveAssetsInBackground;
        this.enemyPoolWarmupCount = Mathf.Max(0, enemyPoolWarmupCount);
        this.gameplayVfxWarmupCount = Mathf.Max(0, gameplayVfxWarmupCount);
        this.preloadBudgetPerFrame = Mathf.Max(1, preloadBudgetPerFrame);
        this.transitionSceneLoadShare = transitionSceneLoadShare;
        this.warmupCompletionTarget = warmupCompletionTarget;
    }

    public IEnumerator RunStartupWarmup()
    {
        float progressStart = loadingPanel != null && loadingPanel.IsPersistentTransitionInstance
            ? transitionSceneLoadShare
            : 0f;

        float musicProgressEnd = loadingPanel != null && loadingPanel.IsPersistentTransitionInstance
            ? Mathf.Lerp(transitionSceneLoadShare, warmupCompletionTarget, 0.5f)
            : 0.45f;

        float assetProgressEnd = loadingPanel != null && loadingPanel.IsPersistentTransitionInstance
            ? warmupCompletionTarget
            : 0.9f;

        TrySetLoadingProgress(progressStart);
        yield return null;

        if (preloadWaveMusicOnStart)
        {
            yield return PreloadWaveMusic(0, progressStart, musicProgressEnd);
        }
        else
        {
            TrySetLoadingProgress(musicProgressEnd);
        }

        if (warmupWaveAssetsInBackground)
        {
            yield return WarmupWaveAssets(0, musicProgressEnd, assetProgressEnd);
        }
        else
        {
            TrySetLoadingProgress(assetProgressEnd);
        }

        yield return null;
    }

    public IEnumerator FinishLoadingPanel()
    {
        if (loadingPanel == null)
            yield break;

        float startProgress = loadingPanel.CurrentProgress;
        float remainingVisibleTime = loadingPanel.GetRemainingVisibleTime();

        if (remainingVisibleTime <= 0f)
        {
            loadingPanel.SetProgress(1f);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < remainingVisibleTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / remainingVisibleTime);
            loadingPanel.SetProgress(Mathf.Lerp(startProgress, 1f, t));
            yield return null;
        }

        loadingPanel.SetProgress(1f);
    }

    public IEnumerator PreloadUpcomingContent(int startIndex)
    {
        if (preloadWaveMusicOnStart)
        {
            yield return PreloadWaveMusic(startIndex);
        }

        if (warmupWaveAssetsInBackground)
        {
            yield return WarmupWaveAssets(startIndex);
        }
    }

    private IEnumerator PreloadWaveMusic(int startIndex, float progressStart = -1f, float progressEnd = -1f)
    {
        if (waveMusicClips == null || waveMusicClips.Length == 0)
        {
            TrySetLoadingProgress(progressEnd);
            yield break;
        }

        yield return null;

        yield return RuntimeAudioPreloader.LoadAllAsync(
            waveMusicClips,
            preloadBudgetPerFrame,
            (loaded, total) =>
            {
                UpdateLoadingProgress(progressStart, progressEnd, loaded, total);
            }
        );

        TrySetLoadingProgress(progressEnd);
    }

    private IEnumerator WarmupWaveAssets(int startIndex, float progressStart = -1f, float progressEnd = -1f)
    {
        yield return null;
        yield return null;

        int totalWeight = BuildWarmupTasks(startIndex);

        if (totalWeight <= 0)
        {
            TrySetLoadingProgress(progressEnd);
            yield break;
        }

        int completedWeight = 0;

        for (int i = 0; i < warmupTasks.Count; i++)
        {
            WarmupTask task = warmupTasks[i];
            int taskStartWeight = completedWeight;

            yield return RunWarmupTask(task, taskStartWeight, totalWeight, progressStart, progressEnd);
            completedWeight += task.Weight;
            UpdateLoadingProgress(progressStart, progressEnd, completedWeight, totalWeight);
        }

        warmupTasks.Clear();
        yield return null;
    }

    private void TrySetLoadingProgress(float progress)
    {
        if (loadingPanel == null || progress < 0f)
            return;

        loadingPanel.SetProgress(progress);
    }

    private void UpdateLoadingProgress(float progressStart, float progressEnd, float completedSteps, int totalSteps)
    {
        if (loadingPanel == null || progressStart < 0f || progressEnd < progressStart || totalSteps <= 0)
            return;

        float t = Mathf.Clamp01(completedSteps / totalSteps);
        loadingPanel.SetProgress(Mathf.Lerp(progressStart, progressEnd, t));
    }

    private int BuildWarmupTasks(int startIndex)
    {
        warmupTasks.Clear();
        int totalWeight = 0;

        if (spawnFeedback != null && startIndex <= 0)
        {
            totalWeight += AddWarmupTask(WarmupTaskKind.SpawnFeedback, spawnFeedback, gameplayVfxWarmupCount + 1, gameplayVfxWarmupCount);
        }

        if (playerShootFeedbacks != null)
        {
            for (int i = 0; i < playerShootFeedbacks.Length; i++)
            {
                totalWeight += AddWarmupTask(WarmupTaskKind.PlayerShootFeedback, playerShootFeedbacks[i], gameplayVfxWarmupCount * 2 + 3, gameplayVfxWarmupCount);
            }
        }

        if (playerDamageFeedbacks != null)
        {
            for (int i = 0; i < playerDamageFeedbacks.Length; i++)
            {
                totalWeight += AddWarmupTask(WarmupTaskKind.PlayerDamageFeedback, playerDamageFeedbacks[i], gameplayVfxWarmupCount + 1, gameplayVfxWarmupCount);
            }
        }

        if (defendableBuildings != null)
        {
            for (int i = 0; i < defendableBuildings.Length; i++)
            {
                totalWeight += AddWarmupTask(WarmupTaskKind.DefendableBuilding, defendableBuildings[i], gameplayVfxWarmupCount + 1, gameplayVfxWarmupCount);
            }
        }

        int validEnemyVariantCount = CountValidEnemyVariantPrefabs();

        if (validEnemyVariantCount > 0 && enemyPoolWarmupCount > 0)
        {
            int variantWarmupCount = Mathf.Max(1, Mathf.CeilToInt((float)enemyPoolWarmupCount / validEnemyVariantCount));

            for (int i = 0; i < enemyVariants.Length; i++)
            {
                GameObject variantPrefab = enemyVariants[i] != null ? enemyVariants[i].prefab : null;
                totalWeight += AddWarmupTask(WarmupTaskKind.EnemyPool, variantPrefab, variantWarmupCount, variantWarmupCount);
            }
        }
        else if (enemyPrefab != null && enemyPoolWarmupCount > 0)
        {
            totalWeight += AddWarmupTask(WarmupTaskKind.EnemyPool, enemyPrefab, enemyPoolWarmupCount, enemyPoolWarmupCount);
        }

        return totalWeight;
    }

    private int CountValidEnemyVariantPrefabs()
    {
        if (enemyVariants == null)
            return 0;

        int count = 0;

        for (int i = 0; i < enemyVariants.Length; i++)
        {
            if (enemyVariants[i] != null && enemyVariants[i].prefab != null)
            {
                count++;
            }
        }

        return count;
    }

    private int AddWarmupTask(WarmupTaskKind kind, Object target, int weight, int count)
    {
        if (target == null)
            return 0;

        int normalizedWeight = Mathf.Max(1, weight);
        warmupTasks.Add(new WarmupTask
        {
            Kind = kind,
            Target = target,
            Weight = normalizedWeight,
            Count = Mathf.Max(0, count)
        });

        return normalizedWeight;
    }

    private IEnumerator RunWarmupTask(WarmupTask task, int taskStartWeight, int totalWeight, float progressStart, float progressEnd)
    {
        if (task.Target == null)
            yield break;

        switch (task.Kind)
        {
            case WarmupTaskKind.SpawnFeedback:
                yield return ((EnemySpawnFeedback)task.Target).WarmupAsync(task.Count, preloadBudgetPerFrame);
                break;
            case WarmupTaskKind.PlayerShootFeedback:
                yield return ((PlayerShootFeedback)task.Target).WarmupAsync(task.Count, preloadBudgetPerFrame);
                break;
            case WarmupTaskKind.PlayerDamageFeedback:
                yield return ((PlayerDamageVFXFeedback)task.Target).WarmupAsync(task.Count, preloadBudgetPerFrame);
                break;
            case WarmupTaskKind.DefendableBuilding:
                yield return ((DefendableBuilding)task.Target).WarmupAsync(task.Count, preloadBudgetPerFrame);
                break;
            case WarmupTaskKind.EnemyPool:
                yield return RuntimePrefabPool.WarmupAsync(
                    (GameObject)task.Target,
                    task.Count,
                    preloadBudgetPerFrame,
                    (created, total) =>
                    {
                        float taskProgress = CalculateWeightedProgress(created, total, task.Weight);
                        UpdateLoadingProgress(progressStart, progressEnd, taskStartWeight + taskProgress, totalWeight);
                    }
                );
                break;
        }
    }

    private float CalculateWeightedProgress(int completed, int total, int weight)
    {
        if (total <= 0)
            return weight;

        return Mathf.Clamp01((float)completed / total) * weight;
    }
}
