using UnityEngine;

public class BuildingMarkerPulse : MonoBehaviour
{
    [SerializeField] [Range(0f, 1f)] private float minAlpha = 0.2f;
    [SerializeField] [Range(0f, 1f)] private float maxAlpha = 0.85f;
    [SerializeField] private float pulseSpeed = 2f;
    [SerializeField] private bool unscaledTime;

    private ParticleSystem[] particleSystems;
    private Renderer[] renderers;
    private MaterialPropertyBlock propertyBlock;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        particleSystems = GetComponentsInChildren<ParticleSystem>(true);
        renderers = GetComponentsInChildren<Renderer>(true);
        propertyBlock = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        RestartParticles();
        ApplyAlpha(maxAlpha);
    }

    public void Configure(float newMinAlpha, float newMaxAlpha, float newPulseSpeed, bool useUnscaledTime)
    {
        minAlpha = Mathf.Clamp01(newMinAlpha);
        maxAlpha = Mathf.Clamp01(newMaxAlpha);
        pulseSpeed = Mathf.Max(0.01f, newPulseSpeed);
        unscaledTime = useUnscaledTime;

        if (maxAlpha < minAlpha)
        {
            (minAlpha, maxAlpha) = (maxAlpha, minAlpha);
        }
    }

    private void Update()
    {
        float time = unscaledTime ? Time.unscaledTime : Time.time;
        float pulse = Mathf.PingPong(time * pulseSpeed, 1f);
        float alpha = Mathf.Lerp(minAlpha, maxAlpha, pulse);
        ApplyAlpha(alpha);
    }

    public void RestartParticles()
    {
        if (particleSystems == null)
            return;

        for (int i = 0; i < particleSystems.Length; i++)
        {
            ParticleSystem particleSystem = particleSystems[i];
            particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particleSystem.Clear(true);
            particleSystem.Play(true);
        }
    }

    private void ApplyAlpha(float alpha)
    {
        ApplyParticleAlpha(alpha);
        ApplyRendererAlpha(alpha);
    }

    private void ApplyParticleAlpha(float alpha)
    {
        if (particleSystems == null)
            return;

        for (int i = 0; i < particleSystems.Length; i++)
        {
            ParticleSystem.MainModule main = particleSystems[i].main;
            ParticleSystem.MinMaxGradient color = main.startColor;
            Color baseColor = color.color;
            baseColor.a = alpha;
            main.startColor = baseColor;
        }
    }

    private void ApplyRendererAlpha(float alpha)
    {
        if (renderers == null)
            return;

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer targetRenderer = renderers[i];

            if (targetRenderer == null)
                continue;

            targetRenderer.GetPropertyBlock(propertyBlock);

            Material sharedMaterial = targetRenderer.sharedMaterial;

            if (sharedMaterial != null && sharedMaterial.HasProperty(BaseColorId))
            {
                Color baseColor = sharedMaterial.GetColor(BaseColorId);
                baseColor.a = alpha;
                propertyBlock.SetColor(BaseColorId, baseColor);
            }

            if (sharedMaterial != null && sharedMaterial.HasProperty(ColorId))
            {
                Color tintColor = sharedMaterial.GetColor(ColorId);
                tintColor.a = alpha;
                propertyBlock.SetColor(ColorId, tintColor);
            }

            targetRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
