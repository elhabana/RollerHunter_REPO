using System.Collections.Generic;
using UnityEngine;

public class ScoreGameplayBinder : MonoBehaviour
{
    [SerializeField] private ScoreManager scoreManager;
    [SerializeField] private WaveSpawner waveSpawner;
    [SerializeField] private DefendableBuilding[] defendableBuildings;

    private readonly HashSet<EnemyHealth> trackedEnemies = new HashSet<EnemyHealth>();
    private readonly List<DefendableBuilding> aliveBuildingsBuffer = new List<DefendableBuilding>(8);

    private void Awake()
    {
        ResolveReferences();
        UpdateBuildingsAlive();
    }

    private void OnEnable()
    {
        ResolveReferences();
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    public int CountBuildingsAlive()
    {
        ResolveBuildings();

        int aliveCount = 0;

        for (int i = 0; i < defendableBuildings.Length; i++)
        {
            DefendableBuilding building = defendableBuildings[i];

            if (building != null && !building.IsDestroyed)
            {
                aliveCount++;
            }
        }

        return aliveCount;
    }

    public void UpdateBuildingsAlive()
    {
        // Buildings are tracked by gameplay, but they no longer affect or display score.
    }

    private void ResolveReferences()
    {
        if (scoreManager == null)
        {
            scoreManager = GameplayReferenceCache.GetScoreManager();
        }

        if (waveSpawner == null)
        {
            waveSpawner = GameplayReferenceCache.FindFirst<WaveSpawner>();
        }

        ResolveBuildings();
    }

    private void ResolveBuildings()
    {
        if (defendableBuildings != null && defendableBuildings.Length > 0)
            return;

        DefendableBuilding.GetAliveBuildings(aliveBuildingsBuffer);
        defendableBuildings = aliveBuildingsBuffer.ToArray();
    }

    private void Subscribe()
    {
        if (waveSpawner != null)
        {
            waveSpawner.OnEnemySpawned -= HandleEnemySpawned;
            waveSpawner.OnEnemySpawned += HandleEnemySpawned;
            waveSpawner.OnWaveCompleted -= HandleWaveCompleted;
            waveSpawner.OnWaveCompleted += HandleWaveCompleted;
        }

        for (int i = 0; i < defendableBuildings.Length; i++)
        {
            if (defendableBuildings[i] == null)
                continue;

            defendableBuildings[i].OnDestroyed -= HandleBuildingDestroyed;
            defendableBuildings[i].OnDestroyed += HandleBuildingDestroyed;
        }
    }

    private void Unsubscribe()
    {
        if (waveSpawner != null)
        {
            waveSpawner.OnEnemySpawned -= HandleEnemySpawned;
            waveSpawner.OnWaveCompleted -= HandleWaveCompleted;
        }

        foreach (EnemyHealth enemyHealth in trackedEnemies)
        {
            if (enemyHealth != null)
            {
                enemyHealth.OnEnemyDied -= HandleEnemyDied;
            }
        }

        trackedEnemies.Clear();

        if (defendableBuildings == null)
            return;

        for (int i = 0; i < defendableBuildings.Length; i++)
        {
            if (defendableBuildings[i] != null)
            {
                defendableBuildings[i].OnDestroyed -= HandleBuildingDestroyed;
            }
        }
    }

    private void HandleEnemySpawned(WaveSpawner.EnemySpawnData spawnData)
    {
        if (spawnData.EnemyInstance == null)
            return;

        EnemyHealth enemyHealth = spawnData.EnemyInstance.GetComponentInChildren<EnemyHealth>();

        if (enemyHealth == null || trackedEnemies.Contains(enemyHealth))
            return;

        trackedEnemies.Add(enemyHealth);
        enemyHealth.OnEnemyDied += HandleEnemyDied;
    }

    private void HandleEnemyDied(EnemyHealth enemyHealth)
    {
        if (enemyHealth != null)
        {
            enemyHealth.OnEnemyDied -= HandleEnemyDied;
            trackedEnemies.Remove(enemyHealth);
        }

        scoreManager?.AddKill();
    }

    private void HandleWaveCompleted(int waveNumber)
    {
        scoreManager?.AddWaveCompleted();
    }

    private void HandleBuildingDestroyed(DefendableBuilding building)
    {
        UpdateBuildingsAlive();
    }
}
