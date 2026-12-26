using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public partial class UILoading
{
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
}
