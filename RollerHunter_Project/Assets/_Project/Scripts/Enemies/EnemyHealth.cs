using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

public class EnemyHealth : MonoBehaviour, IDamageable, IPooledObjectLifecycle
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

    private void Awake()
    {
        ApplyConfigIfAssigned();
        NormalizeSettings();
        baseMaxHealth = maxHealth;
        ResetRuntimeHealth();
        ApplyRuntimeRenderingOptimizations(ResolveOwningEnemyObject());

        if (GetComponent<EnemyHealthBarUI>() == null)
        {
            gameObject.AddComponent<EnemyHealthBarUI>();
        }
    }

    public void OnSpawnedFromPool()
    {
        ApplyConfigIfAssigned();
        NormalizeSettings();

        if (enemyConfig != null || baseMaxHealth <= 0f)
        {
            baseMaxHealth = maxHealth;
        }

        ResetRuntimeHealth();
        EnableGameplayComponents(ResolveOwningEnemyObject());
        ApplyRuntimeRenderingOptimizations(ResolveOwningEnemyObject());
    }

    public void OnReleasedToPool()
    {
        ResetRuntimeHealth();
    }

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

    private void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        OnEnemyDied?.Invoke(this);
        GameObject owningEnemyObject = ResolveOwningEnemyObject();

        if (owningEnemyObject != null)
        {
            DisableGameplayBeforeDestroy(owningEnemyObject);

            PooledInstance pooledInstance = owningEnemyObject.GetComponent<PooledInstance>();
            if (pooledInstance != null)
            {
                pooledInstance.ScheduleRelease(Mathf.Min(deathDestroyDelay, MaxRuntimeDeathReleaseDelay));
            }
            else
            {
                Destroy(owningEnemyObject, Mathf.Min(deathDestroyDelay, MaxRuntimeDeathReleaseDelay));
            }
        }
    }

    private void OnValidate()
    {
        ApplyConfigIfAssigned();
        NormalizeSettings();
    }

    private void ApplyConfigIfAssigned()
    {
        if (enemyConfig == null)
            return;

        maxHealth = enemyConfig.maxHealth;
    }

    private void NormalizeSettings()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        deathDestroyDelay = Mathf.Clamp(deathDestroyDelay, 0f, MaxRuntimeDeathReleaseDelay);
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

    private void ResetRuntimeHealth()
    {
        maxHealth = Mathf.Max(1f, baseMaxHealth > 0f ? baseMaxHealth : maxHealth);
        appliedDifficultyHealthMultiplier = 1f;
        CurrentHealth = maxHealth;
        IsDead = false;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    private GameObject ResolveOwningEnemyObject()
    {
        EnemyChase enemyChase = GetComponent<EnemyChase>() ??
            GetComponentInParent<EnemyChase>() ??
            GetComponentInChildren<EnemyChase>(true);

        if (enemyChase != null)
        {
            Transform chaseRoot = enemyChase.transform.root;
            return chaseRoot != null ? chaseRoot.gameObject : enemyChase.gameObject;
        }

        Transform currentRoot = transform.root;
        return currentRoot != null ? currentRoot.gameObject : gameObject;
    }

    private void DisableGameplayBeforeDestroy(GameObject owningEnemyObject)
    {
        EnemyChase[] chases = owningEnemyObject.GetComponentsInChildren<EnemyChase>();
        for (int i = 0; i < chases.Length; i++)
        {
            chases[i].enabled = false;
        }

        EnemyMeleeAttack[] attacks = owningEnemyObject.GetComponentsInChildren<EnemyMeleeAttack>();
        for (int i = 0; i < attacks.Length; i++)
        {
            attacks[i].enabled = false;
        }

        EnemyDetection[] detections = owningEnemyObject.GetComponentsInChildren<EnemyDetection>();
        for (int i = 0; i < detections.Length; i++)
        {
            detections[i].enabled = false;
        }

        NavMeshAgent[] agents = owningEnemyObject.GetComponentsInChildren<NavMeshAgent>();
        for (int i = 0; i < agents.Length; i++)
        {
            agents[i].enabled = false;
        }

        Collider[] colliders = owningEnemyObject.GetComponentsInChildren<Collider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].enabled = false;
        }
    }

    private void EnableGameplayComponents(GameObject owningEnemyObject)
    {
        if (owningEnemyObject == null)
            return;

        Collider[] colliders = owningEnemyObject.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].enabled = true;
        }

        NavMeshAgent[] agents = owningEnemyObject.GetComponentsInChildren<NavMeshAgent>(true);
        for (int i = 0; i < agents.Length; i++)
        {
            agents[i].enabled = true;

            if (agents[i].isOnNavMesh)
            {
                agents[i].ResetPath();
            }
        }

        EnemyDetection[] detections = owningEnemyObject.GetComponentsInChildren<EnemyDetection>(true);
        for (int i = 0; i < detections.Length; i++)
        {
            detections[i].enabled = true;
        }

        EnemyMeleeAttack[] attacks = owningEnemyObject.GetComponentsInChildren<EnemyMeleeAttack>(true);
        for (int i = 0; i < attacks.Length; i++)
        {
            attacks[i].enabled = true;
        }

        EnemyChase[] chases = owningEnemyObject.GetComponentsInChildren<EnemyChase>(true);
        for (int i = 0; i < chases.Length; i++)
        {
            chases[i].enabled = true;
        }
    }

    private void ApplyRuntimeRenderingOptimizations(GameObject owningEnemyObject)
    {
        if (owningEnemyObject == null || appliedRuntimeRenderingOptimizations)
            return;

        if (disableRuntimeShadows)
        {
            Renderer[] renderers = owningEnemyObject.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        if (cullOffscreenAnimators)
        {
            Animator[] animators = owningEnemyObject.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                animators[i].cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            }
        }

        appliedRuntimeRenderingOptimizations = true;
    }
}
