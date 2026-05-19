using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class WaveExecutionCoordinator
{
    private readonly SpawnPoint[] spawnPoints;
    private readonly float timeBetweenWaves;
    private readonly UIWave uiWave;
    private readonly EnemySpawnFeedback spawnFeedback;
    private readonly MainMenuMusicPlayer musicPlayer;
    private readonly float roundMusicVolume;
    private readonly int activeTargetsPerWave;
    private readonly int maxAliveEnemies;
    private readonly Func<AudioClip, int, IEnumerator> beforeMusicChange;

    public WaveExecutionCoordinator(
        SpawnPoint[] spawnPoints,
        float timeBetweenWaves,
        UIWave uiWave,
        EnemySpawnFeedback spawnFeedback,
        MainMenuMusicPlayer musicPlayer,
        float roundMusicVolume,
        int activeTargetsPerWave,
        int maxAliveEnemies,
        Func<AudioClip, int, IEnumerator> beforeMusicChange)
    {
        this.spawnPoints = spawnPoints;
        this.timeBetweenWaves = timeBetweenWaves;
        this.uiWave = uiWave;
        this.spawnFeedback = spawnFeedback;
        this.musicPlayer = musicPlayer;
        this.roundMusicVolume = roundMusicVolume;
        this.activeTargetsPerWave = Mathf.Max(1, activeTargetsPerWave);
        this.maxAliveEnemies = Mathf.Max(1, maxAliveEnemies);
        this.beforeMusicChange = beforeMusicChange;
    }

    public bool IsWaveRunning { get; private set; }
    public int PendingSpawnsInCurrentWave { get; private set; }

    public void AddPendingSpawns(int amount)
    {
        PendingSpawnsInCurrentWave += Mathf.Max(0, amount);
    }

    public void CancelActiveWaveState()
    {
        IsWaveRunning = false;
        PendingSpawnsInCurrentWave = 0;
    }

    public IEnumerator RunWave(
        WaveSpawner.Wave wave,
        int waveNumber,
        int waveIndex,
        WaveObjectiveDirector objectiveDirector,
        Action<EnemyChase> onEnemyChaseSpawned,
        Action<WaveSpawner.EnemySpawnData> onEnemySpawned,
        Action<EnemyHealth> onEnemyHealthSpawned,
        Func<int> getAliveEnemyCount,
        Action onWaveCompleted,
        Action onWaveAborted)
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("No hay SpawnPoints asignados");
            CancelActiveWaveState();
            yield break;
        }

        if (wave == null)
        {
            Debug.LogWarning("La wave es null. Indice: " + waveIndex);
            CancelActiveWaveState();
            yield break;
        }

        if (wave.enemyPrefab == null)
        {
            Debug.LogWarning("La wave '" + wave.waveName + "' no tiene enemyPrefab");
            CancelActiveWaveState();
            yield break;
        }

        IsWaveRunning = true;
        PendingSpawnsInCurrentWave = wave.enemyCount <= 0
            ? 0
            : Mathf.Max(1, wave.enemyCount);

        IReadOnlyList<DefendableBuilding> selectedTargetBuildings = objectiveDirector != null
            ? objectiveDirector.SelectTargetsForNewWave(activeTargetsPerWave)
            : null;

        if (selectedTargetBuildings == null || selectedTargetBuildings.Count == 0)
        {
            Debug.LogWarning("No queda ningun edificio con vida para iniciar la wave '" + wave.waveName + "'.");
            CancelActiveWaveState();
            onWaveAborted?.Invoke();
            yield break;
        }

        if (musicPlayer != null && wave.musicClip != null)
        {
            if (beforeMusicChange != null)
            {
                yield return beforeMusicChange(wave.musicClip, waveNumber);
            }

            musicPlayer.FadeToClip(wave.musicClip, roundMusicVolume);
        }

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

        objectiveDirector?.ShowActiveTargets();

        int enemyIndex = 0;

        while (PendingSpawnsInCurrentWave > 0 || getAliveEnemyCount() > 0)
        {
            if (PendingSpawnsInCurrentWave <= 0)
            {
                yield return null;
                continue;
            }

            int aliveEnemyCount = getAliveEnemyCount != null ? getAliveEnemyCount() : 0;
            if (aliveEnemyCount >= maxAliveEnemies)
            {
                yield return null;
                continue;
            }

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

            GameObject enemyObject = RuntimePrefabPool.Spawn(
                wave.enemyPrefab,
                spawnPosition,
                spawnRotation
            );

            if (enemyObject == null)
            {
                Debug.LogWarning("No se pudo crear el enemigo de la wave '" + wave.waveName + "'.");
                PendingSpawnsInCurrentWave--;
                enemyIndex++;
                yield return new WaitForSeconds(wave.timeBetweenSpawns);
                continue;
            }

            EnemyChase enemyChase = enemyObject.GetComponentInChildren<EnemyChase>();

            if (enemyChase != null)
            {
                DefendableBuilding spawnTargetBuilding = objectiveDirector != null
                    ? objectiveDirector.GetTargetForSpawn(enemyIndex)
                    : null;

                enemyChase.SetTargetBuilding(spawnTargetBuilding);
                onEnemyChaseSpawned?.Invoke(enemyChase);
            }

            onEnemySpawned?.Invoke(new WaveSpawner.EnemySpawnData
            {
                EnemyInstance = enemyObject,
                SpawnPoint = spawnPoint,
                Position = spawnPosition,
                Rotation = spawnRotation
            });

            EnemyHealth enemyHealth = enemyObject.GetComponentInChildren<EnemyHealth>();

            if (enemyHealth != null)
            {
                onEnemyHealthSpawned?.Invoke(enemyHealth);
            }
            else
            {
                Debug.LogWarning("El enemigo instanciado no tiene EnemyHealth: " + enemyObject.name);
            }

            PendingSpawnsInCurrentWave--;
            enemyIndex++;

            yield return new WaitForSeconds(wave.timeBetweenSpawns);
        }

        CancelActiveWaveState();
        onWaveCompleted?.Invoke();
    }
}
