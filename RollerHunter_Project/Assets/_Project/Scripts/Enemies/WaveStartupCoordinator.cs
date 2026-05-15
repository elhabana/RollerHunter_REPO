using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class WaveStartupCoordinator
{
    private readonly GameObject enemyPrefab;
    private readonly AudioClip[] waveMusicClips;
    private readonly SpawnPoint[] spawnPoints;
    private readonly EnemySpawnFeedback spawnFeedback;
    private readonly UILoading loadingPanel;
    private readonly bool preloadWaveMusicOnStart;
    private readonly bool warmupWaveAssetsInBackground;
    private readonly float transitionSceneLoadShare;
    private readonly float warmupCompletionTarget;

    public WaveStartupCoordinator(
        GameObject enemyPrefab,
        AudioClip[] waveMusicClips,
        SpawnPoint[] spawnPoints,
        EnemySpawnFeedback spawnFeedback,
        UILoading loadingPanel,
        bool preloadWaveMusicOnStart,
        bool warmupWaveAssetsInBackground,
        float transitionSceneLoadShare,
        float warmupCompletionTarget)
    {
        this.enemyPrefab = enemyPrefab;
        this.waveMusicClips = waveMusicClips;
        this.spawnPoints = spawnPoints;
        this.spawnFeedback = spawnFeedback;
        this.loadingPanel = loadingPanel;
        this.preloadWaveMusicOnStart = preloadWaveMusicOnStart;
        this.warmupWaveAssetsInBackground = warmupWaveAssetsInBackground;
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

        HashSet<AudioClip> loadedClips = new HashSet<AudioClip>();
        int clipCount = CountUniqueWaveMusicClips();

        if (clipCount <= 0)
        {
            TrySetLoadingProgress(progressEnd);
            yield break;
        }

        yield return null;

        int loadedClipCount = 0;

        for (int i = 0; i < waveMusicClips.Length; i++)
        {
            AudioClip clip = waveMusicClips[i];

            if (clip == null || !loadedClips.Add(clip))
                continue;

            clip.LoadAudioData();

            while (clip.loadState == AudioDataLoadState.Loading)
            {
                yield return null;
            }

            loadedClipCount++;
            UpdateLoadingProgress(progressStart, progressEnd, loadedClipCount, clipCount);
            yield return null;
        }
    }

    private IEnumerator WarmupWaveAssets(int startIndex, float progressStart = -1f, float progressEnd = -1f)
    {
        if (enemyPrefab == null)
        {
            TrySetLoadingProgress(progressEnd);
            yield break;
        }

        yield return null;
        yield return null;

        int totalSteps = 1;

        if (spawnFeedback != null && startIndex <= 0)
        {
            totalSteps++;
        }

        if (totalSteps <= 0)
        {
            TrySetLoadingProgress(progressEnd);
            yield break;
        }

        int completedSteps = 0;

        if (spawnFeedback != null && startIndex <= 0)
        {
            yield return spawnFeedback.WarmupAsync();
            completedSteps++;
            UpdateLoadingProgress(progressStart, progressEnd, completedSteps, totalSteps);
        }

        yield return WarmupEnemyPrefab(enemyPrefab);
        completedSteps++;
        UpdateLoadingProgress(progressStart, progressEnd, completedSteps, totalSteps);
        yield return null;
    }

    private IEnumerator WarmupEnemyPrefab(GameObject enemyPrefab)
    {
        Vector3 warmupPosition = GetWarmupPosition();
        GameObject warmupInstance = Object.Instantiate(
            enemyPrefab,
            warmupPosition,
            Quaternion.identity);

        warmupInstance.SetActive(false);
        yield return null;
        Object.Destroy(warmupInstance);
    }

    private Vector3 GetWarmupPosition()
    {
        if (spawnPoints != null)
        {
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                if (spawnPoints[i] == null)
                    continue;

                Vector3 candidate = spawnPoints[i].transform.position;

                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                {
                    return hit.position;
                }
            }
        }

        return Vector3.zero;
    }

    private void TrySetLoadingProgress(float progress)
    {
        if (loadingPanel == null || progress < 0f)
            return;

        loadingPanel.SetProgress(progress);
    }

    private void UpdateLoadingProgress(float progressStart, float progressEnd, int completedSteps, int totalSteps)
    {
        if (loadingPanel == null || progressStart < 0f || progressEnd < progressStart || totalSteps <= 0)
            return;

        float t = Mathf.Clamp01((float)completedSteps / totalSteps);
        loadingPanel.SetProgress(Mathf.Lerp(progressStart, progressEnd, t));
    }

    private int CountUniqueWaveMusicClips()
    {
        HashSet<AudioClip> uniqueClips = new HashSet<AudioClip>();

        for (int i = 0; i < waveMusicClips.Length; i++)
        {
            AudioClip clip = waveMusicClips[i];

            if (clip != null)
            {
                uniqueClips.Add(clip);
            }
        }

        return uniqueClips.Count;
    }
}
