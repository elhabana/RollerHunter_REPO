using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaveSpawner : MonoBehaviour
{
    [System.Serializable]
    public class Wave
    {
        public string waveName;
        public GameObject enemyPrefab;
        public int enemyCount = 5;
        public float timeBetweenSpawns = 0.5f;
    }

    [Header("Waves")]
    [SerializeField] private Wave[] waves;

    [Header("Spawn Points")]
    [SerializeField] private SpawnPoint[] spawnPoints;

    [Header("Wave Timing")]
    [SerializeField] private float timeBetweenWaves = 3f;
    [SerializeField] private bool startFirstWaveOnStart = true;

    [Header("UI")]
    [SerializeField] private UIWave uiWave;

    private int currentWaveIndex = 0;
    private bool isSpawning;
    private readonly List<EnemyHealth> aliveEnemies = new();

    private void Start()
    {
        if (startFirstWaveOnStart)
        {
            StartNextWave();
        }
    }

    public void StartNextWave()
    {
        if (isSpawning)
            return;

        if (currentWaveIndex >= waves.Length)
        {
            Debug.Log("No quedan más rondas");
            if (uiWave != null)
            {
                uiWave.HideWaveUI();
            }
            return;
        }

        StartCoroutine(SpawnWaveCoroutine(waves[currentWaveIndex], currentWaveIndex + 1));
        currentWaveIndex++;
    }

    private IEnumerator SpawnWaveCoroutine(Wave wave, int waveNumber)
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("No hay SpawnPoints asignados");
            yield break;
        }

        if (wave.enemyPrefab == null)
        {
            Debug.LogWarning("La wave no tiene enemyPrefab");
            yield break;
        }

        isSpawning = true;
        aliveEnemies.Clear();

        if (uiWave != null)
        {
            uiWave.ShowWave(waveNumber);

            float countdown = timeBetweenWaves;

            while (countdown > 0f)
            {
                uiWave.SetTimer(countdown);
                countdown -= Time.deltaTime;
                yield return null;
            }

            uiWave.SetTimer(0f);
            uiWave.HideWaveUI();
        }

        int spawnCount = spawnPoints.Length;
        int baseEnemiesPerSpawn = wave.enemyCount / spawnCount;
        int remainder = wave.enemyCount % spawnCount;

        for (int i = 0; i < spawnCount; i++)
        {
            int enemiesToSpawnHere = baseEnemiesPerSpawn;

            if (i < remainder)
            {
                enemiesToSpawnHere++;
            }

            for (int j = 0; j < enemiesToSpawnHere; j++)
            {
                GameObject enemyObject = Instantiate(
                    wave.enemyPrefab,
                    spawnPoints[i].transform.position,
                    spawnPoints[i].transform.rotation
                );

                EnemyHealth enemyHealth = enemyObject.GetComponent<EnemyHealth>();

                if (enemyHealth != null)
                {
                    aliveEnemies.Add(enemyHealth);
                    enemyHealth.OnEnemyDied += HandleEnemyDied;
                }

                yield return new WaitForSeconds(wave.timeBetweenSpawns);
            }
        }

        isSpawning = false;

        while (aliveEnemies.Count > 0)
        {
            yield return null;
        }

        Debug.Log("Ronda terminada: " + wave.waveName);

        StartNextWave();
    }

    private void HandleEnemyDied(EnemyHealth enemy)
    {
        if (enemy == null)
            return;

        enemy.OnEnemyDied -= HandleEnemyDied;
        aliveEnemies.Remove(enemy);
    }
}
