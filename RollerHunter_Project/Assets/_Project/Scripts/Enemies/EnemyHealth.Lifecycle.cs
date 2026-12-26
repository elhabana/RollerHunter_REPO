using UnityEngine;

public partial class EnemyHealth
{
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

    private void ResetRuntimeHealth()
    {
        maxHealth = Mathf.Max(1f, baseMaxHealth > 0f ? baseMaxHealth : maxHealth);
        appliedDifficultyHealthMultiplier = 1f;
        CurrentHealth = maxHealth;
        IsDead = false;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }
}
