using System.Collections;
using UnityEngine;

public class PlayerDash : MonoBehaviour
{
    private Rigidbody rb;

    public float boostSpeed = 35f;
    public float boostDuration = 0.3f;
    public float boostCooldown = 1f;

    [Header("Feedback")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip dashClip;
    [SerializeField] [Range(0f, 1f)] private float dashVolume = 0.9f;
    [SerializeField] private GameObject dashVfxPrefab;
    [SerializeField] private float dashVfxLifetime = 1.5f;
    [SerializeField] private Vector3 dashVfxOffset = new Vector3(0f, 0.02f, 0.65f);
    [SerializeField] private CameraController cameraController;
    [SerializeField] private float dashInitialImpulse = 4.5f;

    private bool canBoost = true;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        ConfigureAudioSource();
        PreloadDashClip();
    }

    private void OnValidate()
    {
        boostSpeed = Mathf.Max(0f, boostSpeed);
        boostDuration = Mathf.Max(0.01f, boostDuration);
        boostCooldown = Mathf.Max(0.05f, boostCooldown);
        dashVolume = Mathf.Clamp01(dashVolume);
        dashVfxLifetime = Mathf.Max(0f, dashVfxLifetime);
        dashInitialImpulse = Mathf.Max(0f, dashInitialImpulse);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.LeftShift) && CanStartBoost())
        {
            StartCoroutine(Boost());
        }
    }

    public void ApplyDashUpgrade(float speedMultiplier, float cooldownMultiplier, float durationMultiplier)
    {
        if (speedMultiplier > 0f)
        {
            boostSpeed *= speedMultiplier;
        }

        if (cooldownMultiplier > 0f)
        {
            boostCooldown = Mathf.Max(0.05f, boostCooldown * cooldownMultiplier);
        }

        if (durationMultiplier > 0f)
        {
            boostDuration = Mathf.Max(0.05f, boostDuration * durationMultiplier);
        }
    }

    IEnumerator Boost()
    {
        if (rb == null)
        {
            canBoost = true;
            yield break;
        }

        canBoost = false;
        PlayDashFeedback();

        Vector3 direccion = transform.forward;
        direccion.y = 0;
        direccion.Normalize();

        if (dashInitialImpulse > 0f)
        {
            rb.AddForce(direccion * dashInitialImpulse, ForceMode.Impulse);
        }

        float tiempo = 0f;
        WaitForFixedUpdate waitForFixedUpdate = new WaitForFixedUpdate();

        while (tiempo < boostDuration)
        {
            yield return waitForFixedUpdate;

            if (rb == null)
            {
                canBoost = true;
                yield break;
            }

            if (Time.timeScale <= 0f)
                continue;

            rb.AddForce(direccion * boostSpeed, ForceMode.Acceleration);

            tiempo += Time.fixedDeltaTime;
        }

        yield return new WaitForSeconds(boostCooldown);

        canBoost = true;
    }

    private bool CanStartBoost()
    {
        if (!canBoost || Time.timeScale <= 0f)
            return false;

        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }

        return rb != null;
    }

    private void PlayDashFeedback()
    {
        PlayDashClip();
        SpawnDashVfx();
        TriggerDashFovPulse();
    }

    private void PlayDashClip()
    {
        if (dashClip == null || dashVolume <= 0f)
            return;

        ConfigureAudioSource();

        if (audioSource != null)
        {
            audioSource.PlayOneShot(dashClip, dashVolume);
        }
    }

    private void SpawnDashVfx()
    {
        if (dashVfxPrefab == null)
            return;

        Vector3 spawnPosition = transform.TransformPoint(dashVfxOffset);
        Vector3 forward = transform.forward;
        forward.y = 0f;

        Quaternion spawnRotation = forward.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(forward.normalized, Vector3.up)
            : transform.rotation;

        GameObject instance = RuntimePrefabPool.Spawn(dashVfxPrefab, spawnPosition, spawnRotation);

        if (instance == null)
            return;

        RuntimeVfxUtility.RestartParticles(instance, true);
        RuntimeVfxUtility.ReleaseOrDestroy(instance, dashVfxLifetime);
    }

    private void ConfigureAudioSource()
    {
        if (dashClip == null)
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

    private void PreloadDashClip()
    {
        if (dashClip == null || dashClip.loadType == AudioClipLoadType.Streaming)
            return;

        if (dashClip.loadState == AudioDataLoadState.Unloaded)
        {
            dashClip.LoadAudioData();
        }
    }

    private void TriggerDashFovPulse()
    {
        if (cameraController == null)
        {
            cameraController = GameplayReferenceCache.GetCameraController();
        }

        if (cameraController != null)
        {
            cameraController.TriggerDashFovPulse();
        }
    }
}
