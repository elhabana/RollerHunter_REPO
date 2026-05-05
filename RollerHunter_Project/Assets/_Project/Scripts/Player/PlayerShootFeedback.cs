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
    [SerializeField] private ProjectileTracerVFX tracerPrefab;
    [SerializeField] private float tracerSpeed = 80f;
    [SerializeField] private GameObject impactPrefab;
    [SerializeField] private float impactLifetime = 2f;

    [Header("Audio")]
    [SerializeField] private AudioClip shotClip;
    [SerializeField] private AudioClip tracerClip;
    [SerializeField] private AudioClip impactClip;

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
        weaponShooter.OnShotHit += HandleShotHit;
    }

    private void OnDisable()
    {
        if (weaponShooter == null)
            return;

        weaponShooter.OnShotFired -= HandleShotFired;
        weaponShooter.OnShotHit -= HandleShotHit;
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
            ProjectileTracerVFX tracerInstance = Instantiate(tracerPrefab, spawnPosition, spawnRotation);
            tracerInstance.Play(spawnPosition, shotData.EndPoint, tracerSpeed);
        }

        PlayClip(shotClip, spawnPosition);
        PlayClip(tracerClip, spawnPosition);
    }

    private void HandleShotHit(WeaponShooter.ShotFeedbackData shotData)
    {
        Quaternion impactRotation = shotData.SurfaceNormal.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(shotData.SurfaceNormal)
            : Quaternion.LookRotation(-shotData.Direction);

        SpawnTimedVfx(impactPrefab, shotData.EndPoint, impactRotation, impactLifetime);
        PlayClip(impactClip, shotData.EndPoint);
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

    private void PlayClip(AudioClip clip, Vector3 position)
    {
        if (clip == null)
            return;

        if (audioSource != null)
        {
            audioSource.PlayOneShot(clip);
            return;
        }

        AudioSource.PlayClipAtPoint(clip, position);
    }
}
