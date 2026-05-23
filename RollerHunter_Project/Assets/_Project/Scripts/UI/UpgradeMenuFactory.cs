using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class UpgradeMenuFactory
{
    public static GameObject CreateFallbackMenu()
    {
        GameObject canvasObject = new GameObject("UpgradesCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject("UpgradesMenu", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        panel.transform.SetParent(canvasObject.transform, false);

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(760f, 460f);

        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0.04f, 0.04f, 0.05f, 0.92f);

        VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(36, 36, 36, 36);
        layout.spacing = 18f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        TextMeshProUGUI title = CreateText("Title", panel.transform, "UPGRADE", 42f, TextAlignmentOptions.Center);
        LayoutElement titleLayout = title.gameObject.AddComponent<LayoutElement>();
        titleLayout.preferredHeight = 70f;

        return panel;
    }

    public static Transform CreateOptionPanel(Transform parent, int index)
    {
        GameObject panelObject = new GameObject("Upgrade" + (index + 1) + "_Runtime", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        panelObject.transform.SetParent(parent, false);

        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(390f, 580f);
        panelRect.anchoredPosition = new Vector2((index - 1) * 395f, 0f);

        Image image = panelObject.GetComponent<Image>();
        image.color = new Color(0.13f, 0.14f, 0.16f, 0.9f);

        LayoutElement layout = panelObject.GetComponent<LayoutElement>();
        layout.preferredWidth = 390f;
        layout.preferredHeight = 580f;

        return panelObject.transform;
    }

    public static Button CreateUpgradeButton(Transform parent, int index, string buttonText)
    {
        GameObject buttonObject = new GameObject("UpgradeButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(240f, 64f);
        buttonRect.anchoredPosition = new Vector2(0f, -205f);

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.9f, 0.12f, 0.18f, 1f);

        Button button = buttonObject.GetComponent<Button>();
        ConfigureUpgradeButton(button, null, buttonText);
        return button;
    }

    public static void ConfigureUpgradeButton(Button button, TextMeshProUGUI buttonLabel, string buttonText)
    {
        if (button == null)
            return;

        Image image = button.targetGraphic as Image;

        if (image == null)
        {
            image = button.GetComponent<Image>();
        }

        if (image == null)
        {
            image = button.gameObject.AddComponent<Image>();
            image.color = new Color(0.9f, 0.12f, 0.18f, 1f);
        }

        if (image.color.a <= 0.01f)
        {
            image.color = new Color(0.9f, 0.12f, 0.18f, 1f);
        }

        image.raycastTarget = true;
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.interactable = true;

        Color normalColor = image.color;
        ColorBlock colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = Color.Lerp(normalColor, Color.white, 0.18f);
        colors.pressedColor = Color.Lerp(normalColor, Color.black, 0.2f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(normalColor.r, normalColor.g, normalColor.b, 0.45f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        if (buttonLabel != null)
        {
            buttonLabel.text = buttonText;
            buttonLabel.raycastTarget = false;
        }
    }

    public static void ConfigureTextRect(TextMeshProUGUI text, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        if (text == null)
            return;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
    }

    public static void ConfigureStretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        if (rect == null)
            return;

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    public static TextMeshProUGUI CreateText(string objectName, Transform parent, string value, float fontSize, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;

        return text;
    }
}
