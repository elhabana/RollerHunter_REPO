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
        SubscribeToAssignedSlotBuildings();

        if (currentBuilding != null)
        {
            SubscribeToBuilding(currentBuilding);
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
        SubscribeToAssignedSlotBuildings();

        if (buildings == null)
            return;

        for (int i = 0; i < buildings.Count; i++)
        {
            DefendableBuilding building = buildings[i];

            if (building == null)
                continue;

            SubscribeToBuilding(building);
        }
    }

    public void Hide()
    {
        RefreshAllSlots();
        RevealAssignedSlots();
    }

    public void SetDefendIconActive(DefendableBuilding building, bool active)
    {
        BuildingHealthSlot slot = GetSlotForBuilding(building);

        if (slot == null)
            return;

        SetSlotDefendIconActive(slot, active);
    }

    public void ClearDefendIcons()
    {
        if (healthSlots == null)
            return;

        for (int i = 0; i < healthSlots.Length; i++)
        {
            SetSlotDefendIconActive(healthSlots[i], false);
        }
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

    private void SubscribeToAssignedSlotBuildings()
    {
        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot == null || slot.building == null)
                continue;

            SubscribeToBuilding(slot.building);
        }
    }

    private void SubscribeToBuilding(DefendableBuilding building)
    {
        if (building == null)
            return;

        building.OnHealthChanged -= HandleBuildingHealthChanged;
        building.OnHealthChanged += HandleBuildingHealthChanged;
        building.OnDestroyed -= HandleBuildingHealthChanged;
        building.OnDestroyed += HandleBuildingHealthChanged;

        if (!subscribedBuildings.Contains(building))
        {
            subscribedBuildings.Add(building);
        }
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
