using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class WaveObjectiveDirector
{
    private readonly DefendableBuilding[] defendableBuildings;
    private readonly UIBuildingObjective buildingObjectiveUI;

    public WaveObjectiveDirector(DefendableBuilding[] defendableBuildings, UIBuildingObjective buildingObjectiveUI)
    {
        this.defendableBuildings = defendableBuildings;
        this.buildingObjectiveUI = buildingObjectiveUI;
    }

    public DefendableBuilding ActiveTargetBuilding { get; private set; }

    public event Action<DefendableBuilding> OnActiveTargetDestroyed;

    public bool HasAliveBuildings()
    {
        return GetRandomAliveBuilding() != null;
    }

    public DefendableBuilding SelectTargetForNewWave(WaveSpawner.Wave wave)
    {
        DefendableBuilding randomAliveBuilding = GetRandomAliveBuilding();

        if (randomAliveBuilding != null)
        {
            SetActiveTargetBuilding(randomAliveBuilding);
            return randomAliveBuilding;
        }

        DefendableBuilding configuredBuilding = wave != null ? wave.targetBuilding : null;

        if (configuredBuilding != null && !configuredBuilding.IsDestroyed)
        {
            SetActiveTargetBuilding(configuredBuilding);
            return configuredBuilding;
        }

        SetActiveTargetBuilding(null);
        return null;
    }

    public DefendableBuilding SelectNextAliveTarget()
    {
        return GetRandomAliveBuilding();
    }

    public void SetActiveTargetBuilding(DefendableBuilding building)
    {
        if (ActiveTargetBuilding == building)
            return;

        if (ActiveTargetBuilding != null)
        {
            ActiveTargetBuilding.OnDestroyed -= HandleActiveTargetDestroyed;
            ActiveTargetBuilding.StopRoundMarkerVfx();
        }

        ActiveTargetBuilding = building;

        if (ActiveTargetBuilding == null)
            return;

        ActiveTargetBuilding.OnDestroyed -= HandleActiveTargetDestroyed;
        ActiveTargetBuilding.OnDestroyed += HandleActiveTargetDestroyed;
        ActiveTargetBuilding.PlayRoundMarkerVfx();
    }

    public void ShowActiveTarget()
    {
        if (buildingObjectiveUI == null || ActiveTargetBuilding == null)
            return;

        buildingObjectiveUI.ShowBuilding(ActiveTargetBuilding);
    }

    public void HideObjective()
    {
        buildingObjectiveUI?.Hide();
    }

    public void ClearActiveTarget()
    {
        if (ActiveTargetBuilding == null)
            return;

        ActiveTargetBuilding.OnDestroyed -= HandleActiveTargetDestroyed;
        ActiveTargetBuilding.StopRoundMarkerVfx();
        ActiveTargetBuilding = null;
    }

    private void HandleActiveTargetDestroyed(DefendableBuilding destroyedBuilding)
    {
        OnActiveTargetDestroyed?.Invoke(destroyedBuilding);
    }

    private DefendableBuilding GetRandomAliveBuilding()
    {
        if (defendableBuildings == null || defendableBuildings.Length == 0)
            return null;

        List<DefendableBuilding> aliveBuildings = new List<DefendableBuilding>();

        for (int i = 0; i < defendableBuildings.Length; i++)
        {
            DefendableBuilding building = defendableBuildings[i];

            if (building == null || building.IsDestroyed)
                continue;

            aliveBuildings.Add(building);
        }

        if (aliveBuildings.Count == 0)
            return null;

        int selectedIndex = UnityEngine.Random.Range(0, aliveBuildings.Count);
        return aliveBuildings[selectedIndex];
    }
}
