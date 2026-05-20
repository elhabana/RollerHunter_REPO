using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class UIBuildingObjective
{
    private void Awake()
    {
        if (root == null)
        {
            root = gameObject;
        }

        if (buildingNameText == null)
        {
            buildingNameText = GetComponentInChildren<TMP_Text>(true);
        }

        if (healthSlider == null)
        {
            healthSlider = GetComponentInChildren<Slider>(true);
        }

        ResolveHealthSlots();
        EnsureCanvasSetup();
        SetVisible(false);
    }

    public void ShowBuilding(DefendableBuilding building)
    {
        UnsubscribeFromCurrentBuilding();
        displayedBuildings.Clear();

        currentBuilding = building;
        if (building != null)
        {
            displayedBuildings.Add(building);
        }

        AssignBuildingsToSlots(displayedBuildings);
        RefreshAllSlots();
        RevealAssignedSlots();

        if (currentBuilding != null)
        {
            currentBuilding.OnHealthChanged += HandleBuildingHealthChanged;
            currentBuilding.OnDestroyed += HandleBuildingHealthChanged;
            subscribedBuildings.Add(currentBuilding);
        }
    }

    public void ShowBuildings(IReadOnlyList<DefendableBuilding> buildings)
    {
        UnsubscribeFromCurrentBuilding();
        displayedBuildings.Clear();

        currentBuilding = buildings != null && buildings.Count > 0 ? buildings[0] : null;
        if (buildings != null)
        {
            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i] != null)
                {
                    displayedBuildings.Add(buildings[i]);
                }
            }
        }

        AssignBuildingsToSlots(displayedBuildings);
        RefreshAllSlots();
        RevealAssignedSlots();

        if (buildings == null)
            return;

        for (int i = 0; i < buildings.Count; i++)
        {
            DefendableBuilding building = buildings[i];

            if (building == null)
                continue;

            building.OnHealthChanged -= HandleBuildingHealthChanged;
            building.OnHealthChanged += HandleBuildingHealthChanged;
            building.OnDestroyed -= HandleBuildingHealthChanged;
            building.OnDestroyed += HandleBuildingHealthChanged;
            subscribedBuildings.Add(building);
        }
    }

    public void Hide()
    {
        UnsubscribeFromCurrentBuilding();
        displayedBuildings.Clear();
        currentBuilding = null;
        AssignBuildingsToSlots(displayedBuildings);
        RefreshAllSlots();
        SetVisible(false);
    }

    private void HandleBuildingHealthChanged(DefendableBuilding building)
    {
        currentBuilding = building;
        BuildingHealthSlot slot = GetSlotForBuilding(building);

        if (slot == null)
            return;

        RefreshSlot(slot);
        slot.hasBeenRevealed = true;
        SetSlotVisible(slot, true);
        SetVisible(true);
    }

    private void SetVisible(bool visible)
    {
        if (root == null)
            return;

        if (!root.activeSelf)
        {
            root.SetActive(true);
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
            return;
        }

        root.SetActive(visible);
    }

    private void UnsubscribeFromCurrentBuilding()
    {
        for (int i = 0; i < subscribedBuildings.Count; i++)
        {
            if (subscribedBuildings[i] == null)
                continue;

            subscribedBuildings[i].OnHealthChanged -= HandleBuildingHealthChanged;
            subscribedBuildings[i].OnDestroyed -= HandleBuildingHealthChanged;
        }

        subscribedBuildings.Clear();
    }

    private void OnDestroy()
    {
        UnsubscribeFromCurrentBuilding();
    }
}
