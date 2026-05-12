using System;
using UnityEngine;

[CreateAssetMenu(fileName = "WaveSetConfig", menuName = "Roller Hunter/Configs/Wave Set Config")]
public class WaveSetConfig : ScriptableObject
{
    [Serializable]
    public class WaveDefinition
    {
        public string waveName;
        public GameObject enemyPrefab;
        public DefendableBuilding targetBuilding;
        public int enemyCount = 5;
        public float timeBetweenSpawns = 0.5f;
        public AudioClip musicClip;
    }

    [Header("Waves")]
    public WaveDefinition[] waves;

    [Header("Wave Timing")]
    public float timeBetweenWaves = 3f;
    public bool startFirstWaveOnStart = true;

    [Header("Audio")]
    [Range(0f, 1f)] public float roundMusicVolume = 0.1f;
    public bool preloadWaveMusicOnStart = true;
    public bool warmupWaveAssetsInBackground = true;
}
