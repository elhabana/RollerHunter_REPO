using System.Collections;
using UnityEngine;

public class PlayerDamageVFXFeedback : MonoBehaviour
{
    private const string RuntimeAudioRootName = "PlayerDamageAudio";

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

        ConfigureAudioSource();
        PreloadDamageClip();
    }

    public IEnumerator WarmupAsync(int count = 1, int budgetPerFrame = 1)
    {
        yield return RuntimeAudioPreloader.LoadAsync(damageClip);

        if (damageVfxPrefab != null)
        {
            yield return RuntimeVfxUtility.WarmupAsync(damageVfxPrefab, count, budgetPerFrame);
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

    private void OnValidate()
    {
        damageVfxLifetime = Mathf.Max(0f, damageVfxLifetime);
        sideOffset = Mathf.Max(0f, sideOffset);
        damageVolume = Mathf.Clamp01(damageVolume);
    }

    private void HandlePlayerDamaged(PlayerHealth.DamageFeedbackData feedbackData)
    {
        Vector3 direction = feedbackData.HitDirection.sqrMagnitude > 0.001f
            ? feedbackData.HitDirection.normalized
            : transform.forward;

        Vector3 spawnPosition = feedbackData.HitPoint;

        if (vfxAnchor != null)
        {
            Vector3 localSideOffset = vfxAnchor.InverseTransformDirection(direction) * sideOffset;
            spawnPosition = vfxAnchor.TransformPoint(localOffset + localSideOffset);
            SpawnDamageVfx(direction, localSideOffset, spawnPosition);
        }

        PlayDamageClip();
    }

    private void SpawnDamageVfx(Vector3 direction, Vector3 localSideOffset, Vector3 spawnPosition)
    {
        if (damageVfxPrefab == null || vfxAnchor == null)
            return;

        Quaternion spawnRotation = Quaternion.LookRotation(direction, Vector3.up);

        GameObject instance = RuntimePrefabPool.Spawn(damageVfxPrefab, spawnPosition, spawnRotation);

        if (instance == null)
            return;

        Transform instanceTransform = instance.transform;
        instanceTransform.SetParent(vfxAnchor, true);
        instanceTransform.localPosition = localOffset + localSideOffset;
        instanceTransform.rotation = spawnRotation;
        RuntimeVfxUtility.RestartParticles(instance);
        RuntimeVfxUtility.ReleaseOrDestroy(instance, damageVfxLifetime);
    }

    private void PlayDamageClip()
    {
        if (damageClip == null || damageVolume <= 0f)
            return;

        PlayDamageClipOneShot();
    }

    private void ConfigureAudioSource()
    {
        if (damageClip == null)
            return;

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 1f;
        audioSource.enabled = true;
    }

    private void PreloadDamageClip()
    {
        if (damageClip == null || damageClip.loadType == AudioClipLoadType.Streaming)
            return;

        if (damageClip.loadState == AudioDataLoadState.Unloaded)
        {
            damageClip.LoadAudioData();
        }
    }

    private void PlayDamageClipOneShot()
    {
        GameObject audioObject = new GameObject(RuntimeAudioRootName);
        AudioSource oneShotSource = audioObject.AddComponent<AudioSource>();

        oneShotSource.playOnAwake = false;
        oneShotSource.loop = false;
        oneShotSource.spatialBlend = 0f;
        oneShotSource.volume = 1f;
        oneShotSource.clip = damageClip;

        if (audioSource != null)
        {
            oneShotSource.outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
            oneShotSource.pitch = audioSource.pitch;
            oneShotSource.priority = audioSource.priority;
            oneShotSource.ignoreListenerPause = audioSource.ignoreListenerPause;
        }

        oneShotSource.Play();

        Destroy(audioObject, damageClip.length + 0.1f);
    }

}
