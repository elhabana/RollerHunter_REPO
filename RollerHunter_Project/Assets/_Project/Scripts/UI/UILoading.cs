using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class UILoading : MonoBehaviour
{
    private static UILoading persistentTransitionInstance;
    private const int LoadingCanvasSortingOrder = 20000;

    [Header("References")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TMP_Text loadingText;
    [SerializeField] private Slider progressSlider;
    [SerializeField] private CanvasGroup raycastBlocker;

    [Header("Content")]
    [SerializeField] private string message = "Cargando...";
    [SerializeField] private bool showOnAwake = true;
    [SerializeField] private float minimumVisibleDuration = 1f;
    [SerializeField] private bool hideSiblingUiDuringLoading = false;

    public bool IsVisible => panelRoot != null && panelRoot.activeSelf;
    public float MinimumVisibleDuration => Mathf.Max(0f, minimumVisibleDuration);
    public float CurrentProgress => progressSlider != null ? progressSlider.value : 0f;
    public bool IsPersistentTransitionInstance => persistentTransitionInstance == this && isPersistentAcrossScenes;

    private float shownAtTime;
    private bool hasWarnedMissingReferences;
    private bool isPersistentAcrossScenes;
    private bool hasBeenShown;
    private GameObject persistenceRoot;
    private Canvas ownerCanvas;
    private bool previousOverrideSorting;
    private int previousSortingOrder;
    private bool hasStoredCanvasSortingState;
    private bool hasStoredCursorState;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLockMode;
    private readonly List<HiddenSiblingState> hiddenSiblingStates = new List<HiddenSiblingState>();

    private struct HiddenSiblingState
    {
        public GameObject GameObject;
        public bool WasActive;
    }

    private void Awake()
    {
        TryAutoBind();
        ownerCanvas = GetComponent<Canvas>();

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
        TryAutoBind();
        if (!hasBeenShown)
        {
            shownAtTime = Time.unscaledTime;
            hasBeenShown = true;
        }

        if (loadingText != null)
        {
            loadingText.text = string.IsNullOrWhiteSpace(customMessage) ? message : customMessage;
        }

        if (progressSlider != null && !IsVisible)
        {
            SetProgress(0f);
        }

        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
        }

        SetMouseBlocking(true);
        HideCursorForLoading();

        if (hideSiblingUiDuringLoading)
        {
            HideSiblingUiDuringLoading();
        }
        else
        {
            hiddenSiblingStates.Clear();
        }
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

        if (loadingText != null)
        {
            loadingText.text = string.IsNullOrWhiteSpace(customMessage) ? message : customMessage;
        }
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
        if (persistentTransitionInstance != null)
            return persistentTransitionInstance;

        return FindFirstObjectByType<UILoading>(FindObjectsInactive.Include);
    }

    public static UILoading CreateRuntimeOverlay(string customMessage)
    {
        GameObject root = new GameObject("UILoading_Runtime", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = LoadingCanvasSortingOrder;

        CanvasScaler canvasScaler = root.GetComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasScaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject("LoadingPanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        panel.transform.SetParent(root.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = Color.black;

        CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        GameObject textObject = new GameObject("LoadingText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(panel.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.1f, 0.5f);
        textRect.anchorMax = new Vector2(0.9f, 0.5f);
        textRect.sizeDelta = new Vector2(0f, 120f);
        textRect.anchoredPosition = new Vector2(0f, 80f);

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.fontSize = 42f;
        text.text = string.IsNullOrWhiteSpace(customMessage) ? "Cargando..." : customMessage;

        GameObject sliderObject = new GameObject("LoadingSlider", typeof(RectTransform), typeof(Slider), typeof(Image));
        sliderObject.transform.SetParent(panel.transform, false);
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
        sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.sizeDelta = new Vector2(520f, 18f);
        sliderRect.anchoredPosition = new Vector2(0f, -35f);

        Image sliderBackground = sliderObject.GetComponent<Image>();
        sliderBackground.color = new Color(0.18f, 0.18f, 0.18f, 1f);

        GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(sliderObject.transform, false);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Image fillImage = fillObject.GetComponent<Image>();
        fillImage.color = Color.white;

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0f;
        slider.transition = Selectable.Transition.None;
        slider.fillRect = fillRect;
        slider.targetGraphic = sliderBackground;

        UILoading loading = root.AddComponent<UILoading>();
        loading.panelRoot = panel;
        loading.loadingText = text;
        loading.progressSlider = slider;
        loading.raycastBlocker = canvasGroup;
        loading.message = string.IsNullOrWhiteSpace(customMessage) ? "Cargando..." : customMessage;
        return loading;
    }

    private void TryAutoBind()
    {
        if (ownerCanvas == null)
        {
            ownerCanvas = GetComponent<Canvas>();
        }

        if (panelRoot == null)
        {
            Transform panelTransform = transform.Find("LoadingPanel");

            if (panelTransform != null)
            {
                panelRoot = panelTransform.gameObject;
            }
        }

        if (loadingText == null && panelRoot != null)
        {
            loadingText = panelRoot.GetComponentInChildren<TMP_Text>(true);
        }

        if (progressSlider == null && panelRoot != null)
        {
            progressSlider = panelRoot.GetComponentInChildren<Slider>(true);
        }

        if (raycastBlocker == null && panelRoot != null)
        {
            raycastBlocker = panelRoot.GetComponent<CanvasGroup>();

            if (raycastBlocker == null)
            {
                raycastBlocker = panelRoot.AddComponent<CanvasGroup>();
            }
        }

        WarnIfReferencesAreMissing();
    }

    private void SetMouseBlocking(bool isBlocking)
    {
        if (raycastBlocker == null)
        {
            TryAutoBind();
        }

        if (raycastBlocker == null)
            return;

        raycastBlocker.interactable = isBlocking;
        raycastBlocker.blocksRaycasts = isBlocking;
    }

    private void HideCursorForLoading()
    {
        if (!hasStoredCursorState)
        {
            previousCursorVisible = Cursor.visible;
            previousCursorLockMode = Cursor.lockState;
            hasStoredCursorState = true;
        }

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.None;
    }

    private void RestoreCursorAfterLoading()
    {
        if (!hasStoredCursorState)
            return;

        Cursor.visible = previousCursorVisible;
        Cursor.lockState = previousCursorLockMode;
        hasStoredCursorState = false;
    }

    private void WarnIfReferencesAreMissing()
    {
        if (hasWarnedMissingReferences)
            return;

        if (panelRoot != null && progressSlider != null)
            return;

        Debug.LogWarning(
            "UILoading tiene referencias sin resolver. Revisa LoadingPanel y Slider en el inspector.",
            this
        );
        hasWarnedMissingReferences = true;
    }

    private void PromoteLoadingCanvas()
    {
        if (ownerCanvas == null)
            return;

        if (!hasStoredCanvasSortingState)
        {
            previousOverrideSorting = ownerCanvas.overrideSorting;
            previousSortingOrder = ownerCanvas.sortingOrder;
            hasStoredCanvasSortingState = true;
        }

        ownerCanvas.overrideSorting = true;
        ownerCanvas.sortingOrder = LoadingCanvasSortingOrder;
    }

    private void RestoreCanvasSorting()
    {
        if (ownerCanvas == null || !hasStoredCanvasSortingState)
            return;

        ownerCanvas.overrideSorting = previousOverrideSorting;
        ownerCanvas.sortingOrder = previousSortingOrder;
        hasStoredCanvasSortingState = false;
    }

    private void HideSiblingUiDuringLoading()
    {
        if (panelRoot == null)
            return;

        hiddenSiblingStates.Clear();
        Transform root = panelRoot.transform.parent != null ? panelRoot.transform.parent : transform;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);

            if (child == null || child.gameObject == panelRoot)
                continue;

            hiddenSiblingStates.Add(new HiddenSiblingState
            {
                GameObject = child.gameObject,
                WasActive = child.gameObject.activeSelf
            });

            child.gameObject.SetActive(false);
        }
    }

    private void RestoreSiblingUiAfterLoading()
    {
        for (int i = 0; i < hiddenSiblingStates.Count; i++)
        {
            HiddenSiblingState state = hiddenSiblingStates[i];

            if (state.GameObject != null)
            {
                state.GameObject.SetActive(state.WasActive);
            }
        }

        hiddenSiblingStates.Clear();
    }

}
