using System;
using System.Collections;
using UnityEngine;

public class DefendableBuilding : MonoBehaviour, IDamageable
{
    [Header("Identity")]
    [SerializeField] private string displayName;

    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;

    [Header("Round Marker VFX")]
    [SerializeField] private GameObject roundMarkerVfxPrefab;
    [SerializeField] private Vector3 roundMarkerOffset = new Vector3(0f, 2f, 0f);
    [SerializeField] private bool useBuildingRotationForMarker;
    [SerializeField] [Range(0f, 1f)] private float markerMinAlpha = 0.2f;
    [SerializeField] [Range(0f, 1f)] private float markerMaxAlpha = 0.85f;
    [SerializeField] private float markerPulseSpeed = 2f;
    [SerializeField] private bool markerUsesUnscaledTime;

    [Header("Destroyed VFX")]
    [SerializeField] private GameObject destroyedStateVfxObject;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip destroySound;
    [SerializeField] [Range(0f, 1f)] private float destroySoundVolume = 1f;

    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? gameObject.name : displayName;
    public float MaxHealth => maxHealth;
    public float CurrentHealth { get; private set; }
    public bool IsDestroyed { get; private set; }

    public event Action<DefendableBuilding> OnHealthChanged;
    public event Action<DefendableBuilding> OnDestroyed;

    private GameObject activeMarkerInstance;

    private void Awake()
    {
        CurrentHealth = maxHealth;
        SetDestroyedStateVfxActive(false);
    }

    public void TakeDamage(float amount)
    {
        if (IsDestroyed || amount <= 0f)
            return;

        CurrentHealth = Mathf.Max(CurrentHealth - amount, 0f);
        OnHealthChanged?.Invoke(this);

        if (CurrentHealth <= 0f)
        {
            IsDestroyed = true;
            StopRoundMarkerVfx();
            SetDestroyedStateVfxActive(true);
            OnDestroyed?.Invoke(this);
        }
    }

    public void RestoreFullHealth()
    {
        CurrentHealth = maxHealth;
        IsDestroyed = false;
        SetDestroyedStateVfxActive(false);
        OnHealthChanged?.Invoke(this);
    }

    public IEnumerator WarmupAsync(int markerCount = 1, int budgetPerFrame = 1)
    {
        yield return RuntimeAudioPreloader.LoadAsync(destroySound);

        if (roundMarkerVfxPrefab != null)
        {
            yield return RuntimeVfxUtility.WarmupAsync(roundMarkerVfxPrefab, markerCount, budgetPerFrame);
        }
    }

    public void PlayRoundMarkerVfx()
    {
        if (roundMarkerVfxPrefab == null)
            return;

        StopRoundMarkerVfx();

        Vector3 spawnPosition = transform.position + roundMarkerOffset;
        Quaternion spawnRotation = useBuildingRotationForMarker ? transform.rotation : Quaternion.identity;

        activeMarkerInstance = RuntimePrefabPool.Spawn(roundMarkerVfxPrefab, spawnPosition, spawnRotation);

        if (activeMarkerInstance == null)
            return;

        BuildingMarkerPulse pulse = activeMarkerInstance.GetComponent<BuildingMarkerPulse>();

        if (pulse == null)
        {
            pulse = activeMarkerInstance.AddComponent<BuildingMarkerPulse>();
        }

        pulse.Configure(markerMinAlpha, markerMaxAlpha, markerPulseSpeed, markerUsesUnscaledTime);
        pulse.RestartParticles();
    }

    public void StopRoundMarkerVfx()
    {
        if (activeMarkerInstance == null)
            return;

        RuntimeVfxUtility.ReleaseOrDestroy(activeMarkerInstance, 0f);
        activeMarkerInstance = null;
    }

    private void RestartDestroyedVfxParticles(GameObject vfxInstance)
    {
        if (vfxInstance == null)
            return;

        RuntimeVfxUtility.RestartParticles(vfxInstance);
    }

    private void SetDestroyedStateVfxActive(bool isActive)
    {
        if (destroyedStateVfxObject == null)
            return;

        if (isActive)
        {
            if (!destroyedStateVfxObject.activeSelf)
            {
                destroyedStateVfxObject.SetActive(true);
                PlayDestroyedLoop();
            }

            RestartDestroyedVfxParticles(destroyedStateVfxObject);
            return;
        }

        if (destroyedStateVfxObject.activeSelf)
        {
            destroyedStateVfxObject.SetActive(false);
        }

        StopDestroyedLoop();
    }

    private void PlayDestroyedLoop()
    {
        if (audioSource == null || destroySound == null)
            return;

        audioSource.loop = true;
        audioSource.volume = destroySoundVolume;

        if (audioSource.clip != destroySound)
        {
            audioSource.clip = destroySound;
        }

        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    private void StopDestroyedLoop()
    {
        if (audioSource == null)
            return;

        if (audioSource.isPlaying)
        {
            audioSource.Stop();
        }

        if (audioSource.clip == destroySound)
        {
            audioSource.clip = null;
        }
    }

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        markerPulseSpeed = Mathf.Max(0.01f, markerPulseSpeed);
        destroySoundVolume = Mathf.Clamp01(destroySoundVolume);

        if (!Application.isPlaying)
        {
            CurrentHealth = maxHealth;
            IsDestroyed = false;
        }
    }

    private void OnDisable()
    {
        StopRoundMarkerVfx();
        SetDestroyedStateVfxActive(false);
    }

    private void OnDestroy()
    {
        StopRoundMarkerVfx();
        SetDestroyedStateVfxActive(false);
    }
}
