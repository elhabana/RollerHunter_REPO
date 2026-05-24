using System.Collections;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public partial class UILoading
{
    private const float ComicSkipHoldDuration = 1f;
    private const string GameplayScenePath = "Assets/_Project/Scenes/Gameplay.unity";
    private const string DefaultComicClipAssetPath = "Assets/_Project/Art/Assets/Comic.mp4";

    [SerializeField] private RawImage comicRawImage;
    [SerializeField] private VideoPlayer comicVideoPlayerReference;

    private RawImage comicImage;
    private CanvasGroup comicCanvasGroup;
    private Canvas comicOverlayCanvas;
    private TMP_Text comicSkipPrompt;
    private VideoPlayer comicVideoPlayer;
    private AudioSource comicAudioSource;
    private RenderTexture comicRenderTexture;
    private bool comicPlaybackCompleted;
    private bool comicFirstFrameReady;
    private bool wasLoadingTextActive;
    private bool wasProgressSliderActive;
    private float previousTimeScaleBeforeComic;
    private bool isComicPausingGame;

    private void InitializeComicForLoading()
    {
        ResolveComicClipIfNeeded();

        if (!TryBindComicRawImage(false))
            return;

        StopComicPlayback();
        HideComicVisualOnly();
    }

    public void PreloadComicIfConfigured()
    {
        ResolveComicClipIfNeeded();

        if (comicClip == null || !TryBindComicRawImage(true))
            return;

        if (!comicVideoPlayer.isActiveAndEnabled)
            return;

        if (comicVideoPlayer.isPlaying)
        {
            comicVideoPlayer.Stop();
        }

        if (comicVideoPlayer.clip != comicClip)
        {
            comicVideoPlayer.clip = comicClip;
        }

        comicVideoPlayer.sendFrameReadyEvents = false;

        if (!comicVideoPlayer.isPrepared)
        {
            comicVideoPlayer.Prepare();
        }
    }

    public IEnumerator PrimeComicFirstFrameIfConfigured()
    {
        ResolveComicClipIfNeeded();

        if (comicClip == null || !TryBindComicRawImage(true))
            yield break;

        while (!comicVideoPlayer.isPrepared)
        {
            SyncComicVolume();
            yield return null;
        }
    }

    public IEnumerator PlayComicIfConfigured()
    {
        Show();
        ResolveComicClipIfNeeded();

        if (comicClip == null || !TryBindComicRawImage(true))
            yield break;

        PauseGameForComic();

        if (!comicVideoPlayer.isActiveAndEnabled)
        {
            Debug.LogWarning("Comic video player could not be activated. Skipping comic playback.", this);
            RestoreGameAfterComic();
            RestoreLoadingViewAfterComic();
            yield break;
        }

        comicPlaybackCompleted = false;
        comicFirstFrameReady = false;
        comicVideoPlayer.loopPointReached -= HandleComicPlaybackCompleted;
        comicVideoPlayer.loopPointReached += HandleComicPlaybackCompleted;
        comicVideoPlayer.frameReady -= HandleComicFrameReady;
        comicVideoPlayer.frameReady += HandleComicFrameReady;
        comicVideoPlayer.sendFrameReadyEvents = true;

        if (comicVideoPlayer.clip != comicClip)
        {
            comicVideoPlayer.clip = comicClip;
        }

        if (!comicVideoPlayer.isPrepared)
        {
            comicVideoPlayer.Prepare();
        }

        while (!comicVideoPlayer.isPrepared)
        {
            SyncComicVolume();
            yield return null;
        }

        MuteComicPlayback();
        comicVideoPlayer.Play();

        while (!comicFirstFrameReady)
        {
            yield return null;
        }

        PrepareComicView();
        SyncComicVolume();

        float heldSkipTime = 0f;

        while (!comicPlaybackCompleted)
        {
            SyncComicVolume();

            if (Input.GetKey(KeyCode.Space))
            {
                heldSkipTime += Time.unscaledDeltaTime;

                if (heldSkipTime >= ComicSkipHoldDuration)
                {
                    break;
                }
            }
            else
            {
                heldSkipTime = 0f;
            }

            yield return null;
        }

        StopComicPlayback();
        comicVideoPlayer.loopPointReached -= HandleComicPlaybackCompleted;
        comicVideoPlayer.frameReady -= HandleComicFrameReady;
        comicVideoPlayer.sendFrameReadyEvents = false;
        RestoreGameAfterComic();
        RestoreLoadingViewAfterComic();
    }

    private void ResolveComicClipIfNeeded()
    {
        if (comicClip != null || !IsGameplaySceneInstance())
            return;

#if UNITY_EDITOR
        comicClip = AssetDatabase.LoadAssetAtPath<VideoClip>(DefaultComicClipAssetPath);
#endif
    }

    private bool IsGameplaySceneInstance()
    {
        Scene scene = gameObject.scene;
        return scene.IsValid() && scene.path == GameplayScenePath;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        ResolveComicClipIfNeeded();
    }
#endif

    private void OnDestroy()
    {
        if (sceneInstance == this)
        {
            sceneInstance = null;
        }

        if (persistentTransitionInstance == this)
        {
            persistentTransitionInstance = null;
        }

        StopComicPlayback();
        RestoreGameAfterComic();

        if (comicRenderTexture != null)
        {
            comicRenderTexture.Release();
            Destroy(comicRenderTexture);
            comicRenderTexture = null;
        }
    }
}
