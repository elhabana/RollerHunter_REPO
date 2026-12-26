using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class WaveExecutionCoordinator
{
    private readonly SpawnPoint[] spawnPoints;
    private readonly float timeBetweenWaves;
    private readonly UIWave uiWave;
    private readonly EnemySpawnFeedback spawnFeedback;
    private readonly MainMenuMusicPlayer musicPlayer;
    private readonly float roundMusicVolume;
    private readonly int activeTargetsPerWave;
    private readonly float defenseTargetRevealDelay;
    private readonly int maxAliveEnemies;
    private readonly int maxConcurrentWaveEnemies;
    private readonly Func<AudioClip, int, IEnumerator> beforeMusicChange;

    public WaveExecutionCoordinator(
        SpawnPoint[] spawnPoints,
        float timeBetweenWaves,
        UIWave uiWave,
        EnemySpawnFeedback spawnFeedback,
        MainMenuMusicPlayer musicPlayer,
        float roundMusicVolume,
        int activeTargetsPerWave,
        float defenseTargetRevealDelay,
        int maxAliveEnemies,
        int maxConcurrentWaveEnemies,
        Func<AudioClip, int, IEnumerator> beforeMusicChange)
    {
        this.spawnPoints = spawnPoints;
        this.timeBetweenWaves = timeBetweenWaves;
        this.uiWave = uiWave;
        this.spawnFeedback = spawnFeedback;
        this.musicPlayer = musicPlayer;
        this.roundMusicVolume = roundMusicVolume;
        this.activeTargetsPerWave = Mathf.Max(1, activeTargetsPerWave);
        this.defenseTargetRevealDelay = Mathf.Max(0f, defenseTargetRevealDelay);
        this.maxAliveEnemies = Mathf.Max(1, maxAliveEnemies);
        this.maxConcurrentWaveEnemies = Mathf.Max(1, maxConcurrentWaveEnemies);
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
            Debug.LogWarning("No SpawnPoints assigned.");
            CancelActiveWaveState();
            yield break;
        }

        if (wave == null)
        {
            Debug.LogWarning("Wave is null. Index: " + waveIndex);
            CancelActiveWaveState();
            yield break;
        }

        if (wave.enemyPrefab == null && (wave.enemyVariants == null || wave.enemyVariants.Length == 0))
        {
            Debug.LogWarning("Wave '" + wave.waveName + "' has no enemy prefab or variants.");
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
            Debug.LogWarning("No alive buildings remain to start wave '" + wave.waveName + "'.");
            CancelActiveWaveState();
            onWaveAborted?.Invoke();
            yield break;
        }

        if (beforeMusicChange != null)
        {
            yield return beforeMusicChange(wave.musicClip, waveNumber);
        }

        if (musicPlayer != null && wave.musicClip != null)
        {
            musicPlayer.FadeToGameplayClip(wave.musicClip, roundMusicVolume);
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

        if (objectiveDirector != null)
        {
            yield return objectiveDirector.RevealActiveTargetsSequential(defenseTargetRevealDelay);
        }

        int enemyIndex = 0;
        int concurrentSpawnLimit = Mathf.Min(maxAliveEnemies, maxConcurrentWaveEnemies);
        float nextSpawnTime = 0f;

        while (PendingSpawnsInCurrentWave > 0 || GetAliveEnemyCount(getAliveEnemyCount) > 0)
        {
            if (PendingSpawnsInCurrentWave <= 0)
            {
                yield return null;
                continue;
            }

            int aliveEnemyCount = GetAliveEnemyCount(getAliveEnemyCount);
            if (aliveEnemyCount >= concurrentSpawnLimit)
            {
                yield return null;
                continue;
            }

            if (aliveEnemyCount > 0 && Time.time < nextSpawnTime)
            {
                yield return null;
                continue;
            }

            SpawnPoint spawnPoint = spawnPoints[enemyIndex % spawnPoints.Length];
            Vector3 spawnPosition;
            Quaternion spawnRotation = spawnPoint != null ? spawnPoint.transform.rotation : Quaternion.identity;

            if (!TryResolveSpawnPosition(spawnPoint, out spawnPosition))
            {
                string spawnPointName = spawnPoint != null ? spawnPoint.name : "null";
                Debug.LogWarning("SpawnPoint '" + spawnPointName + "' is not on a valid NavMesh.");
                PendingSpawnsInCurrentWave--;
                enemyIndex++;
                yield return new WaitForSeconds(wave.timeBetweenSpawns);
                continue;
            }

            if (spawnFeedback != null)
            {
                float revealDelay = spawnFeedback.PlaySpawnFeedback(spawnPoint, spawnPosition, spawnRotation);

                if (revealDelay > 0f)
                {
                    yield return new WaitForSeconds(revealDelay);
                }

                yield return null;
            }

            GameObject enemyPrefab = wave.SelectEnemyPrefabForSpawn();
            GameObject enemyObject = RuntimePrefabPool.Spawn(
                enemyPrefab,
                spawnPosition,
                spawnRotation
            );

            if (enemyObject == null)
            {
                Debug.LogWarning("Could not create an enemy for wave '" + wave.waveName + "'.");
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

            yield return null;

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
                Debug.LogWarning("The instantiated enemy has no EnemyHealth: " + enemyObject.name);
            }

            PendingSpawnsInCurrentWave--;
            enemyIndex++;
            nextSpawnTime = Time.time + Mathf.Max(0f, wave.timeBetweenSpawns);

            yield return null;
        }

        CancelActiveWaveState();
        onWaveCompleted?.Invoke();
    }

    private static int GetAliveEnemyCount(Func<int> getAliveEnemyCount)
    {
        return getAliveEnemyCount != null ? Mathf.Max(0, getAliveEnemyCount()) : 0;
    }

    private static bool TryResolveSpawnPosition(SpawnPoint spawnPoint, out Vector3 spawnPosition)
    {
        spawnPosition = spawnPoint != null ? spawnPoint.transform.position : Vector3.zero;

        if (spawnPoint == null)
            return false;

        if (!NavMesh.SamplePosition(spawnPosition, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            return false;

        spawnPosition = hit.position;
        return true;
    }
}
