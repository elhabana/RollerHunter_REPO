using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class UIBuildingObjective
{
    private void ResolveHealthSlots()
    {
        if (healthSlots != null && healthSlots.Length > 0)
        {
            InitializeHealthSlots();
            return;
        }

        Transform searchRoot = root != null ? root.transform : transform;
        Slider[] sliders = searchRoot.GetComponentsInChildren<Slider>(true);

        if (sliders.Length == 0 && healthSlider != null)
        {
            sliders = new[] { healthSlider };
        }

        healthSlots = new BuildingHealthSlot[Mathf.Max(1, sliders.Length)];

        for (int i = 0; i < healthSlots.Length; i++)
        {
            Slider slider = i < sliders.Length ? sliders[i] : healthSlider;
            GameObject slotRoot = slider != null && slider.transform.parent != null
                ? slider.transform.parent.gameObject
                : gameObject;

            healthSlots[i] = new BuildingHealthSlot
            {
                root = slotRoot,
                healthSlider = slider,
                buildingNameText = FindSlotText(slotRoot, i),
                buildingNameKey = ResolveSlotBuildingNameKey(slotRoot)
            };
        }

        InitializeHealthSlots();
    }

    private TMP_Text FindSlotText(GameObject slotRoot, int slotIndex)
    {
        TMP_Text slotText = slotRoot != null ? slotRoot.GetComponentInChildren<TMP_Text>(true) : null;

        if (slotText != null)
            return slotText;

        return slotIndex == 0 ? buildingNameText : null;
    }

    private void InitializeHealthSlots()
    {
        for (int i = 0; i < healthSlots.Length; i++)
        {
            InitializeHealthSlot(healthSlots[i]);
        }
    }

    private void InitializeHealthSlot(BuildingHealthSlot slot)
    {
        if (slot == null)
            return;

        ResolveSlotRoot(slot);
        ResolveSlotComponents(slot);
        ResolveSlotKey(slot);
        ResolveSlotDefendIcon(slot);
        ResolveSlotCanvasGroup(slot);
        SetSlotDefendIconActive(slot, false);
        SetSlotVisible(slot, slot.building != null);
    }

    private void ResolveSlotRoot(BuildingHealthSlot slot)
    {
        if (slot.root != null || slot.healthSlider == null)
            return;

        slot.root = slot.healthSlider.transform.parent != null
            ? slot.healthSlider.transform.parent.gameObject
            : slot.healthSlider.gameObject;
    }

    private void ResolveSlotComponents(BuildingHealthSlot slot)
    {
        if (slot.buildingNameText == null && slot.root != null)
        {
            slot.buildingNameText = slot.root.GetComponentInChildren<TMP_Text>(true);
        }

        if (slot.healthSlider == null && slot.root != null)
        {
            slot.healthSlider = slot.root.GetComponentInChildren<Slider>(true);
        }
    }

    private void ResolveSlotDefendIcon(BuildingHealthSlot slot)
    {
        if (slot.defendIcon != null || slot.root == null)
            return;

        Transform defendIconTransform = FindChildRecursive(slot.root.transform, "DefendIcon");
        slot.defendIcon = defendIconTransform != null ? defendIconTransform.gameObject : null;
    }

    private void ResolveSlotKey(BuildingHealthSlot slot)
    {
        if (string.IsNullOrEmpty(slot.buildingNameKey))
        {
            slot.buildingNameKey = ResolveSlotBuildingNameKey(slot.root);
        }
    }

    private void ResolveSlotCanvasGroup(BuildingHealthSlot slot)
    {
        if (slot.root == null)
            return;

        slot.canvasGroup = slot.root.GetComponent<CanvasGroup>();

        if (slot.canvasGroup == null)
        {
            slot.canvasGroup = slot.root.AddComponent<CanvasGroup>();
        }
    }

    private void RefreshAllSlots()
    {
        for (int i = 0; i < healthSlots.Length; i++)
        {
            RefreshSlot(healthSlots[i]);
        }
    }

    private void RefreshSlot(BuildingHealthSlot slot)
    {
        if (slot == null)
            return;

        if (slot.buildingNameText != null)
        {
            slot.buildingNameText.text = slot.building != null ? ResolveDisplayBuildingName(slot.building) : string.Empty;
        }

        if (slot.healthSlider == null)
            return;

        slot.healthSlider.minValue = 0f;
        slot.healthSlider.maxValue = slot.building != null ? slot.building.MaxHealth : 1f;
        slot.healthSlider.value = slot.building != null ? slot.building.CurrentHealth : 0f;
    }

    private void SetSlotVisible(BuildingHealthSlot slot, bool visible)
    {
        if (slot == null)
            return;

        if (slot.root != null && !slot.root.activeSelf)
        {
            slot.root.SetActive(true);
        }

        bool shouldShow = visible || slot.building != null || slot.hasBeenRevealed;

        if (slot.canvasGroup != null)
        {
            slot.canvasGroup.alpha = shouldShow ? 1f : 0f;
            slot.canvasGroup.interactable = shouldShow;
            slot.canvasGroup.blocksRaycasts = shouldShow;
            return;
        }

        if (slot.root != null)
        {
            slot.root.SetActive(shouldShow);
        }
    }

    private void SetSlotDefendIconActive(BuildingHealthSlot slot, bool active)
    {
        if (slot == null)
            return;

        ResolveSlotDefendIcon(slot);

        if (slot.defendIcon != null && slot.defendIcon.activeSelf != active)
        {
            slot.defendIcon.SetActive(active);
        }
    }

    private Transform FindChildRecursive(Transform parent, string childName)
    {
        if (parent == null || string.IsNullOrEmpty(childName))
            return null;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);

            if (child.name == childName)
            {
                return child;
            }

            Transform nestedChild = FindChildRecursive(child, childName);

            if (nestedChild != null)
            {
                return nestedChild;
            }
        }

        return null;
    }
}
