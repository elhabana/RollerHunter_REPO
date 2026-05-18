using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class WaveFormationPlanner
{
    private readonly DefendableBuilding[] defendableBuildings;
    private readonly Vector2Int assaultGroupSizeRange;
    private readonly float supportPointDistanceFromTarget;
    private readonly float supportPointRandomOffset;
    private readonly float destroyedBuildingAvoidanceRadius;
    private readonly float assaultSurroundRadius;
    private readonly float assaultPointRandomOffset;
    private readonly List<EnemyChase> targetGroup = new List<EnemyChase>(32);
    private readonly List<DefendableBuilding> aliveBuildingsBuffer = new List<DefendableBuilding>(8);

    public WaveFormationPlanner(
        DefendableBuilding[] defendableBuildings,
        Vector2Int assaultGroupSizeRange,
        float supportPointDistanceFromTarget,
        float supportPointRandomOffset,
        float destroyedBuildingAvoidanceRadius,
        float assaultSurroundRadius,
        float assaultPointRandomOffset)
    {
        this.defendableBuildings = defendableBuildings;
        this.assaultGroupSizeRange = assaultGroupSizeRange;
        this.supportPointDistanceFromTarget = supportPointDistanceFromTarget;
        this.supportPointRandomOffset = supportPointRandomOffset;
        this.destroyedBuildingAvoidanceRadius = destroyedBuildingAvoidanceRadius;
        this.assaultSurroundRadius = assaultSurroundRadius;
        this.assaultPointRandomOffset = assaultPointRandomOffset;
    }

    public void AssignFormation(List<EnemyChase> aliveEnemyChases, DefendableBuilding activeWaveTargetBuilding)
    {
        if (aliveEnemyChases == null || activeWaveTargetBuilding == null)
            return;

        aliveEnemyChases.RemoveAll(chase => chase == null);

        if (aliveEnemyChases.Count == 0)
            return;

        float assaultAngleOffset = UnityEngine.Random.Range(0f, 360f);

        for (int i = 0; i < aliveEnemyChases.Count; i++)
        {
            EnemyChase chase = aliveEnemyChases[i];

            if (chase == null)
                continue;

            Vector3 assaultPoint = BuildAssaultPointForEnemy(activeWaveTargetBuilding, i, aliveEnemyChases.Count, assaultAngleOffset);
            chase.SetTacticalRole(EnemyChase.TacticalRole.Assault, assaultPoint, true);
        }
    }

    public void AssignFormation(List<EnemyChase> aliveEnemyChases, IReadOnlyList<DefendableBuilding> activeWaveTargetBuildings)
    {
        if (aliveEnemyChases == null || activeWaveTargetBuildings == null || activeWaveTargetBuildings.Count == 0)
            return;

        aliveEnemyChases.RemoveAll(chase => chase == null);

        if (aliveEnemyChases.Count == 0)
            return;

        for (int targetIndex = 0; targetIndex < activeWaveTargetBuildings.Count; targetIndex++)
        {
            DefendableBuilding targetBuilding = activeWaveTargetBuildings[targetIndex];

            if (targetBuilding == null || targetBuilding.IsDestroyed)
                continue;

            targetGroup.Clear();

            for (int chaseIndex = 0; chaseIndex < aliveEnemyChases.Count; chaseIndex++)
            {
                EnemyChase chase = aliveEnemyChases[chaseIndex];

                if (chase == null)
                    continue;

                if (chase.GetTargetBuilding() == targetBuilding)
                {
                    targetGroup.Add(chase);
                }
            }

            if (targetGroup.Count == 0)
                continue;

            float assaultAngleOffset = UnityEngine.Random.Range(0f, 360f);

            for (int i = 0; i < targetGroup.Count; i++)
            {
                EnemyChase chase = targetGroup[i];
                Vector3 assaultPoint = BuildAssaultPointForEnemy(targetBuilding, i, targetGroup.Count, assaultAngleOffset);
                chase.SetTacticalRole(EnemyChase.TacticalRole.Assault, assaultPoint, true);
            }
        }
    }

    private Vector3 BuildAssaultPointForEnemy(DefendableBuilding activeWaveTargetBuilding, int assaultIndex, int assaultCount, float angleOffset)
    {
        Vector3 targetPosition = activeWaveTargetBuilding.transform.position;
        float angleStep = assaultCount > 0 ? 360f / assaultCount : 360f;
        float angleDegrees = angleOffset + (angleStep * assaultIndex) + UnityEngine.Random.Range(-assaultPointRandomOffset, assaultPointRandomOffset);
        float angleRadians = angleDegrees * Mathf.Deg2Rad;
        Vector3 radialDirection = new Vector3(Mathf.Cos(angleRadians), 0f, Mathf.Sin(angleRadians));
        Vector3 candidate = targetPosition + radialDirection * assaultSurroundRadius;

        if (TryFindValidSupportPoint(candidate, out Vector3 sampledPoint))
        {
            return sampledPoint;
        }

        return targetPosition;
    }

    public void SendToControlledIdle(List<EnemyChase> aliveEnemyChases, Vector3 regroupCenter)
    {
        if (aliveEnemyChases == null)
            return;

        aliveEnemyChases.RemoveAll(chase => chase == null);

        for (int i = 0; i < aliveEnemyChases.Count; i++)
        {
            aliveEnemyChases[i].EnterControlledIdle(regroupCenter);
        }
    }

    private Vector3 BuildSupportPointForEnemy(DefendableBuilding activeWaveTargetBuilding, int supportIndex)
    {
        Vector3 targetPosition = activeWaveTargetBuilding.transform.position;
        List<DefendableBuilding> otherAliveBuildings = GetAliveBuildingsExcluding(activeWaveTargetBuilding);

        if (otherAliveBuildings.Count > 0)
        {
            DefendableBuilding anchorBuilding = otherAliveBuildings[supportIndex % otherAliveBuildings.Count];
            Vector3 anchorPosition = anchorBuilding.transform.position;
            Vector3 midpoint = Vector3.Lerp(targetPosition, anchorPosition, 0.5f);
            Vector3 direction = (anchorPosition - targetPosition).normalized;
            Vector3 perpendicular = Vector3.Cross(Vector3.up, direction).normalized;
            float sideOffset = ((supportIndex % 2 == 0) ? -1f : 1f) * UnityEngine.Random.Range(1f, supportPointRandomOffset);
            Vector3 candidate = midpoint + perpendicular * sideOffset;

            if (TryFindValidSupportPoint(candidate, out Vector3 sampledPoint))
            {
                return sampledPoint;
            }
        }

        Vector2 randomCircle = UnityEngine.Random.insideUnitCircle;

        if (randomCircle.sqrMagnitude < 0.001f)
        {
            randomCircle = Vector2.right;
        }
        else
        {
            randomCircle.Normalize();
        }

        randomCircle *= supportPointDistanceFromTarget;
        Vector3 fallback = targetPosition + new Vector3(randomCircle.x, 0f, randomCircle.y);

        if (TryFindValidSupportPoint(fallback, out Vector3 fallbackPoint))
        {
            return fallbackPoint;
        }

        return targetPosition;
    }

    private bool TryFindValidSupportPoint(Vector3 candidate, out Vector3 sampledPoint)
    {
        for (int attempt = 0; attempt < 6; attempt++)
        {
            Vector3 attemptPoint = candidate;
            attemptPoint += new Vector3(
                UnityEngine.Random.Range(-supportPointRandomOffset, supportPointRandomOffset),
                0f,
                UnityEngine.Random.Range(-supportPointRandomOffset, supportPointRandomOffset)
            );

            if (!NavMesh.SamplePosition(attemptPoint, out NavMeshHit hit, supportPointDistanceFromTarget, NavMesh.AllAreas))
                continue;

            if (IsNearDestroyedBuilding(hit.position))
                continue;

            sampledPoint = hit.position;
            return true;
        }

        sampledPoint = Vector3.zero;
        return false;
    }

    private bool IsNearDestroyedBuilding(Vector3 position)
    {
        if (defendableBuildings == null)
            return false;

        float sqrAvoidanceRadius = destroyedBuildingAvoidanceRadius * destroyedBuildingAvoidanceRadius;

        for (int i = 0; i < defendableBuildings.Length; i++)
        {
            DefendableBuilding building = defendableBuildings[i];

            if (building == null || !building.IsDestroyed)
                continue;

            Vector3 planarOffset = building.transform.position - position;
            planarOffset.y = 0f;

            if (planarOffset.sqrMagnitude <= sqrAvoidanceRadius)
                return true;
        }

        return false;
    }

    private List<DefendableBuilding> GetAliveBuildingsExcluding(DefendableBuilding excludedBuilding)
    {
        aliveBuildingsBuffer.Clear();

        if (defendableBuildings == null)
            return aliveBuildingsBuffer;

        for (int i = 0; i < defendableBuildings.Length; i++)
        {
            DefendableBuilding building = defendableBuildings[i];

            if (building == null || building == excludedBuilding || building.IsDestroyed)
                continue;

            aliveBuildingsBuffer.Add(building);
        }

        return aliveBuildingsBuffer;
    }
}
