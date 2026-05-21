using UnityEngine;

public sealed class WaveProgressionCoordinator
{
    private const float FirstRoundSpawnInterval = 2f;
    private const float DefaultMinSpawnInterval = 0.6f;
    private const float SpawnIntervalDecreasePerRound = 0.08f;
    private const float EnemyGrowthPerRound = 1.5f;
    private const int EnemiesPerMusicIntensityStep = 10;
    private const int DefaultMaxEnemiesPerWave = 45;

    private GameObject enemyPrefab;
    private EnemyVariantSpawnConfig[] enemyVariants;
    private float commonVariantMinimumShare = 0.45f;
    private int firstRoundEnemyCount;
    private int maxEnemiesPerWave = DefaultMaxEnemiesPerWave;
    private float minSpawnInterval = DefaultMinSpawnInterval;
    private AudioClip[] waveMusicClips;
    private int nextWaveNumber = 1;

    public WaveProgressionCoordinator(
        GameObject enemyPrefab,
        EnemyVariantSpawnConfig[] enemyVariants,
        float commonVariantMinimumShare,
        int firstRoundEnemyCount,
        AudioClip[] waveMusicClips,
        int maxEnemiesPerWave = DefaultMaxEnemiesPerWave,
        float minSpawnInterval = DefaultMinSpawnInterval)
    {
        SetConfig(enemyPrefab, enemyVariants, commonVariantMinimumShare, firstRoundEnemyCount, waveMusicClips, maxEnemiesPerWave, minSpawnInterval);
    }

    public void SetConfig(
        GameObject enemyPrefab,
        EnemyVariantSpawnConfig[] enemyVariants,
        float commonVariantMinimumShare,
        int firstRoundEnemyCount,
        AudioClip[] waveMusicClips,
        int maxEnemiesPerWave = DefaultMaxEnemiesPerWave,
        float minSpawnInterval = DefaultMinSpawnInterval)
    {
        this.enemyPrefab = enemyPrefab;
        this.enemyVariants = enemyVariants;
        this.commonVariantMinimumShare = Mathf.Clamp01(commonVariantMinimumShare);
        this.firstRoundEnemyCount = Mathf.Max(1, firstRoundEnemyCount);
        this.waveMusicClips = waveMusicClips;
        this.maxEnemiesPerWave = Mathf.Max(this.firstRoundEnemyCount, maxEnemiesPerWave);
        this.minSpawnInterval = Mathf.Max(0.05f, minSpawnInterval);
    }

    public bool TryGetNextWave(out WaveSpawner.Wave wave, out int waveIndex, out int waveNumber)
    {
        wave = null;
        waveIndex = -1;
        waveNumber = -1;

        if (enemyPrefab == null && !HasAnyVariantPrefab())
            return false;

        waveNumber = Mathf.Max(1, nextWaveNumber);
        waveIndex = waveNumber - 1;
        int completedRounds = waveNumber - 1;

        int scaledEnemyCount = firstRoundEnemyCount + Mathf.FloorToInt(completedRounds * EnemyGrowthPerRound);
        int enemyCount = Mathf.Min(scaledEnemyCount, maxEnemiesPerWave);

        wave = new WaveSpawner.Wave
        {
            waveName = "Wave " + waveNumber,
            waveNumber = waveNumber,
            enemyPrefab = enemyPrefab,
            enemyVariants = enemyVariants,
            commonVariantMinimumShare = commonVariantMinimumShare,
            enemyCount = enemyCount,
            timeBetweenSpawns = Mathf.Max(minSpawnInterval, FirstRoundSpawnInterval - (completedRounds * SpawnIntervalDecreasePerRound)),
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

    private bool HasAnyVariantPrefab()
    {
        if (enemyVariants == null)
            return false;

        for (int i = 0; i < enemyVariants.Length; i++)
        {
            if (enemyVariants[i] != null && enemyVariants[i].prefab != null)
                return true;
        }

        return false;
    }
}
