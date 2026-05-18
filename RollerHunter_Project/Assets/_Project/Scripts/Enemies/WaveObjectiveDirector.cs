using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class WaveObjectiveDirector
{
    private readonly DefendableBuilding[] defendableBuildings;
    private readonly UIBuildingObjective buildingObjectiveUI;
    private readonly List<DefendableBuilding> activeTargetBuildings = new List<DefendableBuilding>();
    private readonly List<DefendableBuilding> aliveBuildingsBuffer = new List<DefendableBuilding>(8);

    public WaveObjectiveDirector(DefendableBuilding[] defendableBuildings, UIBuildingObjective buildingObjectiveUI)
    {
        this.defendableBuildings = defendableBuildings;
        this.buildingObjectiveUI = buildingObjectiveUI;
    }

    public DefendableBuilding ActiveTargetBuilding => activeTargetBuildings.Count > 0 ? activeTargetBuildings[0] : null;
    public IReadOnlyList<DefendableBuilding> ActiveTargetBuildings => activeTargetBuildings;

    public event Action<DefendableBuilding> OnActiveTargetDestroyed;

    public bool HasAliveBuildings()
    {
        return GetRandomAliveBuilding() != null;
    }

    public IReadOnlyList<DefendableBuilding> SelectTargetsForNewWave(int targetCount)
    {
        ClearActiveTarget();

        int resolvedTargetCount = Mathf.Max(1, targetCount);
        List<DefendableBuilding> availableBuildings = GetAliveBuildings();

        if (availableBuildings.Count == 0)
        {
            return activeTargetBuildings;
        }

        while (activeTargetBuildings.Count < resolvedTargetCount && availableBuildings.Count > 0)
        {
            int selectedIndex = UnityEngine.Random.Range(0, availableBuildings.Count);
            DefendableBuilding selectedBuilding = availableBuildings[selectedIndex];
            availableBuildings.RemoveAt(selectedIndex);
            AddActiveTargetBuilding(selectedBuilding);
        }

        return activeTargetBuildings;
    }

    public DefendableBuilding SelectTargetForNewWave()
    {
        IReadOnlyList<DefendableBuilding> selectedTargets = SelectTargetsForNewWave(1);
        return selectedTargets.Count > 0 ? selectedTargets[0] : null;
    }

    public DefendableBuilding SelectNextAliveTarget()
    {
        return GetRandomAliveBuilding();
    }

    public bool HasActiveTarget(DefendableBuilding building)
    {
        return building != null && activeTargetBuildings.Contains(building);
    }

    public bool HasActiveTargets()
    {
        return activeTargetBuildings.Count > 0;
    }

    public DefendableBuilding GetTargetForSpawn(int spawnIndex)
    {
        if (activeTargetBuildings.Count == 0)
            return null;

        int targetIndex = Mathf.Abs(spawnIndex) % activeTargetBuildings.Count;
        return activeTargetBuildings[targetIndex];
    }

    public void SetActiveTargetBuilding(DefendableBuilding building)
    {
        ClearActiveTarget();

        if (building != null)
        {
            AddActiveTargetBuilding(building);
        }
    }

    public void ReassignAliveEnemiesAcrossActiveTargets(WaveEnemyRoster enemyRoster)
    {
        if (enemyRoster == null)
            return;

        enemyRoster.AssignTargetBuildingsToAliveEnemies(activeTargetBuildings);
    }

    private void AddActiveTargetBuilding(DefendableBuilding building)
    {
        if (building == null || building.IsDestroyed || activeTargetBuildings.Contains(building))
            return;

        activeTargetBuildings.Add(building);
        building.OnDestroyed -= HandleActiveTargetDestroyed;
        building.OnDestroyed += HandleActiveTargetDestroyed;
        building.PlayRoundMarkerVfx();
    }

    public void ShowActiveTarget()
    {
        ShowActiveTargets();
    }

    public void ShowActiveTargets()
    {
        if (buildingObjectiveUI == null || activeTargetBuildings.Count == 0)
            return;

        buildingObjectiveUI.ShowBuildings(activeTargetBuildings);
    }

    public void HideObjective()
    {
        buildingObjectiveUI?.Hide();
    }

    public void ClearActiveTarget()
    {
        for (int i = 0; i < activeTargetBuildings.Count; i++)
        {
            DefendableBuilding building = activeTargetBuildings[i];

            if (building == null)
                continue;

            building.OnDestroyed -= HandleActiveTargetDestroyed;
            building.StopRoundMarkerVfx();
        }

        activeTargetBuildings.Clear();
    }

    private void HandleActiveTargetDestroyed(DefendableBuilding destroyedBuilding)
    {
        RemoveActiveTargetBuilding(destroyedBuilding);
        OnActiveTargetDestroyed?.Invoke(destroyedBuilding);
    }

    private void RemoveActiveTargetBuilding(DefendableBuilding building)
    {
        if (building == null)
            return;

        building.OnDestroyed -= HandleActiveTargetDestroyed;
        building.StopRoundMarkerVfx();
        activeTargetBuildings.Remove(building);
    }

    private DefendableBuilding GetRandomAliveBuilding()
    {
        List<DefendableBuilding> aliveBuildings = GetAliveBuildings();

        if (aliveBuildings.Count == 0)
            return null;

        int selectedIndex = UnityEngine.Random.Range(0, aliveBuildings.Count);
        return aliveBuildings[selectedIndex];
    }

    private List<DefendableBuilding> GetAliveBuildings()
    {
        aliveBuildingsBuffer.Clear();

        if (defendableBuildings == null || defendableBuildings.Length == 0)
            return aliveBuildingsBuffer;

        for (int i = 0; i < defendableBuildings.Length; i++)
        {
            DefendableBuilding building = defendableBuildings[i];

            if (building == null || building.IsDestroyed)
                continue;

            aliveBuildingsBuffer.Add(building);
        }

        return aliveBuildingsBuffer;
    }
}
