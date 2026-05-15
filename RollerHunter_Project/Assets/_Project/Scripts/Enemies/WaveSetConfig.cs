using UnityEngine;

[CreateAssetMenu(fileName = "WaveSetConfig", menuName = "Roller Hunter/Configs/Wave Set Config")]
public class WaveSetConfig : ScriptableObject
{
    [Header("Infinite Waves")]
    public GameObject enemyPrefab;
    [Min(1)] public int firstRoundEnemyCount = 3;
    [Tooltip("Order clips from calm to intense. 1-9 enemies use the first clip, 10-19 the second, 20-29 the third, and higher counts stay on the last clip.")]
    public AudioClip[] waveMusicClips;

    [Header("Wave Timing")]
    public float timeBetweenWaves = 3f;
    public bool startFirstWaveOnStart = true;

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
        activeTargetsPerWave = Mathf.Max(1, activeTargetsPerWave);
    }
}
