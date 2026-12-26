using System.Collections.Generic;
using UnityEngine;

public partial class UIBuildingObjective
{
    private void AssignBuildingsToSlots(IReadOnlyList<DefendableBuilding> buildings)
    {
        List<DefendableBuilding> assignedBuildings = new List<DefendableBuilding>(healthSlots.Length);

        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot == null)
                continue;

            DefendableBuilding matchedBuilding = FindBuildingForSlot(slot, buildings, assignedBuildings);

            if (matchedBuilding == null && buildings != null && i < buildings.Count && !assignedBuildings.Contains(buildings[i]))
            {
                matchedBuilding = buildings[i];
            }

            slot.building = matchedBuilding;

            if (slot.building != null && !assignedBuildings.Contains(slot.building))
            {
                assignedBuildings.Add(slot.building);
            }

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

        BuildingHealthSlot assignedSlot = FindAssignedSlotForBuilding(building);

        if (assignedSlot != null)
            return assignedSlot;

        string buildingKey = GetBuildingNameKey(building);
        BuildingHealthSlot namedSlot = FindSlotByBuildingKey(buildingKey);

        if (namedSlot != null)
        {
            namedSlot.building = building;
            return namedSlot;
        }

        BuildingHealthSlot emptySlot = FindEmptySlot();

        if (emptySlot != null)
        {
            emptySlot.building = building;
            return emptySlot;
        }

        return healthSlots.Length > 0 ? healthSlots[0] : null;
    }

    private BuildingHealthSlot FindAssignedSlotForBuilding(DefendableBuilding building)
    {
        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot != null && slot.building == building)
            {
                return slot;
            }
        }

        return null;
    }

    private BuildingHealthSlot FindSlotByBuildingKey(string buildingKey)
    {
        if (string.IsNullOrEmpty(buildingKey))
            return null;

        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot != null && slot.buildingNameKey == buildingKey)
            {
                return slot;
            }
        }

        return null;
    }

    private BuildingHealthSlot FindEmptySlot()
    {
        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot != null && slot.building == null)
            {
                return slot;
            }
        }

        return null;
    }

    private DefendableBuilding FindBuildingForSlot(
        BuildingHealthSlot slot,
        IReadOnlyList<DefendableBuilding> preferredBuildings,
        List<DefendableBuilding> assignedBuildings)
    {
        if (slot == null || string.IsNullOrEmpty(slot.buildingNameKey))
            return null;

        DefendableBuilding building = FindBuildingByKey(slot.buildingNameKey, preferredBuildings, assignedBuildings);

        if (building != null)
            return building;

        DefendableBuilding[] sceneBuildings = Object.FindObjectsByType<DefendableBuilding>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        return FindBuildingByKey(slot.buildingNameKey, sceneBuildings, assignedBuildings);
    }

    private DefendableBuilding FindBuildingByKey(
        string buildingKey,
        IReadOnlyList<DefendableBuilding> buildings,
        List<DefendableBuilding> assignedBuildings)
    {
        if (string.IsNullOrEmpty(buildingKey) || buildings == null)
            return null;

        for (int i = 0; i < buildings.Count; i++)
        {
            DefendableBuilding building = buildings[i];

            if (building == null || assignedBuildings.Contains(building))
                continue;

            if (GetBuildingNameKey(building) == buildingKey)
            {
                return building;
            }
        }

        return null;
    }
}
