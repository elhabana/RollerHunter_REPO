using UnityEngine;

[System.Serializable]
public class EnemyVariantSpawnConfig
{
    public string variantName = "Enemy";
    public GameObject prefab;
    [Min(1)] public int minimumWave = 1;
    [Min(0f)] public float baseWeight = 1f;
    [Min(0f)] public float weightIncreasePerWave = 0f;

    public float GetWeightForWave(int waveNumber)
    {
        if (prefab == null || waveNumber < minimumWave)
            return 0f;

        int wavesSinceUnlock = Mathf.Max(0, waveNumber - minimumWave);
        return Mathf.Max(0f, baseWeight + (wavesSinceUnlock * weightIncreasePerWave));
    }

    public void Normalize()
    {
        minimumWave = Mathf.Max(1, minimumWave);
        baseWeight = Mathf.Max(0f, baseWeight);
        weightIncreasePerWave = Mathf.Max(0f, weightIncreasePerWave);
    }
}

[CreateAssetMenu(fileName = "WaveSetConfig", menuName = "Roller Hunter/Configs/Wave Set Config")]
public class WaveSetConfig : ScriptableObject
{
    private const int DefaultMaxConcurrentWaveEnemies = 5;

    [Header("Infinite Waves")]
    public GameObject enemyPrefab;
    public EnemyVariantSpawnConfig[] enemyVariants;
    [Range(0f, 1f)] public float commonVariantMinimumShare = 0.45f;
    [Min(1)] public int firstRoundEnemyCount = 3;
    [Tooltip("Order clips from calm to intense. 1-9 enemies use the first clip, 10-19 the second, 20-29 the third, and higher counts stay on the last clip.")]
    public AudioClip[] waveMusicClips;

    [Header("Wave Timing")]
    public float timeBetweenWaves = 3f;
    public bool startFirstWaveOnStart = true;

    [Header("Performance Limits")]
    [Min(1)] public int maxAliveEnemies = 36;
    [Min(1)] public int maxConcurrentWaveEnemies = DefaultMaxConcurrentWaveEnemies;
    [Min(1)] public int maxEnemiesPerWave = 45;
    [Min(0.05f)] public float minSpawnInterval = 0.6f;
    public bool logWavePerformanceStats;

    [Header("Defense Objectives")]
    public int activeTargetsPerWave = 2;
    public DefendableBuilding[] defendableBuildings;

    [Header("Audio")]
    [Range(0f, 1f)] public float roundMusicVolume = 0.1f;
    public bool preloadWaveMusicOnStart = true;
    public bool warmupWaveAssetsInBackground = true;

    private void OnValidate()
    {
        firstRoundEnemyCount = Mathf.Max(1, firstRoundEnemyCount);
        commonVariantMinimumShare = Mathf.Clamp01(commonVariantMinimumShare);
        NormalizeEnemyVariants(enemyVariants);
        maxAliveEnemies = Mathf.Max(1, maxAliveEnemies);
        maxConcurrentWaveEnemies = maxConcurrentWaveEnemies <= 1
            ? DefaultMaxConcurrentWaveEnemies
            : maxConcurrentWaveEnemies;
        maxEnemiesPerWave = Mathf.Max(firstRoundEnemyCount, maxEnemiesPerWave);
        minSpawnInterval = Mathf.Max(0.05f, minSpawnInterval);
        activeTargetsPerWave = Mathf.Max(1, activeTargetsPerWave);
    }

    private static void NormalizeEnemyVariants(EnemyVariantSpawnConfig[] variants)
    {
        if (variants == null)
            return;

        for (int i = 0; i < variants.Length; i++)
        {
            variants[i]?.Normalize();
        }
    }
}
