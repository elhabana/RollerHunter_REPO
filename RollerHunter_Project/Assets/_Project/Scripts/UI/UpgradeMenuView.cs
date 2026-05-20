using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class UpgradeMenuView
{
    private readonly List<Button> optionButtons;
    private readonly List<TextMeshProUGUI> optionTitleLabels;
    private readonly List<TextMeshProUGUI> optionValueLabels;
    private readonly List<TextMeshProUGUI> optionButtonLabels;
    private readonly List<GameObject> optionRoots;

    public UpgradeMenuView(
        List<Button> optionButtons,
        List<TextMeshProUGUI> optionTitleLabels,
        List<TextMeshProUGUI> optionValueLabels,
        List<TextMeshProUGUI> optionButtonLabels,
        List<GameObject> optionRoots)
    {
        this.optionButtons = optionButtons;
        this.optionTitleLabels = optionTitleLabels;
        this.optionValueLabels = optionValueLabels;
        this.optionButtonLabels = optionButtonLabels;
        this.optionRoots = optionRoots;
    }

    public void Clear()
    {
        optionButtons.Clear();
        optionTitleLabels.Clear();
        optionValueLabels.Clear();
        optionButtonLabels.Clear();
        optionRoots.Clear();
    }

    public bool ContainsButton(Button button)
    {
        return optionButtons.Contains(button);
    }

    public void Add(
        Button button,
        TextMeshProUGUI titleLabel,
        TextMeshProUGUI valueLabel,
        TextMeshProUGUI buttonLabel,
        GameObject root)
    {
        optionButtons.Add(button);
        optionTitleLabels.Add(titleLabel);
        optionValueLabels.Add(valueLabel);
        optionButtonLabels.Add(buttonLabel);
        optionRoots.Add(root);
    }

    public void ConfigureButtonNavigation()
    {
        int count = optionButtons.Count;

        if (count == 0)
            return;

        for (int i = 0; i < count; i++)
        {
            Button button = optionButtons[i];

            if (button == null)
                continue;

            Navigation navigation = button.navigation;
            navigation.mode = count > 1 ? Navigation.Mode.Explicit : Navigation.Mode.None;

            if (count > 1)
            {
                navigation.selectOnLeft = optionButtons[(i + count - 1) % count];
                navigation.selectOnRight = optionButtons[(i + 1) % count];
                navigation.selectOnUp = optionButtons[(i + count - 1) % count];
                navigation.selectOnDown = optionButtons[(i + 1) % count];
            }

            button.navigation = navigation;
        }
    }
}
