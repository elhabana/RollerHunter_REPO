using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public partial class EnemyChase
{
    public void SetTargetBuilding(DefendableBuilding building)
    {
        targetBuilding = building != null && !building.IsDestroyed ? building : null;
        isReturningToSpawn = false;
        nextUpdateTime = 0f;
        ResetDestinationState();
    }

    public void ForceAggroOnPlayer(PlayerHealth playerTarget, float duration)
    {
        if (playerTarget == null || playerTarget.IsDead)
            return;

        isReturningToSpawn = false;
        forcedPlayerTarget = playerTarget;
        alertUntilTime = Mathf.Max(alertUntilTime, Time.time + Mathf.Max(0f, duration));
        nextUpdateTime = 0f;
        ResetDestinationState();
    }

    public DefendableBuilding GetTargetBuilding()
    {
        return targetBuilding != null && !targetBuilding.IsDestroyed ? targetBuilding : null;
    }

    private DefendableBuilding ResolveTargetBuildingFromTransform(Transform target)
    {
        if (targetBuilding != null && !targetBuilding.IsDestroyed && targetBuilding.transform == target)
            return targetBuilding;

        DefendableBuilding building = target.GetComponent<DefendableBuilding>();

        if (building != null && !building.IsDestroyed)
            return building;

        building = target.GetComponentInParent<DefendableBuilding>();

        if (building != null && !building.IsDestroyed)
            return building;

        building = target.GetComponentInChildren<DefendableBuilding>();

        return building != null && !building.IsDestroyed ? building : null;
    }

    private float ResolveBuildingApproachDistance()
    {
        float agentRadius = agent != null ? agent.radius : 0.5f;
        return Mathf.Max(agentRadius + 0.25f, stopDistance * 0.5f);
    }

    private float ResolveStoppingDistance(ChaseTargetKind targetKind)
    {
        if (targetKind == ChaseTargetKind.Building)
            return Mathf.Min(stopDistance, 0.35f);

        return stopDistance;
    }

    private PlayerHealth ResolvePlayerTarget()
    {
        if (forcedPlayerTarget != null)
        {
            if (forcedPlayerTarget.IsDead || Time.time > alertUntilTime)
            {
                forcedPlayerTarget = null;
            }
            else
            {
                return forcedPlayerTarget;
            }
        }

        PlayerHealth detectedTarget = detectionRange != null ? detectionRange.CurrentTarget : null;
        if (detectedTarget != null && !detectedTarget.IsDead)
            return detectedTarget;

        detectionRange?.ClearCurrentTarget();
        return null;
    }

    private DefendableBuilding ResolveBuildingTarget()
    {
        if (targetBuilding == null)
            return ResolveFallbackBuildingTarget();

        if (!targetBuilding.IsDestroyed)
            return targetBuilding;

        targetBuilding = null;
        return ResolveFallbackBuildingTarget();
    }

    private DefendableBuilding ResolveFallbackBuildingTarget()
    {
        if (targetBuilding != null && !targetBuilding.IsDestroyed)
            return targetBuilding;

        if (Time.time < nextFallbackTargetResolveTime && activeTargetKind != ChaseTargetKind.Player)
            return null;

        nextFallbackTargetResolveTime = Time.time + fallbackTargetRefreshInterval;
        DefendableBuilding[] buildings = FindObjectsByType<DefendableBuilding>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        DefendableBuilding nearestBuilding = null;
        float nearestSqrDistance = float.MaxValue;

        for (int i = 0; i < buildings.Length; i++)
        {
            DefendableBuilding building = buildings[i];

            if (building == null || building.IsDestroyed)
                continue;

            float sqrDistance = (building.transform.position - transform.position).sqrMagnitude;
            if (sqrDistance >= nearestSqrDistance)
                continue;

            nearestBuilding = building;
            nearestSqrDistance = sqrDistance;
        }

        targetBuilding = nearestBuilding;
        return targetBuilding;
    }

    private bool SetActiveTarget(ChaseTargetKind targetKind, Transform target)
    {
        if (activeTargetKind == targetKind && activeTargetTransform == target)
            return false;

        activeTargetKind = targetKind;
        activeTargetTransform = target;
        nextUpdateTime = 0f;
        ResetDestinationState();
        return targetKind != ChaseTargetKind.None && target != null;
    }
}
