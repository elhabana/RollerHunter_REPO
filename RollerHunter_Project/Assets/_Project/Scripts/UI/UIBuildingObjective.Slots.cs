using System.Collections.Generic;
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

        int slotCount = Mathf.Max(1, sliders.Length);
        healthSlots = new BuildingHealthSlot[slotCount];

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
                buildingNameText = FindSlotText(slotRoot, i)
            };
        }

        InitializeHealthSlots();
    }

    private TMP_Text FindSlotText(GameObject slotRoot, int slotIndex)
    {
        TMP_Text slotText = slotRoot != null ? slotRoot.GetComponentInChildren<TMP_Text>(true) : null;

        if (slotText != null)
            return slotText;

        if (slotIndex == 0)
            return buildingNameText;

        return null;
    }

    private void InitializeHealthSlots()
    {
        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot == null)
                continue;

            if (slot.root == null && slot.healthSlider != null)
            {
                slot.root = slot.healthSlider.transform.parent != null
                    ? slot.healthSlider.transform.parent.gameObject
                    : slot.healthSlider.gameObject;
            }

            if (slot.buildingNameText == null && slot.root != null)
            {
                slot.buildingNameText = slot.root.GetComponentInChildren<TMP_Text>(true);
            }

            if (slot.healthSlider == null && slot.root != null)
            {
                slot.healthSlider = slot.root.GetComponentInChildren<Slider>(true);
            }

            if (slot.root != null)
            {
                slot.canvasGroup = slot.root.GetComponent<CanvasGroup>();

                if (slot.canvasGroup == null)
                {
                    slot.canvasGroup = slot.root.AddComponent<CanvasGroup>();
                }
            }

            SetSlotVisible(slot, false);
        }
    }

    private void AssignBuildingsToSlots(IReadOnlyList<DefendableBuilding> buildings)
    {
        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot == null)
                continue;

            slot.building = buildings != null && i < buildings.Count ? buildings[i] : null;
            slot.hasBeenRevealed = slot.building != null;
            SetSlotVisible(slot, slot.hasBeenRevealed);
        }
    }

    private void RevealAssignedSlots()
    {
        bool hasVisibleSlot = false;

        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot == null)
                continue;

            bool visible = slot.building != null;
            slot.hasBeenRevealed = visible;
            SetSlotVisible(slot, visible);
            hasVisibleSlot |= visible;
        }

        SetVisible(hasVisibleSlot);
    }

    private BuildingHealthSlot GetSlotForBuilding(DefendableBuilding building)
    {
        if (building == null)
            return null;

        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot != null && slot.building == building)
            {
                return slot;
            }
        }

        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot != null && slot.building == null)
            {
                slot.building = building;
                return slot;
            }
        }

        return healthSlots.Length > 0 ? healthSlots[0] : null;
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
            slot.buildingNameText.text = slot.building != null ? slot.building.DisplayName : string.Empty;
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

        if (slot.canvasGroup != null)
        {
            slot.canvasGroup.alpha = visible ? 1f : 0f;
            slot.canvasGroup.interactable = visible;
            slot.canvasGroup.blocksRaycasts = visible;
            return;
        }

        if (slot.root != null)
        {
            slot.root.SetActive(visible);
        }
    }
}
