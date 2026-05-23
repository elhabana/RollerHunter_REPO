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

    private bool TryBindComicRawImage(bool logMissingReference = true)
    {
        if (comicImage == null || comicVideoPlayer == null)
            BindExistingComicRawImage();

        if (comicImage == null || comicVideoPlayer == null)
        {
            if (logMissingReference)
            {
                Debug.LogWarning("UILoading needs a child RawImage with a VideoPlayer to play the comic.", this);
            }

            return false;
        }

        EnsureComicObjectHierarchyIsActive();

        comicCanvasGroup = comicImage.GetComponent<CanvasGroup>();

        if (comicCanvasGroup == null)
        {
            comicCanvasGroup = comicImage.gameObject.AddComponent<CanvasGroup>();
        }

        comicOverlayCanvas = comicImage.GetComponent<Canvas>();

        if (comicOverlayCanvas == null)
        {
            comicOverlayCanvas = comicImage.gameObject.AddComponent<Canvas>();
        }

        comicOverlayCanvas.overrideSorting = true;
        comicOverlayCanvas.sortingOrder = ComicCanvasSortingOrder;

        if (comicAudioSource == null)
        {
            comicAudioSource = comicImage.GetComponent<AudioSource>();

            if (comicAudioSource == null)
            {
                comicAudioSource = comicImage.gameObject.AddComponent<AudioSource>();
            }
        }

        if (comicRenderTexture == null)
        {
            comicRenderTexture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
            comicRenderTexture.name = "ComicRenderTexture";
            comicRenderTexture.Create();
        }

        comicImage.texture = comicRenderTexture;
        comicVideoPlayer.playOnAwake = false;
        comicVideoPlayer.isLooping = false;
        comicVideoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        comicVideoPlayer.renderMode = VideoRenderMode.RenderTexture;
        comicVideoPlayer.targetTexture = comicRenderTexture;
        comicVideoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        comicVideoPlayer.controlledAudioTrackCount = 1;
        comicVideoPlayer.EnableAudioTrack(0, true);
        comicVideoPlayer.SetTargetAudioSource(0, comicAudioSource);

        comicAudioSource.playOnAwake = false;
        comicAudioSource.loop = false;
        comicAudioSource.spatialBlend = 0f;
        EnsureComicSkipPrompt();
        HideComicVisualOnly();
        return true;
    }

    private void BindExistingComicRawImage()
    {
        if (TryBindSerializedComicReferences())
            return;

        if (TryBindComicFromGameplayCameraPath())
            return;

        if (TryBindComicFromChildren())
            return;

        TryBindComicFromScene();
    }

    private bool TryBindComicFromGameplayCameraPath()
    {
        Transform comicTransform = FindSceneTransformByPath(
            "Cams",
            "CameraRoot",
            "MainCamera",
            "UiLoading",
            "LoadingPanel",
            "ComicVideo"
        ) ?? FindSceneTransformByPath(
            "Cams",
            "CameraRoot",
            "MainCamera",
            "UILoading",
            "LoadingPanel",
            "ComicVideo"
        );

        if (comicTransform == null)
            return false;

        RawImage rawImage = comicTransform.GetComponent<RawImage>() ??
            comicTransform.GetComponentInChildren<RawImage>(true);
        VideoPlayer videoPlayer = comicTransform.GetComponent<VideoPlayer>() ??
            comicTransform.GetComponentInChildren<VideoPlayer>(true);

        return TryAssignComicReferences(rawImage, videoPlayer);
    }

    private bool TryBindSerializedComicReferences()
    {
        if (comicRawImage == null && comicVideoPlayerReference == null)
            return false;

        RawImage resolvedImage = comicRawImage;
        VideoPlayer resolvedVideoPlayer = comicVideoPlayerReference;

        if (resolvedImage == null && resolvedVideoPlayer != null)
        {
            resolvedImage = resolvedVideoPlayer.GetComponent<RawImage>() ??
                resolvedVideoPlayer.GetComponentInParent<RawImage>(true) ??
                resolvedVideoPlayer.GetComponentInChildren<RawImage>(true);
        }

        if (resolvedVideoPlayer == null && resolvedImage != null)
        {
            resolvedVideoPlayer = ResolveVideoPlayerForRawImage(resolvedImage);
        }

        return TryAssignComicReferences(resolvedImage, resolvedVideoPlayer);
    }

    private bool TryBindComicFromChildren()
    {
        RawImage[] rawImages = GetComponentsInChildren<RawImage>(true);

        for (int i = 0; i < rawImages.Length; i++)
        {
            RawImage candidate = rawImages[i];

            if (candidate == null)
                continue;

            if (TryAssignComicReferences(candidate, ResolveVideoPlayerForRawImage(candidate)))
            {
                return true;
            }
        }

        return false;
    }

    private void TryBindComicFromScene()
    {
        RawImage namedFallback = null;
        VideoPlayer namedFallbackVideoPlayer = null;
        RawImage[] rawImages = FindObjectsByType<RawImage>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        for (int i = 0; i < rawImages.Length; i++)
        {
            RawImage candidate = rawImages[i];

            if (candidate == null || candidate.gameObject.scene != gameObject.scene)
                continue;

            VideoPlayer candidateVideoPlayer = ResolveVideoPlayerForRawImage(candidate);

            if (candidateVideoPlayer == null)
                continue;

            string candidateName = candidate.name.ToLowerInvariant();
            string videoName = candidateVideoPlayer.name.ToLowerInvariant();

            if (candidateName.Contains("comic") || candidateName.Contains("video") ||
                videoName.Contains("comic") || videoName.Contains("video"))
            {
                TryAssignComicReferences(candidate, candidateVideoPlayer);
                return;
            }

            namedFallback ??= candidate;
            namedFallbackVideoPlayer ??= candidateVideoPlayer;
        }

        TryAssignComicReferences(namedFallback, namedFallbackVideoPlayer);
    }

    private VideoPlayer ResolveVideoPlayerForRawImage(RawImage rawImage)
    {
        if (rawImage == null)
            return null;

        return rawImage.GetComponent<VideoPlayer>() ??
            rawImage.GetComponentInChildren<VideoPlayer>(true) ??
            rawImage.GetComponentInParent<VideoPlayer>(true);
    }

    private bool TryAssignComicReferences(RawImage rawImage, VideoPlayer videoPlayer)
    {
        if (rawImage == null || videoPlayer == null)
            return false;

        comicImage = rawImage;
        comicVideoPlayer = videoPlayer;
        comicAudioSource = videoPlayer.GetComponent<AudioSource>() ?? rawImage.GetComponent<AudioSource>();
        return true;
    }

    private Transform FindSceneTransformByPath(params string[] path)
    {
        if (path == null || path.Length == 0)
            return null;

        Scene scene = gameObject.scene;

        if (!scene.IsValid())
            return null;

        GameObject[] roots = scene.GetRootGameObjects();

        for (int i = 0; i < roots.Length; i++)
        {
            Transform root = roots[i] != null ? roots[i].transform : null;

            if (root == null || root.name != path[0])
                continue;

            Transform current = root;

            for (int j = 1; j < path.Length && current != null; j++)
            {
                current = FindDirectChildByName(current, path[j]);
            }

            if (current != null)
                return current;
        }

        return null;
    }

    private Transform FindDirectChildByName(Transform parent, string childName)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);

            if (child != null && child.name == childName)
                return child;
        }

        return null;
    }

    private void EnsureComicObjectHierarchyIsActive()
    {
        Transform current = comicImage != null ? comicImage.transform : null;

        while (current != null && current != transform.parent)
        {
            if (!current.gameObject.activeSelf)
            {
                current.gameObject.SetActive(true);
            }

            if (current == transform)
                break;

            current = current.parent;
        }
    }

    private void HandleComicPlaybackCompleted(VideoPlayer source)
    {
        comicPlaybackCompleted = true;
    }

    private void HandleComicFrameReady(VideoPlayer source, long frameIndex)
    {
        comicFirstFrameReady = true;

        if (comicVideoPlayer == null)
            return;

        comicVideoPlayer.frameReady -= HandleComicFrameReady;
        comicVideoPlayer.sendFrameReadyEvents = false;
    }

    private void PrepareComicView()
    {
        wasLoadingTextActive = loadingText != null && loadingText.gameObject.activeSelf;
        wasProgressSliderActive = progressSlider != null && progressSlider.gameObject.activeSelf;

        if (loadingText != null)
        {
            loadingText.gameObject.SetActive(false);
        }

        if (progressSlider != null)
        {
            progressSlider.gameObject.SetActive(false);
        }

        if (comicImage != null)
        {
            RectTransform comicRect = comicImage.rectTransform;
            comicRect.anchorMin = Vector2.zero;
            comicRect.anchorMax = Vector2.one;
            comicRect.offsetMin = Vector2.zero;
            comicRect.offsetMax = Vector2.zero;
            comicImage.gameObject.SetActive(true);
            comicImage.transform.SetAsLastSibling();

            if (comicOverlayCanvas != null)
            {
                comicOverlayCanvas.overrideSorting = true;
                comicOverlayCanvas.sortingOrder = ComicCanvasSortingOrder;
            }

            if (comicCanvasGroup != null)
            {
                comicCanvasGroup.alpha = 1f;
                comicCanvasGroup.interactable = false;
                comicCanvasGroup.blocksRaycasts = false;
            }

            EnsureComicSkipPrompt();

            if (comicSkipPrompt != null)
            {
                comicSkipPrompt.gameObject.SetActive(true);
                comicSkipPrompt.transform.SetAsLastSibling();
            }
        }
    }

    private void PauseGameForComic()
    {
        if (isComicPausingGame)
            return;

        previousTimeScaleBeforeComic = Time.timeScale;
        Time.timeScale = 0f;
        isComicPausingGame = true;
    }

    private void RestoreGameAfterComic()
    {
        if (!isComicPausingGame)
            return;

        Time.timeScale = previousTimeScaleBeforeComic;
        isComicPausingGame = false;
    }

    private void RestoreLoadingViewAfterComic()
    {
        HideComicVisualOnly();

        if (loadingText != null)
        {
            loadingText.gameObject.SetActive(wasLoadingTextActive);
        }

        if (progressSlider != null)
        {
            progressSlider.gameObject.SetActive(wasProgressSliderActive);
        }
    }

    private void StopComicPlayback()
    {
        if (comicVideoPlayer != null)
        {
            comicVideoPlayer.playOnAwake = false;
            comicVideoPlayer.Stop();
        }

        if (comicAudioSource != null)
        {
            comicAudioSource.Stop();
        }
    }

    private void HideComicVisualOnly()
    {
        if (comicCanvasGroup != null)
        {
            comicCanvasGroup.alpha = 0f;
            comicCanvasGroup.interactable = false;
            comicCanvasGroup.blocksRaycasts = false;
        }

        if (comicSkipPrompt != null)
        {
            comicSkipPrompt.gameObject.SetActive(false);
        }
    }

    private void EnsureComicSkipPrompt()
    {
        if (comicImage == null)
            return;

        if (comicSkipPrompt == null)
        {
            Transform existingPrompt = FindDirectChildByName(comicImage.transform, "ComicSkipPrompt");

            if (existingPrompt != null)
            {
                comicSkipPrompt = existingPrompt.GetComponent<TMP_Text>();
            }
        }

        if (comicSkipPrompt == null)
        {
            GameObject promptObject = new GameObject("ComicSkipPrompt", typeof(RectTransform), typeof(TextMeshProUGUI));
            promptObject.transform.SetParent(comicImage.transform, false);
            comicSkipPrompt = promptObject.GetComponent<TextMeshProUGUI>();
        }

        RectTransform promptRect = comicSkipPrompt.rectTransform;
        promptRect.anchorMin = new Vector2(1f, 0f);
        promptRect.anchorMax = new Vector2(1f, 0f);
        promptRect.pivot = new Vector2(1f, 0f);
        promptRect.sizeDelta = new Vector2(360f, 40f);
        promptRect.anchoredPosition = new Vector2(-26f, 22f);

        comicSkipPrompt.text = "hold space to skip";
        comicSkipPrompt.alignment = TextAlignmentOptions.BottomRight;
        comicSkipPrompt.fontSize = 16f;
        comicSkipPrompt.enableAutoSizing = false;
        comicSkipPrompt.raycastTarget = false;
        comicSkipPrompt.color = new Color(1f, 0.96f, 0.78f, 0.72f);
        ApplyLoadingFont(comicSkipPrompt);
        comicSkipPrompt.gameObject.SetActive(false);
    }

    private void SyncComicVolume()
    {
        float savedVolume = LogicaVolumen.GetSavedVolume();
        AudioListener.volume = savedVolume;

        if (comicAudioSource != null)
        {
            comicAudioSource.volume = savedVolume;
        }

        if (comicVideoPlayer != null)
        {
            comicVideoPlayer.SetDirectAudioMute(0, savedVolume <= 0.0001f);
            comicVideoPlayer.SetDirectAudioVolume(0, savedVolume);
        }
    }

    private void MuteComicPlayback()
    {
        if (comicAudioSource != null)
        {
            comicAudioSource.volume = 0f;
        }

        if (comicVideoPlayer != null)
        {
            comicVideoPlayer.SetDirectAudioMute(0, true);
            comicVideoPlayer.SetDirectAudioVolume(0, 0f);
        }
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
