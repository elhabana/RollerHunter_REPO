using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class RuntimeAudioPreloader
{
    public static IEnumerator LoadAsync(AudioClip clip)
    {
        if (clip == null || clip.loadType == AudioClipLoadType.Streaming)
            yield break;

        if (clip.loadState == AudioDataLoadState.Unloaded)
        {
            clip.LoadAudioData();
        }

        while (clip.loadState == AudioDataLoadState.Loading)
        {
            yield return null;
        }
    }

    public static IEnumerator LoadAllAsync(IEnumerable<AudioClip> clips, int budgetPerFrame, Action<int, int> onProgress)
    {
        if (clips == null)
        {
            onProgress?.Invoke(0, 0);
            yield break;
        }

        List<AudioClip> uniqueClips = new List<AudioClip>();
        HashSet<AudioClip> seenClips = new HashSet<AudioClip>();

        foreach (AudioClip clip in clips)
        {
            if (clip == null || !seenClips.Add(clip))
                continue;

            uniqueClips.Add(clip);
        }

        int total = uniqueClips.Count;
        int loaded = 0;
        int frameBudget = Mathf.Max(1, budgetPerFrame);
        onProgress?.Invoke(loaded, total);

        for (int i = 0; i < uniqueClips.Count; i++)
        {
            yield return LoadAsync(uniqueClips[i]);
            loaded++;
            onProgress?.Invoke(loaded, total);

            if (loaded % frameBudget == 0)
            {
                yield return null;
            }
        }
    }
}
