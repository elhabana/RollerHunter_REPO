using System;
using UnityEngine;
using UnityEngine.AI;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 30f;
    [SerializeField] private float deathDestroyDelay = 4.8f;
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
            DisableGameplayBeforeDestroy(owningEnemyObject);
            Destroy(owningEnemyObject, deathDestroyDelay);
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
}
