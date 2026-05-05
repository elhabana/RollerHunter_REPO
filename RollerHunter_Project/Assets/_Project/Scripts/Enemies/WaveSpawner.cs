using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;

public class WaveSpawner : MonoBehaviour
{
    public struct EnemySpawnData
    {
        public GameObject EnemyInstance;
        public SpawnPoint SpawnPoint;
        public Vector3 Position;
        public Quaternion Rotation;
    }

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

    [Header("Presentation")]
    [SerializeField] private EnemySpawnFeedback spawnFeedback;

    public event Action<EnemySpawnData> OnEnemySpawned;

    private readonly List<EnemyHealth> aliveEnemies = new List<EnemyHealth>();
    private int currentWaveIndex;
    private bool isWaveRunning;

    private void Start()
    {
        if (spawnFeedback == null)
        {
            spawnFeedback = GetComponent<EnemySpawnFeedback>();
        }

        if (startFirstWaveOnStart)
        {
            StartNextWave();
        }
    }

    public void StartNextWave()
    {
        if (isWaveRunning)
            return;

        if (currentWaveIndex >= waves.Length)
        {
            Debug.Log("No quedan mas rondas");

            if (uiWave != null)
            {
                uiWave.HideWaveUI();
            }

            return;
        }

        StartCoroutine(SpawnWaveCoroutine(waves[currentWaveIndex], currentWaveIndex + 1, currentWaveIndex));
        currentWaveIndex++;
    }

    private IEnumerator SpawnWaveCoroutine(Wave wave, int waveNumber, int waveIndex)
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("No hay SpawnPoints asignados");
            yield break;
        }

        if (wave == null)
        {
            Debug.LogWarning("La wave es null. Indice: " + waveIndex);
            yield break;
        }

        if (wave.enemyPrefab == null)
        {
            Debug.LogWarning("La wave '" + wave.waveName + "' no tiene enemyPrefab");
            yield break;
        }

        isWaveRunning = true;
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

        for (int enemyIndex = 0; enemyIndex < wave.enemyCount; enemyIndex++)
        {
            SpawnPoint spawnPoint = spawnPoints[enemyIndex % spawnPoints.Length];
            Vector3 spawnPosition = spawnPoint.transform.position;
            Quaternion spawnRotation = spawnPoint.transform.rotation;

            if (spawnFeedback != null)
            {
                float revealDelay = spawnFeedback.PlaySpawnFeedback(spawnPoint, spawnPosition, spawnRotation);

                if (revealDelay > 0f)
                {
                    yield return new WaitForSeconds(revealDelay);
                }
            }

            GameObject enemyObject = Instantiate(
                wave.enemyPrefab,
                spawnPosition,
                spawnRotation
            );

            OnEnemySpawned?.Invoke(new EnemySpawnData
            {
                EnemyInstance = enemyObject,
                SpawnPoint = spawnPoint,
                Position = spawnPosition,
                Rotation = spawnRotation
            });

            EnemyHealth enemyHealth = enemyObject.GetComponentInChildren<EnemyHealth>();

            if (enemyHealth != null)
            {
                aliveEnemies.Add(enemyHealth);
                enemyHealth.OnEnemyDied += HandleEnemyDied;
            }
            else
            {
                Debug.LogWarning("El enemigo instanciado no tiene EnemyHealth: " + enemyObject.name);
            }

            yield return new WaitForSeconds(wave.timeBetweenSpawns);
        }

        while (aliveEnemies.Count > 0)
        {
            aliveEnemies.RemoveAll(enemy => enemy == null);
            yield return null;
        }

        Debug.Log("Ronda terminada: " + wave.waveName);
        isWaveRunning = false;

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
