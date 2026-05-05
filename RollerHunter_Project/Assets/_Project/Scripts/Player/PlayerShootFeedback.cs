using UnityEngine;

public class PlayerShootFeedback : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeaponShooter weaponShooter;
    [SerializeField] private Transform firePoint;
    [SerializeField] private AudioSource audioSource;

    [Header("VFX")]
    [SerializeField] private GameObject muzzleFlashPrefab;
    [SerializeField] private float muzzleFlashLifetime = 1f;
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

        SpawnTimedVfx(muzzleFlashPrefab, spawnPosition, spawnRotation, muzzleFlashLifetime);

        if (tracerPrefab != null)
        {
            GameObject tracerObject = Instantiate(tracerPrefab, spawnPosition, spawnRotation);
            ProjectileTracerVFX tracerInstance = tracerObject.GetComponent<ProjectileTracerVFX>();

            if (tracerInstance == null)
            {
                tracerInstance = tracerObject.AddComponent<ProjectileTracerVFX>();
            }

            tracerInstance.Play(
                spawnPosition,
                shotData.EndPoint,
                tracerSpeed,
                () => HandleTracerArrived(shotData)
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

        Quaternion impactRotation = shotData.SurfaceNormal.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(shotData.SurfaceNormal)
            : Quaternion.LookRotation(-shotData.Direction);

        SpawnTimedVfx(impactPrefab, shotData.EndPoint, impactRotation, impactLifetime);
        PlayClip(impactClip, shotData.EndPoint, impactVolume);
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

        GameObject instance = Instantiate(prefab, position, rotation);

        if (lifetime > 0f)
        {
            Destroy(instance, lifetime);
        }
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
}
