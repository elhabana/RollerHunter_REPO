using System.Collections.Generic;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;

public partial class UILoading : MonoBehaviour
{
    private static UILoading persistentTransitionInstance;
    private static UILoading sceneInstance;
    private const int LoadingCanvasSortingOrder = 32760;
    private const int ComicCanvasSortingOrder = 32767;
    private const string LoadingMessageText = "Loading";
    private const string LoadingFontAssetName = "Fifties Movies SDF 1";
    private const string LoadingFontAssetPath = "Assets/_Project/Art/Fonts/Fifties Movies SDF 1.asset";

    [Header("References")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TMP_Text loadingText;
    [SerializeField] private Slider progressSlider;
    [SerializeField] private CanvasGroup raycastBlocker;
    [SerializeField] private TMP_FontAsset loadingFont;

    [Header("Content")]
    [SerializeField] private string message = LoadingMessageText;
    [SerializeField] private bool showOnAwake = true;
    [SerializeField] private float minimumVisibleDuration = 1f;
    [SerializeField] private bool hideSiblingUiDuringLoading = false;

    [Header("Comic")]
    [SerializeField] private VideoClip comicClip;

    public bool IsVisible => panelRoot != null && panelRoot.activeInHierarchy;
    public static bool IsAnyVisible => IsLoadingVisible(persistentTransitionInstance) || IsLoadingVisible(sceneInstance);
    public static UILoading PersistentTransitionInstance => persistentTransitionInstance;
    public float MinimumVisibleDuration => Mathf.Max(0f, minimumVisibleDuration);
    public float CurrentProgress => progressSlider != null ? progressSlider.value : 0f;
    public bool HasComicClip => comicClip != null;
    public bool IsPersistentTransitionInstance => persistentTransitionInstance == this && isPersistentAcrossScenes;

    private float shownAtTime;
    private bool hasWarnedMissingReferences;
    private bool isPersistentAcrossScenes;
    private bool hasBeenShown;
    private GameObject persistenceRoot;
    private Canvas ownerCanvas;
    private Canvas loadingPanelCanvas;
    private bool previousOverrideSorting;
    private int previousSortingOrder;
    private bool hasStoredCanvasSortingState;
    private bool previousPanelOverrideSorting;
    private int previousPanelSortingOrder;
    private bool hasStoredPanelCanvasSortingState;
    private bool hasStoredCursorState;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLockMode;
    private static TMP_FontAsset cachedLoadingFont;
    private readonly List<HiddenSiblingState> hiddenSiblingStates = new List<HiddenSiblingState>();

    private struct HiddenSiblingState
    {
        public GameObject GameObject;
        public bool WasActive;
    }

    private void Awake()
    {
        TryAutoBind();
        InitializeComicForLoading();
        ownerCanvas = GetComponent<Canvas>();
        sceneInstance = this;

        if (persistentTransitionInstance != null && persistentTransitionInstance != this)
        {
            Hide();
            return;
        }

        if (showOnAwake)
        {
            Show();
        }
        else
        {
            Hide();
        }
    }

    public void Show()
    {
        Show(message);
    }

    public void Show(string customMessage)
    {
        EnsureLoadingHierarchyIsActive();
        TryAutoBind();
        MarkShownTimeIfNeeded();
        ApplyLoadingMessage(customMessage);

        if (progressSlider != null && !IsVisible)
        {
            SetProgress(0f);
        }

        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
        }

        GameplayHudVisibility.HideGameplayIntroIconsForLoading();
        SetMouseBlocking(true);
        HideCursorForLoading();
        ApplySiblingUiVisibilityForShow();
        PromoteLoadingCanvas();
    }

    public void Hide()
    {
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }

        SetMouseBlocking(false);
        RestoreCursorAfterLoading();

        if (hideSiblingUiDuringLoading)
        {
            RestoreSiblingUiAfterLoading();
        }

        RestoreCanvasSorting();
    }

    public void UpdateMessage(string customMessage)
    {
        TryAutoBind();
        ApplyLoadingMessage(customMessage);
    }

    public void SetProgress(float progress)
    {
        if (progressSlider != null)
        {
            progressSlider.value = Mathf.Clamp01(progress);
        }
    }

    public float GetRemainingVisibleTime()
    {
        return Mathf.Max(0f, MinimumVisibleDuration - (Time.unscaledTime - shownAtTime));
    }

    public void BeginPersistentTransition(string customMessage)
    {
        Show(customMessage);
        isPersistentAcrossScenes = true;
        persistentTransitionInstance = this;
        persistenceRoot = transform.root != null ? transform.root.gameObject : gameObject;

        if (persistenceRoot.transform.parent != null)
        {
            persistenceRoot.transform.SetParent(null, true);
        }

        DontDestroyOnLoad(persistenceRoot);
    }

    public void EndPersistentTransition()
    {
        if (persistentTransitionInstance == this)
        {
            persistentTransitionInstance = null;
        }

        isPersistentAcrossScenes = false;
    }

    public void HideAndReleasePersistentTransition()
    {
        bool wasPersistentTransition = IsPersistentTransitionInstance;
        Hide();
        EndPersistentTransition();

        if (wasPersistentTransition)
        {
            Destroy(persistenceRoot != null ? persistenceRoot : gameObject);
        }
    }

    public static UILoading ResolveActiveInstance()
    {
        if (IsLoadingVisible(persistentTransitionInstance))
            return persistentTransitionInstance;

        if (IsLoadingVisible(sceneInstance))
            return sceneInstance;

        if (persistentTransitionInstance != null)
            return persistentTransitionInstance;

        if (sceneInstance != null)
            return sceneInstance;

        sceneInstance = FindFirstObjectByType<UILoading>(FindObjectsInactive.Include);
        return sceneInstance;
    }

    private static bool IsLoadingVisible(UILoading loading)
    {
        return loading != null && loading.IsVisible;
    }

    private void MarkShownTimeIfNeeded()
    {
        if (hasBeenShown)
            return;

        shownAtTime = Time.unscaledTime;
        hasBeenShown = true;
    }

    private void ApplyLoadingMessage(string customMessage)
    {
        if (loadingText != null)
        {
            ApplyLoadingFont(loadingText);
            loadingText.text = LoadingMessageText;
        }
    }

    private void ApplyLoadingFont(TMP_Text targetText)
    {
        if (targetText == null)
            return;

        TMP_FontAsset resolvedFont = ResolveLoadingFont();

        if (resolvedFont != null)
        {
            targetText.font = resolvedFont;
        }
    }

    private TMP_FontAsset ResolveLoadingFont()
    {
        if (loadingFont != null)
            return loadingFont;

        loadingFont = ResolveLoadingFontAsset();
        return loadingFont;
    }

    private static TMP_FontAsset ResolveLoadingFontAsset()
    {
        if (cachedLoadingFont != null)
            return cachedLoadingFont;

        TMP_FontAsset[] loadedFonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();

        for (int i = 0; i < loadedFonts.Length; i++)
        {
            TMP_FontAsset fontAsset = loadedFonts[i];

            if (fontAsset != null && fontAsset.name == LoadingFontAssetName)
            {
                cachedLoadingFont = fontAsset;
                return cachedLoadingFont;
            }
        }

#if UNITY_EDITOR
        cachedLoadingFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LoadingFontAssetPath);
#endif

        return cachedLoadingFont;
    }

    private void EnsureLoadingHierarchyIsActive()
    {
        Transform current = transform;

        while (current != null)
        {
            if (!current.gameObject.activeSelf)
            {
                current.gameObject.SetActive(true);
            }

            current = current.parent;
        }
    }
}
