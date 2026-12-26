using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class UILoading
{
    public static UILoading CreateRuntimeOverlay(string customMessage)
    {
        GameObject root = CreateOverlayRoot();
        GameObject panel = CreateOverlayPanel(root.transform);
        TextMeshProUGUI text = CreateOverlayText(panel.transform, customMessage);
        Slider slider = CreateOverlaySlider(panel.transform);
        CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();

        UILoading loading = root.AddComponent<UILoading>();
        loading.panelRoot = panel;
        loading.loadingText = text;
        loading.progressSlider = slider;
        loading.raycastBlocker = canvasGroup;
        loading.message = LoadingMessageText;
        return loading;
    }

    private static GameObject CreateOverlayRoot()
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
        return root;
    }

    private static GameObject CreateOverlayPanel(Transform parent)
    {
        GameObject panel = new GameObject("LoadingPanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        panel.transform.SetParent(parent, false);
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
        return panel;
    }

    private static TextMeshProUGUI CreateOverlayText(Transform parent, string customMessage)
    {
        GameObject textObject = new GameObject("LoadingText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.1f, 0.5f);
        textRect.anchorMax = new Vector2(0.9f, 0.5f);
        textRect.sizeDelta = new Vector2(0f, 120f);
        textRect.anchoredPosition = new Vector2(0f, 80f);

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.fontSize = 42f;
        TMP_FontAsset loadingFont = ResolveLoadingFontAsset();

        if (loadingFont != null)
        {
            text.font = loadingFont;
        }

        text.text = LoadingMessageText;
        return text;
    }

    private static Slider CreateOverlaySlider(Transform parent)
    {
        GameObject sliderObject = new GameObject("LoadingSlider", typeof(RectTransform), typeof(Slider), typeof(Image));
        sliderObject.transform.SetParent(parent, false);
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
        return slider;
    }
}
