using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class WaveEnemyRoster
{
    private readonly List<EnemyHealth> aliveEnemies = new List<EnemyHealth>();
    private readonly List<EnemyChase> aliveEnemyChases = new List<EnemyChase>();

    public event Action RosterChanged;

    public IReadOnlyList<EnemyChase> AliveEnemyChases => aliveEnemyChases;

    public void RegisterSpawnedEnemyChase(EnemyChase enemyChase)
    {
        if (enemyChase == null)
            return;

        if (!aliveEnemyChases.Contains(enemyChase))
        {
            aliveEnemyChases.Add(enemyChase);
        }

        RosterChanged?.Invoke();
    }

    public void RegisterSpawnedEnemyHealth(EnemyHealth enemyHealth)
    {
        if (enemyHealth == null)
            return;

        if (!aliveEnemies.Contains(enemyHealth))
        {
            aliveEnemies.Add(enemyHealth);
        }

        enemyHealth.OnEnemyDied -= HandleEnemyDied;
        enemyHealth.OnEnemyDied += HandleEnemyDied;
    }

    public int PruneDeadEnemyReferencesAndGetAliveCount()
    {
        aliveEnemies.RemoveAll(enemy => enemy == null || enemy.IsDead || !enemy.gameObject.activeInHierarchy);
        aliveEnemyChases.RemoveAll(chase => chase == null || !chase.isActiveAndEnabled);
        return aliveEnemies.Count;
    }

    public void CopyAliveEnemyChasesTo(List<EnemyChase> results)
    {
        if (results == null)
            return;

        results.Clear();
        aliveEnemyChases.RemoveAll(chase => chase == null || !chase.isActiveAndEnabled);

        for (int i = 0; i < aliveEnemyChases.Count; i++)
        {
            results.Add(aliveEnemyChases[i]);
        }
    }

    public void AssignTargetBuildingToAliveEnemies(DefendableBuilding building)
    {
        aliveEnemyChases.RemoveAll(chase => chase == null || !chase.isActiveAndEnabled);

        for (int i = 0; i < aliveEnemyChases.Count; i++)
        {
            aliveEnemyChases[i].SetTargetBuilding(building);
        }

        RosterChanged?.Invoke();
    }

    public void AssignTargetBuildingsToAliveEnemies(IReadOnlyList<DefendableBuilding> buildings)
    {
        aliveEnemyChases.RemoveAll(chase => chase == null || !chase.isActiveAndEnabled);

        if (buildings == null || buildings.Count == 0)
        {
            AssignTargetBuildingToAliveEnemies(null);
            return;
        }

        int assignedTargetIndex = 0;

        for (int i = 0; i < aliveEnemyChases.Count; i++)
        {
            EnemyChase chase = aliveEnemyChases[i];

            if (chase == null)
                continue;

            DefendableBuilding building = buildings[assignedTargetIndex % buildings.Count];
            assignedTargetIndex++;
            chase.SetTargetBuilding(building);
        }

        RosterChanged?.Invoke();
    }

    public void SendAliveEnemiesToControlledIdle(WaveFormationPlanner formationPlanner, DefendableBuilding destroyedBuilding)
    {
        if (formationPlanner == null || destroyedBuilding == null)
            return;

        aliveEnemyChases.RemoveAll(chase => chase == null || !chase.isActiveAndEnabled);
        formationPlanner.SendToControlledIdle(aliveEnemyChases, destroyedBuilding.transform.position);
    }

    public void PlayVictoryFlexForAliveEnemies()
    {
        aliveEnemyChases.RemoveAll(chase => chase == null || !chase.isActiveAndEnabled);

        for (int i = 0; i < aliveEnemyChases.Count; i++)
        {
            EnemyAnimationController animationController = aliveEnemyChases[i].GetComponentInChildren<EnemyAnimationController>();

            if (animationController == null)
            {
                animationController = aliveEnemyChases[i].GetComponentInParent<EnemyAnimationController>();
            }

            animationController?.PlayFlex();
        }
    }

    public void SendAliveEnemiesToSpawnAndDespawn(SpawnPoint[] spawnPoints, EnemySpawnFeedback spawnFeedback)
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
            return;

        aliveEnemyChases.RemoveAll(chase => chase == null || !chase.isActiveAndEnabled);

        int assignedSpawnIndex = 0;

        for (int i = 0; i < aliveEnemyChases.Count; i++)
        {
            EnemyChase enemyChase = aliveEnemyChases[i];

            if (enemyChase == null)
                continue;

            SpawnPoint spawnPoint = spawnPoints[assignedSpawnIndex % spawnPoints.Length];
            assignedSpawnIndex++;

            if (spawnPoint == null)
                continue;

            Vector2 randomOffset = UnityEngine.Random.insideUnitCircle * 3f;
            Vector3 destination = spawnPoint.transform.position + new Vector3(randomOffset.x, 0f, randomOffset.y);
            enemyChase.BeginReturnToSpawnAndDespawn(destination, spawnPoint, spawnFeedback);
        }
    }

    public void Clear()
    {
        for (int i = 0; i < aliveEnemies.Count; i++)
        {
            if (aliveEnemies[i] != null)
            {
                aliveEnemies[i].OnEnemyDied -= HandleEnemyDied;
            }
        }

        aliveEnemies.Clear();
        aliveEnemyChases.Clear();
        RosterChanged?.Invoke();
    }

    private void HandleEnemyDied(EnemyHealth enemy)
    {
        if (enemy == null)
            return;

        enemy.OnEnemyDied -= HandleEnemyDied;
        aliveEnemies.Remove(enemy);

        EnemyChase enemyChase = enemy.GetComponentInParent<EnemyChase>();

        if (enemyChase == null)
        {
            enemyChase = enemy.GetComponentInChildren<EnemyChase>();
        }

        if (enemyChase != null)
        {
            aliveEnemyChases.Remove(enemyChase);
        }

        RosterChanged?.Invoke();
    }
}
