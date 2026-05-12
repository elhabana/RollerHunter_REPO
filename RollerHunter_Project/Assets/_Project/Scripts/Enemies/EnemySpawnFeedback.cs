using System.Collections;
using UnityEngine;

public class EnemySpawnFeedback : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WaveSpawner waveSpawner;
    [SerializeField] private AudioSource audioSource;

    [Header("VFX")]
    [SerializeField] private GameObject spawnVfxPrefab;
    [SerializeField] private float spawnVfxLifetime = 3f;
    [SerializeField] [Range(0f, 1f)] private float enemyRevealNormalizedTime = 0.5f;
    [SerializeField] private Vector3 spawnVfxOffset = Vector3.zero;

    [Header("Audio")]
    [SerializeField] private AudioClip spawnClip;
    [SerializeField] [Range(0f, 1f)] private float spawnVolume = 1f;

    private AudioSource lastSpawnPointAudioSource;

    private void Awake()
    {
        if (waveSpawner == null)
        {
            waveSpawner = GetComponent<WaveSpawner>();
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        WarmupVfxPool();
    }

    public float PlaySpawnFeedback(SpawnPoint spawnPoint, Vector3 position, Quaternion rotation)
    {
        PlaySpawnLikeFeedback(spawnPoint, position, rotation);

        if (spawnVfxPrefab == null || spawnVfxLifetime <= 0f)
            return 0f;

        return spawnVfxLifetime * enemyRevealNormalizedTime;
    }

    public void PlaySpawnLikeFeedback(SpawnPoint spawnPoint, Vector3 position, Quaternion rotation)
    {
        lastSpawnPointAudioSource = spawnPoint != null ? spawnPoint.AudioSource : null;

        Vector3 spawnPosition = position + spawnVfxOffset;
        SpawnTimedVfx(spawnPosition, rotation);
        PlaySpawnClip(spawnPosition);
    }

    private void SpawnTimedVfx(Vector3 position, Quaternion rotation)
    {
        if (spawnVfxPrefab == null)
            return;

        GameObject instance = RuntimePrefabPool.Spawn(spawnVfxPrefab, position, rotation);
        ForceOneShot(instance);

        ScheduleRelease(instance, spawnVfxLifetime);
    }

    private void PlaySpawnClip(Vector3 position)
    {
        if (spawnClip == null)
            return;

        AudioSource targetAudioSource = ResolveAudioSource();

        if (targetAudioSource != null)
        {
            targetAudioSource.PlayOneShot(spawnClip, spawnVolume);
            return;
        }

        AudioSource.PlayClipAtPoint(spawnClip, position, spawnVolume);
    }

    private AudioSource ResolveAudioSource()
    {
        return lastSpawnPointAudioSource != null ? lastSpawnPointAudioSource : audioSource;
    }

    private void ForceOneShot(GameObject instance)
    {
        ParticleSystem[] particleSystems = instance.GetComponentsInChildren<ParticleSystem>(true);

        for (int i = 0; i < particleSystems.Length; i++)
        {
            ParticleSystem particleSystem = particleSystems[i];
            ParticleSystem.MainModule main = particleSystem.main;
            main.loop = false;
            particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particleSystem.Clear(true);
            particleSystem.Play(true);
        }
    }

    private void OnValidate()
    {
        spawnVfxLifetime = Mathf.Max(0f, spawnVfxLifetime);
    }

    public IEnumerator WarmupAsync()
    {
        if (spawnClip != null && spawnClip.loadState == AudioDataLoadState.Unloaded)
        {
            spawnClip.LoadAudioData();

            while (spawnClip.loadState == AudioDataLoadState.Loading)
            {
                yield return null;
            }
        }

        if (spawnVfxPrefab == null)
            yield break;

        RuntimePrefabPool.Warmup(spawnVfxPrefab);
        yield return null;
    }

    private void ScheduleRelease(GameObject instance, float lifetime)
    {
        if (instance == null)
            return;

        PooledInstance pooledInstance = instance.GetComponent<PooledInstance>();

        if (pooledInstance != null)
        {
            pooledInstance.ScheduleRelease(lifetime);
            return;
        }

        if (lifetime > 0f)
        {
            Destroy(instance, lifetime);
        }
    }

    private void WarmupVfxPool()
    {
        if (spawnVfxPrefab == null)
            return;

        RuntimePrefabPool.Warmup(spawnVfxPrefab);
    }
}
