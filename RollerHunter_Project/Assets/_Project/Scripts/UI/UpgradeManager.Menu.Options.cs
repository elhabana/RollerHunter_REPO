using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class UpgradeManager
{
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
}
