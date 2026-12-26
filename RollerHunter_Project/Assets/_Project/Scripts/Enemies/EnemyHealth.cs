using System;
using UnityEngine;

public partial class EnemyHealth : MonoBehaviour, IDamageable, IPooledObjectLifecycle
{
    private const float MaxRuntimeDeathReleaseDelay = 2f;

    public struct DamageFeedbackData
    {
        public float Amount;
        public Vector3 HitPoint;
        public Vector3 HitDirection;
        public Vector3 SourcePosition;
        public bool WasFatal;
    }

    [Header("Health")]
    [SerializeField] private float maxHealth = 30f;
    [SerializeField] private float deathDestroyDelay = 2f;
    [SerializeField] private EnemyConfig enemyConfig;

    [Header("Runtime Optimization")]
    [SerializeField] private bool disableRuntimeShadows = true;
    [SerializeField] private bool cullOffscreenAnimators = true;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public bool IsDead { get; private set; }

    public event Action<float, float> OnHealthChanged;
    public event Action OnDamaged;
    public event Action<DamageFeedbackData> OnDamageFeedback;
    public event Action<EnemyHealth> OnEnemyDied;

    private float baseMaxHealth;
    private float appliedDifficultyHealthMultiplier = 1f;
    private bool appliedRuntimeRenderingOptimizations;

    public void TakeDamage(float amount)
    {
        Vector3 fallbackDirection = transform.forward;
        Vector3 fallbackPoint = transform.position + (Vector3.up * 1f);
        TakeDamage(amount, fallbackPoint, fallbackDirection, fallbackPoint - fallbackDirection);
    }

    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitDirection, Vector3 sourcePosition)
    {
        if (IsDead || amount <= 0f)
            return;

        CurrentHealth = Mathf.Max(CurrentHealth - amount, 0f);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        OnDamaged?.Invoke();

        DamageFeedbackData feedbackData = BuildDamageFeedbackData(amount, hitPoint, hitDirection, sourcePosition);
        OnDamageFeedback?.Invoke(feedbackData);

        if (CurrentHealth <= 0f)
        {
            Die();
        }
    }

    public void ApplyMaxHealthMultiplier(float multiplier)
    {
        if (multiplier <= 0f)
            return;

        maxHealth *= multiplier;
        CurrentHealth = Mathf.Min(CurrentHealth, maxHealth);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void ApplyDifficultyHealthMultiplier(float totalMultiplier)
    {
        if (totalMultiplier <= 0f)
            return;

        float ratio = totalMultiplier / Mathf.Max(0.001f, appliedDifficultyHealthMultiplier);
        appliedDifficultyHealthMultiplier = totalMultiplier;
        ApplyMaxHealthMultiplier(ratio);
    }

    private DamageFeedbackData BuildDamageFeedbackData(float amount, Vector3 hitPoint, Vector3 hitDirection, Vector3 sourcePosition)
    {
        Vector3 normalizedDirection = hitDirection.sqrMagnitude > 0.001f
            ? hitDirection.normalized
            : transform.forward;

        if (normalizedDirection.sqrMagnitude < 0.001f)
        {
            normalizedDirection = Vector3.forward;
        }

        return new DamageFeedbackData
        {
            Amount = amount,
            HitPoint = hitPoint,
            HitDirection = normalizedDirection,
            SourcePosition = sourcePosition,
            WasFatal = CurrentHealth <= 0f
        };
    }
}
