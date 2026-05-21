using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class UpgradeManager
{
    private void EnsureMenu()
    {
        EnsureEventSystem();

        if (upgradesMenuRoot == null)
        {
            upgradesMenuRoot = UpgradeMenuFactory.CreateFallbackMenu();
        }

        upgradeMenuView ??= new UpgradeMenuView(optionButtons, optionTitleLabels, optionValueLabels, optionButtonLabels, optionRoots);
        upgradeMenuView.Clear();

        CollectExistingUpgradePanels();

        while (optionButtons.Count < Mathf.Max(1, optionSlotsToShow))
        {
            Transform panel = UpgradeMenuFactory.CreateOptionPanel(upgradesMenuRoot.transform, optionButtons.Count);
            RegisterOptionPanel(panel, optionButtons.Count);
        }

        ConfigureButtonNavigation();
        EnsureCanvasCanReceiveInput();
    }

    private void CollectExistingUpgradePanels()
    {
        if (upgradesMenuRoot == null)
            return;

        List<Transform> panelCandidates = new List<Transform>(Mathf.Max(1, optionSlotsToShow));
        Transform optionsRoot = ResolveUpgradeOptionsRoot();

        if (optionsRoot != null)
        {
            CollectDirectUpgradePanelCandidates(optionsRoot, panelCandidates);
        }

        if (panelCandidates.Count == 0)
        {
            CollectDirectUpgradePanelCandidates(upgradesMenuRoot.transform, panelCandidates);
        }

        panelCandidates.Sort(CompareUpgradePanels);

        int targetCount = Mathf.Max(1, optionSlotsToShow);

        for (int i = 0; i < panelCandidates.Count && optionButtons.Count < targetCount; i++)
        {
            RegisterOptionPanel(panelCandidates[i], optionButtons.Count);
        }

        if (optionButtons.Count >= targetCount)
            return;

        Button[] buttons = upgradesMenuRoot.GetComponentsInChildren<Button>(true);

        for (int i = 0; i < buttons.Length && optionButtons.Count < targetCount; i++)
        {
            Button button = buttons[i];

            if (button == null || upgradeMenuView.ContainsButton(button) || IsUtilityButton(button))
                continue;

            RegisterExistingOptionButton(button);
        }
    }

    private Transform ResolveUpgradeOptionsRoot()
    {
        Transform cameraRoot = upgradesCameraObject != null ? upgradesCameraObject.transform : null;
        Transform optionsRoot = FindChildByName(cameraRoot, "Upgrades");

        if (optionsRoot != null)
        {
            return optionsRoot;
        }

        optionsRoot = FindChildByName(upgradesMenuRoot != null ? upgradesMenuRoot.transform : null, "Upgrades");

        if (optionsRoot != null)
        {
            return optionsRoot;
        }

        return upgradesMenuRoot != null ? upgradesMenuRoot.transform : null;
    }

    private void CollectDirectUpgradePanelCandidates(Transform root, List<Transform> panelCandidates)
    {
        if (root == null || panelCandidates == null)
            return;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);

            if (IsUpgradePanelCandidate(child))
            {
                panelCandidates.Add(child);
            }
        }
    }

    private bool IsUpgradePanelCandidate(Transform candidate)
    {
        if (candidate == null)
            return false;

        string normalizedName = candidate.name.Trim().ToLowerInvariant();

        if (normalizedName.StartsWith("upgrades") ||
            normalizedName.Contains("background") ||
            normalizedName.Contains("border") ||
            normalizedName.Contains("borde") ||
            normalizedName.Contains("frame") ||
            normalizedName.Contains("marco") ||
            normalizedName.Contains("outline") ||
            normalizedName.Contains("fade") ||
            normalizedName.Contains("text"))
            return false;

        return normalizedName.StartsWith("upgrade") ||
            normalizedName.Contains("upgradeoption");
    }

    private int CompareUpgradePanels(Transform left, Transform right)
    {
        int leftIndex = ExtractFirstNumber(left != null ? left.name : string.Empty);
        int rightIndex = ExtractFirstNumber(right != null ? right.name : string.Empty);

        if (leftIndex != rightIndex)
        {
            if (leftIndex < 0)
                return 1;

            if (rightIndex < 0)
                return -1;

            return leftIndex.CompareTo(rightIndex);
        }

        RectTransform leftRect = left as RectTransform;
        RectTransform rightRect = right as RectTransform;

        if (leftRect != null && rightRect != null)
        {
            return leftRect.anchoredPosition.x.CompareTo(rightRect.anchoredPosition.x);
        }

        return string.Compare(left != null ? left.name : string.Empty, right != null ? right.name : string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    private int ExtractFirstNumber(string value)
    {
        if (string.IsNullOrEmpty(value))
            return -1;

        int result = -1;

        for (int i = 0; i < value.Length; i++)
        {
            if (!char.IsDigit(value[i]))
                continue;

            result = 0;

            while (i < value.Length && char.IsDigit(value[i]))
            {
                result = result * 10 + (value[i] - '0');
                i++;
            }

            return result;
        }

        return result;
    }

    private Transform FindChildByName(Transform root, string childName)
    {
        if (root == null || string.IsNullOrWhiteSpace(childName))
            return null;

        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name.Equals(childName, StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }
        }

        return null;
    }

    private void RegisterOptionPanel(Transform panel, int index)
    {
        if (panel == null)
            return;

        Button button = FindUpgradeButton(panel);

        if (button == null)
        {
            button = UpgradeMenuFactory.CreateUpgradeButton(panel, index, upgradeButtonText);
        }

        Image panelImage = panel.GetComponent<Image>();

        if (panelImage != null && button.transform != panel)
        {
            panelImage.raycastTarget = false;
        }

        ResolvePanelLabels(panel, button, out TextMeshProUGUI titleLabel, out TextMeshProUGUI valueLabel, out TextMeshProUGUI buttonLabel);

        if (titleLabel == null)
        {
            titleLabel = UpgradeMenuFactory.CreateText("UpgradeName", panel, string.Empty, 30f, TextAlignmentOptions.Center);
            UpgradeMenuFactory.ConfigureTextRect(titleLabel, new Vector2(0f, 130f), new Vector2(320f, 110f));
        }

        if (valueLabel == null)
        {
            valueLabel = UpgradeMenuFactory.CreateText("UpgradeValue", panel, string.Empty, 28f, TextAlignmentOptions.Center);
            UpgradeMenuFactory.ConfigureTextRect(valueLabel, new Vector2(0f, 30f), new Vector2(320f, 120f));
        }

        if (buttonLabel == null)
        {
            buttonLabel = UpgradeMenuFactory.CreateText("UpgradeButtonText", button.transform, upgradeButtonText, 24f, TextAlignmentOptions.Center);
            UpgradeMenuFactory.ConfigureStretch(buttonLabel.rectTransform, new Vector2(12f, 6f), new Vector2(-12f, -6f));
        }

        UpgradeMenuFactory.ConfigureUpgradeButton(button, buttonLabel, upgradeButtonText);
        titleLabel.raycastTarget = false;
        valueLabel.raycastTarget = false;
        buttonLabel.raycastTarget = false;

        upgradeMenuView.Add(button, titleLabel, valueLabel, buttonLabel, panel.gameObject);
    }

    private Button FindUpgradeButton(Transform panel)
    {
        Button[] buttons = panel.GetComponentsInChildren<Button>(true);

        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] != null && !IsUtilityButton(buttons[i]))
            {
                return buttons[i];
            }
        }

        return null;
    }

    private bool IsUtilityButton(Button button)
    {
        if (button == null)
            return true;

        string normalizedName = button.name.Trim().ToLowerInvariant();
        return normalizedName.Contains("exit") ||
            normalizedName.Contains("salir") ||
            normalizedName.Contains("back") ||
            normalizedName.Contains("menu") ||
            normalizedName.Contains("cancel");
    }

    private void RegisterExistingOptionButton(Button button)
    {
        Transform root = button.transform.parent != null ? button.transform.parent : button.transform;
        ResolvePanelLabels(root, button, out TextMeshProUGUI titleLabel, out TextMeshProUGUI valueLabel, out TextMeshProUGUI buttonLabel);

        if (titleLabel == null)
        {
            titleLabel = button.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (buttonLabel == null && titleLabel != null && titleLabel.transform.IsChildOf(button.transform))
        {
            buttonLabel = titleLabel;
            titleLabel = null;
        }

        if (titleLabel == null)
        {
            titleLabel = UpgradeMenuFactory.CreateText("UpgradeName", root, string.Empty, 30f, TextAlignmentOptions.Center);
            UpgradeMenuFactory.ConfigureTextRect(titleLabel, new Vector2(0f, 80f), new Vector2(320f, 90f));
        }

        if (valueLabel == null)
        {
            valueLabel = UpgradeMenuFactory.CreateText("UpgradeValue", root, string.Empty, 26f, TextAlignmentOptions.Center);
            UpgradeMenuFactory.ConfigureTextRect(valueLabel, new Vector2(0f, 0f), new Vector2(320f, 100f));
        }

        if (buttonLabel == null)
        {
            buttonLabel = UpgradeMenuFactory.CreateText("UpgradeButtonText", button.transform, upgradeButtonText, 24f, TextAlignmentOptions.Center);
            UpgradeMenuFactory.ConfigureStretch(buttonLabel.rectTransform, new Vector2(12f, 6f), new Vector2(-12f, -6f));
        }

        UpgradeMenuFactory.ConfigureUpgradeButton(button, buttonLabel, upgradeButtonText);
        titleLabel.raycastTarget = false;
        valueLabel.raycastTarget = false;
        buttonLabel.raycastTarget = false;

        upgradeMenuView.Add(button, titleLabel, valueLabel, buttonLabel, root.gameObject);
    }

    private void ResolvePanelLabels(
        Transform root,
        Button button,
        out TextMeshProUGUI titleLabel,
        out TextMeshProUGUI valueLabel,
        out TextMeshProUGUI buttonLabel)
    {
        titleLabel = null;
        valueLabel = null;
        buttonLabel = null;

        if (root == null)
            return;

        TextMeshProUGUI[] labels = root.GetComponentsInChildren<TextMeshProUGUI>(true);

        for (int i = 0; i < labels.Length; i++)
        {
            TextMeshProUGUI label = labels[i];

            if (label == null)
                continue;

            bool isInsideButton = button != null && label.transform.IsChildOf(button.transform);
            string normalizedName = label.name.Trim().ToLowerInvariant();
            string normalizedText = label.text != null ? label.text.Trim().ToLowerInvariant() : string.Empty;

            if (isInsideButton)
            {
                if (buttonLabel == null)
                {
                    buttonLabel = label;
                }

                label.raycastTarget = false;
                continue;
            }

            if (titleLabel == null && ContainsAny(normalizedName, "name", "nombre", "title", "titulo", "upgrade_name"))
            {
                titleLabel = label;
            }
            else if (valueLabel == null && (ContainsAny(normalizedName, "percent", "porcent", "value", "valor", "amount") || normalizedText.Contains("%")))
            {
                valueLabel = label;
            }

            label.raycastTarget = false;
        }

        for (int i = 0; i < labels.Length; i++)
        {
            TextMeshProUGUI label = labels[i];

            if (label == null || label == buttonLabel || (button != null && label.transform.IsChildOf(button.transform)))
                continue;

            if (titleLabel == null)
            {
                titleLabel = label;
                continue;
            }

            if (valueLabel == null && label != titleLabel)
            {
                valueLabel = label;
                return;
            }
        }
    }

    private bool ContainsAny(string value, params string[] tokens)
    {
        if (string.IsNullOrEmpty(value) || tokens == null)
            return false;

        for (int i = 0; i < tokens.Length; i++)
        {
            if (!string.IsNullOrEmpty(tokens[i]) && value.Contains(tokens[i]))
            {
                return true;
            }
        }

        return false;
    }

    private void ConfigureButtonNavigation()
    {
        upgradeMenuView?.ConfigureButtonNavigation();
    }

    private void EnsureCanvasCanReceiveInput()
    {
        if (upgradesMenuRoot == null)
            return;

        Canvas canvas = upgradesMenuRoot.GetComponentInParent<Canvas>(true);

        if (canvas == null)
            return;

        if (canvas.transform.localScale.sqrMagnitude < 0.001f)
        {
            canvas.transform.localScale = Vector3.one;
        }

        if (canvas.renderMode != RenderMode.ScreenSpaceOverlay && canvas.worldCamera == null && upgradesCameraObject != null)
        {
            canvas.worldCamera = upgradesCameraObject.GetComponent<Camera>();
        }

        if (canvas.GetComponent<GraphicRaycaster>() == null)
        {
            canvas.gameObject.AddComponent<GraphicRaycaster>();
        }
    }

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) != null)
            return;

        GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(eventSystemObject);
    }

}
