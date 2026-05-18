using System;
using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 30f;
    [SerializeField] private EnemyConfig enemyConfig;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public bool IsDead { get; private set; }

    public event Action<float, float> OnHealthChanged;
    public event Action OnDamaged;
    public event Action<EnemyHealth> OnEnemyDied;

    private float appliedDifficultyHealthMultiplier = 1f;

    private void Awake()
    {
        ApplyConfigIfAssigned();
        CurrentHealth = maxHealth;

        if (GetComponent<EnemyHealthBarUI>() == null)
        {
            gameObject.AddComponent<EnemyHealthBarUI>();
        }
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        CurrentHealth = Mathf.Max(CurrentHealth - amount, 0f);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        OnDamaged?.Invoke();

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
            Destroy(owningEnemyObject);
        }
    }

    private void OnValidate()
    {
        ApplyConfigIfAssigned();
    }

    private void ApplyConfigIfAssigned()
    {
        if (enemyConfig == null)
            return;

        maxHealth = enemyConfig.maxHealth;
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
}
