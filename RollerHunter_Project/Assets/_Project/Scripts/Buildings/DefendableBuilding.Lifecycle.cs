using System.Collections.Generic;
using UnityEngine;

public partial class DefendableBuilding
{
    public static void GetAliveBuildings(List<DefendableBuilding> results)
    {
        if (results == null)
            return;

        results.Clear();

        for (int i = ActiveBuildings.Count - 1; i >= 0; i--)
        {
            DefendableBuilding building = ActiveBuildings[i];

            if (building == null)
            {
                ActiveBuildings.RemoveAt(i);
                continue;
            }

            if (building.isActiveAndEnabled && !building.IsDestroyed)
            {
                results.Add(building);
            }
        }
    }

    private void Awake()
    {
        RegisterActiveBuilding();
        CurrentHealth = maxHealth;
        SetDestroyedStateVfxActive(false);
    }

    private void OnEnable()
    {
        RegisterActiveBuilding();
    }

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        markerPulseSpeed = Mathf.Max(0.01f, markerPulseSpeed);
        destroySoundVolume = Mathf.Clamp01(destroySoundVolume);

        if (!Application.isPlaying)
        {
            CurrentHealth = maxHealth;
            IsDestroyed = false;
        }
    }

    private void OnDisable()
    {
        UnregisterActiveBuilding();
        StopRoundMarkerVfx();
        SetDestroyedStateVfxActive(false);
    }

    private void OnDestroy()
    {
        UnregisterActiveBuilding();
        StopRoundMarkerVfx();
        SetDestroyedStateVfxActive(false);
    }

    private void RegisterActiveBuilding()
    {
        if (!ActiveBuildings.Contains(this))
        {
            ActiveBuildings.Add(this);
        }
    }

    private void UnregisterActiveBuilding()
    {
        ActiveBuildings.Remove(this);
    }
}
