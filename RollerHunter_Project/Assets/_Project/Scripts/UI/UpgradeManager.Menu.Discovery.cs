using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class UpgradeManager
{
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
}
