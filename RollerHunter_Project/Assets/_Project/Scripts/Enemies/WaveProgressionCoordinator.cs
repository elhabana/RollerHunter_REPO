using UnityEngine;

public sealed class WaveProgressionCoordinator
{
    private const float FirstRoundSpawnInterval = 2f;
    private const float MinSpawnInterval = 0.35f;
    private const float SpawnIntervalDecreasePerRound = 0.08f;
    private const float EnemyGrowthPerRound = 1.5f;
    private const int EnemiesPerMusicIntensityStep = 10;

    private GameObject enemyPrefab;
    private int firstRoundEnemyCount;
    private AudioClip[] waveMusicClips;
    private int nextWaveNumber = 1;

    public WaveProgressionCoordinator(GameObject enemyPrefab, int firstRoundEnemyCount, AudioClip[] waveMusicClips)
    {
        SetConfig(enemyPrefab, firstRoundEnemyCount, waveMusicClips);
    }

    public void SetConfig(GameObject enemyPrefab, int firstRoundEnemyCount, AudioClip[] waveMusicClips)
    {
        this.enemyPrefab = enemyPrefab;
        this.firstRoundEnemyCount = Mathf.Max(1, firstRoundEnemyCount);
        this.waveMusicClips = waveMusicClips;
    }

    public bool TryGetNextWave(out WaveSpawner.Wave wave, out int waveIndex, out int waveNumber)
    {
        wave = null;
        waveIndex = -1;
        waveNumber = -1;

        if (enemyPrefab == null)
            return false;

        waveNumber = Mathf.Max(1, nextWaveNumber);
        waveIndex = waveNumber - 1;
        int completedRounds = waveNumber - 1;

        int enemyCount = firstRoundEnemyCount + Mathf.FloorToInt(completedRounds * EnemyGrowthPerRound);

        wave = new WaveSpawner.Wave
        {
            waveName = "Wave " + waveNumber,
            enemyPrefab = enemyPrefab,
            enemyCount = enemyCount,
            timeBetweenSpawns = Mathf.Max(MinSpawnInterval, FirstRoundSpawnInterval - (completedRounds * SpawnIntervalDecreasePerRound)),
            musicClip = ResolveMusicClip(enemyCount)
        };

        nextWaveNumber++;
        return true;
    }

    private AudioClip ResolveMusicClip(int enemyCount)
    {
        if (waveMusicClips == null || waveMusicClips.Length == 0)
            return null;

        int intensityIndex = Mathf.Max(0, (enemyCount / EnemiesPerMusicIntensityStep));
        int clipIndex = Mathf.Clamp(intensityIndex, 0, waveMusicClips.Length - 1);
        return waveMusicClips[clipIndex];
    }
}
