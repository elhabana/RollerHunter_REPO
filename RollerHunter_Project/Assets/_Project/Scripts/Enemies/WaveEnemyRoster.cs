using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class WaveEnemyRoster
{
    private readonly List<EnemyHealth> aliveEnemies = new List<EnemyHealth>();
    private readonly List<EnemyChase> aliveEnemyChases = new List<EnemyChase>();

    public IReadOnlyList<EnemyChase> AliveEnemyChases => aliveEnemyChases;

    public void RegisterSpawnedEnemyChase(EnemyChase enemyChase)
    {
        if (enemyChase == null)
            return;

        if (!aliveEnemyChases.Contains(enemyChase))
        {
            aliveEnemyChases.Add(enemyChase);
        }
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

    public void AssignTargetBuildingToAliveEnemies(DefendableBuilding building)
    {
        aliveEnemyChases.RemoveAll(chase => chase == null || !chase.isActiveAndEnabled);

        for (int i = 0; i < aliveEnemyChases.Count; i++)
        {
            aliveEnemyChases[i].SetTargetBuilding(building);
        }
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

            if (NavMesh.SamplePosition(destination, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                destination = hit.position;
            }
            else if (NavMesh.SamplePosition(spawnPoint.transform.position, out hit, 5f, NavMesh.AllAreas))
            {
                destination = hit.position;
            }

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
    }
}
