using UnityEngine;

public class PlayerShootFeedback : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeaponShooter weaponShooter;
    [SerializeField] private Transform firePoint;
    [SerializeField] private AudioSource audioSource;

    [Header("VFX")]
    [SerializeField] private GameObject tracerPrefab;
    [SerializeField] private float tracerSpeed = 80f;
    [SerializeField] private GameObject impactPrefab;
    [SerializeField] private float impactLifetime = 2f;

    [Header("Audio")]
    [SerializeField] private AudioClip shotClip;
    [SerializeField] [Range(0f, 1f)] private float shotVolume = 1f;
    [SerializeField] private AudioClip tracerClip;
    [SerializeField] [Range(0f, 1f)] private float tracerVolume = 0.8f;
    [SerializeField] private AudioClip impactClip;
    [SerializeField] [Range(0f, 1f)] private float impactVolume = 1f;

    private void Awake()
    {
        if (weaponShooter == null)
        {
            weaponShooter = GetComponent<WeaponShooter>();
        }

        WarmupVfxPool(tracerPrefab);
        WarmupVfxPool(impactPrefab);
    }

    private void OnEnable()
    {
        if (weaponShooter == null)
            return;

        weaponShooter.OnShotFired += HandleShotFired;
    }

    private void OnDisable()
    {
        if (weaponShooter == null)
            return;

        weaponShooter.OnShotFired -= HandleShotFired;
    }

    private void HandleShotFired(WeaponShooter.ShotFeedbackData shotData)
    {
        Vector3 spawnPosition = GetSpawnPosition(shotData);
        Quaternion spawnRotation = shotData.Direction.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(shotData.Direction)
            : transform.rotation;

        if (tracerPrefab != null)
        {
            GameObject tracerObject = RuntimePrefabPool.Spawn(tracerPrefab, spawnPosition, spawnRotation);
            ProjectileTracerVFX tracerInstance = tracerObject.GetComponent<ProjectileTracerVFX>();

            if (tracerInstance == null)
            {
                tracerInstance = tracerObject.AddComponent<ProjectileTracerVFX>();
            }

            tracerInstance.Play(
                spawnPosition,
                shotData.EndPoint,
                tracerSpeed,
                () => HandleTracerArrived(shotData),
                shotData.ImpactFollowTarget,
                shotData.ImpactFollowLocalPoint
            );
        }
        else if (shotData.HasHit)
        {
            HandleTracerArrived(shotData);
        }

        PlayClip(shotClip, spawnPosition, shotVolume);
        PlayClip(tracerClip, spawnPosition, tracerVolume);
    }

    private void HandleTracerArrived(WeaponShooter.ShotFeedbackData shotData)
    {
        if (!shotData.HasHit)
            return;

        Vector3 impactPoint = shotData.ResolveImpactPoint();
        weaponShooter?.ApplyDamageFromShot(shotData);

        Quaternion impactRotation = shotData.SurfaceNormal.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(shotData.SurfaceNormal)
            : Quaternion.LookRotation(-shotData.Direction);

        SpawnTimedVfx(impactPrefab, impactPoint, impactRotation, impactLifetime);
        PlayClip(impactClip, impactPoint, impactVolume);
    }

    private Vector3 GetSpawnPosition(WeaponShooter.ShotFeedbackData shotData)
    {
        if (firePoint != null)
            return firePoint.position;

        return shotData.Origin;
    }

    private void SpawnTimedVfx(GameObject prefab, Vector3 position, Quaternion rotation, float lifetime)
    {
        if (prefab == null)
            return;

        GameObject instance = RuntimePrefabPool.Spawn(prefab, position, rotation);
        RestartOneShotParticles(instance);
        ScheduleRelease(instance, lifetime);
    }

    private void PlayClip(AudioClip clip, Vector3 position, float volume)
    {
        if (clip == null || volume <= 0f)
            return;

        if (audioSource != null)
        {
            audioSource.PlayOneShot(clip, volume);
            return;
        }

        AudioSource.PlayClipAtPoint(clip, position, volume);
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

    private void WarmupVfxPool(GameObject prefab)
    {
        if (prefab == null)
            return;

        RuntimePrefabPool.Warmup(prefab);
    }

    private void RestartOneShotParticles(GameObject instance)
    {
        if (instance == null)
            return;

        ParticleSystem[] particleSystems = instance.GetComponentsInChildren<ParticleSystem>(true);

        for (int i = 0; i < particleSystems.Length; i++)
        {
            ParticleSystem particleSystem = particleSystems[i];
            particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particleSystem.Clear(true);
            particleSystem.Play(true);
        }
    }
}
