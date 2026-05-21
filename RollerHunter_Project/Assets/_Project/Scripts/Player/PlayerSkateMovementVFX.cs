using UnityEngine;

public class PlayerSkateMovementVFX : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    [Header("References")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Transform vfxPoint;
    [SerializeField] private ParticleSystem loopVfxPrefab;

    [Header("Activation")]
    [SerializeField] private float startSpeedThreshold = 1.5f;
    [SerializeField] private float stopSpeedThreshold = 0.75f;
    [SerializeField] private float maxIntensitySpeed = 24f;
    [SerializeField] private float minActiveIntensity = 0.25f;
    [SerializeField] private float maxEmissionMultiplier = 1.8f;
    [SerializeField] private bool requireGrounded = true;
    [SerializeField] private float fadeSpeed = 6f;

    private ParticleSystem loopVfxInstance;
    private ParticleSystemRenderer loopVfxRenderer;
    private MaterialPropertyBlock propertyBlock;
    private float defaultEmissionRate;
    private float currentIntensity;
    private float targetIntensity;

    private void Awake()
    {
        if (playerMovement == null)
        {
            playerMovement = GetComponent<PlayerMovement>();
        }

        NormalizeThresholds();
        CreateLoopInstanceIfNeeded();
    }

    private void OnValidate()
    {
        NormalizeThresholds();
    }

    private void LateUpdate()
    {
        if (playerMovement == null)
            return;

        CreateLoopInstanceIfNeeded();
        SyncVfxTransform();

        targetIntensity = ShouldActivate() ? ResolveSpeedIntensity() : 0f;
        currentIntensity = Mathf.MoveTowards(
            currentIntensity,
            targetIntensity,
            fadeSpeed * Time.deltaTime
        );

        ApplyIntensity(currentIntensity);
    }

    private bool ShouldActivate()
    {
        if (playerMovement.IsAimingMovementActive)
            return false;

        if (requireGrounded && !playerMovement.IsGrounded)
            return false;

        float currentSpeed = playerMovement.CurrentPlanarSpeed;

        if (targetIntensity > 0.5f)
            return currentSpeed >= stopSpeedThreshold && playerMovement.HasMoveInput;

        return currentSpeed >= startSpeedThreshold && playerMovement.HasMoveInput;
    }

    private void CreateLoopInstanceIfNeeded()
    {
        if (loopVfxInstance != null || loopVfxPrefab == null || vfxPoint == null)
            return;

        loopVfxInstance = Instantiate(loopVfxPrefab, vfxPoint.position, vfxPoint.rotation, vfxPoint);
        loopVfxRenderer = loopVfxInstance.GetComponent<ParticleSystemRenderer>();
        propertyBlock = new MaterialPropertyBlock();
        defaultEmissionRate = loopVfxInstance.emission.rateOverTimeMultiplier;

        loopVfxInstance.Play(true);
        ApplyIntensity(0f);
    }

    private void SyncVfxTransform()
    {
        if (loopVfxInstance == null || vfxPoint == null)
            return;

        Transform particleTransform = loopVfxInstance.transform;
        particleTransform.position = vfxPoint.position;
        particleTransform.rotation = vfxPoint.rotation;
    }

    private void ApplyIntensity(float intensity)
    {
        if (loopVfxInstance == null)
            return;

        ParticleSystem.EmissionModule emissionModule = loopVfxInstance.emission;
        float emissionIntensity = Mathf.Lerp(0f, maxEmissionMultiplier, intensity);
        emissionModule.rateOverTimeMultiplier = defaultEmissionRate * emissionIntensity;

        if (loopVfxRenderer == null)
            return;

        loopVfxRenderer.GetPropertyBlock(propertyBlock);

        if (HasColorProperty(loopVfxRenderer.sharedMaterial, BaseColorId))
        {
            Color baseColor = loopVfxRenderer.sharedMaterial.GetColor(BaseColorId);
            baseColor.a *= intensity;
            propertyBlock.SetColor(BaseColorId, baseColor);
        }

        if (HasColorProperty(loopVfxRenderer.sharedMaterial, ColorId))
        {
            Color tintColor = loopVfxRenderer.sharedMaterial.GetColor(ColorId);
            tintColor.a *= intensity;
            propertyBlock.SetColor(ColorId, tintColor);
        }

        loopVfxRenderer.SetPropertyBlock(propertyBlock);
    }

    private bool HasColorProperty(Material material, int propertyId)
    {
        return material != null && material.HasProperty(propertyId);
    }

    private float ResolveSpeedIntensity()
    {
        if (playerMovement == null)
            return 0f;

        float maxSpeed = Mathf.Max(startSpeedThreshold + 0.01f, maxIntensitySpeed);
        float speedRatio = Mathf.InverseLerp(startSpeedThreshold, maxSpeed, playerMovement.CurrentPlanarSpeed);
        return Mathf.Lerp(minActiveIntensity, 1f, speedRatio);
    }

    private void NormalizeThresholds()
    {
        startSpeedThreshold = Mathf.Max(0.01f, startSpeedThreshold);
        stopSpeedThreshold = Mathf.Clamp(stopSpeedThreshold, 0.01f, startSpeedThreshold);
        maxIntensitySpeed = Mathf.Max(startSpeedThreshold + 0.01f, maxIntensitySpeed);
        minActiveIntensity = Mathf.Clamp01(minActiveIntensity);
        maxEmissionMultiplier = Mathf.Max(0f, maxEmissionMultiplier);
        fadeSpeed = Mathf.Max(0.01f, fadeSpeed);
    }
}
