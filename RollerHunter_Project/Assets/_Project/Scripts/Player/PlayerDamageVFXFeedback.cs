using UnityEngine;

public class PlayerDamageVFXFeedback : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Transform vfxAnchor;
    [SerializeField] private AudioSource audioSource;

    [Header("VFX")]
    [SerializeField] private GameObject damageVfxPrefab;
    [SerializeField] private float damageVfxLifetime = 2f;
    [SerializeField] private Vector3 localOffset = new Vector3(0f, 1f, 0f);
    [SerializeField] private float sideOffset = 0.35f;

    [Header("Audio")]
    [SerializeField] private AudioClip damageClip;
    [SerializeField] [Range(0f, 1f)] private float damageVolume = 1f;

    private void Awake()
    {
        if (playerHealth == null)
        {
            playerHealth = GetComponent<PlayerHealth>();
        }

        if (vfxAnchor == null)
        {
            vfxAnchor = transform;
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    private void OnEnable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDamaged += HandlePlayerDamaged;
        }
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDamaged -= HandlePlayerDamaged;
        }
    }

    private void HandlePlayerDamaged(PlayerHealth.DamageFeedbackData feedbackData)
    {
        if (damageVfxPrefab == null || vfxAnchor == null)
            return;

        Vector3 direction = feedbackData.HitDirection.sqrMagnitude > 0.001f
            ? feedbackData.HitDirection.normalized
            : vfxAnchor.forward;

        Vector3 spawnPosition = vfxAnchor.TransformPoint(localOffset) + (direction * sideOffset);
        Quaternion spawnRotation = Quaternion.LookRotation(direction, Vector3.up);

        GameObject instance = Instantiate(damageVfxPrefab, spawnPosition, spawnRotation);

        if (damageVfxLifetime > 0f)
        {
            Destroy(instance, damageVfxLifetime);
        }

        PlayDamageClip(spawnPosition);
    }

    private void PlayDamageClip(Vector3 position)
    {
        if (damageClip == null)
            return;

        if (audioSource != null)
        {
            audioSource.PlayOneShot(damageClip, damageVolume);
            return;
        }

        AudioSource.PlayClipAtPoint(damageClip, position, damageVolume);
    }
}
