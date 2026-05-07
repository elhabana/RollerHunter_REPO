using System;
using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 30f;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public bool IsDead { get; private set; }

    public event Action<float, float> OnHealthChanged;
    public event Action OnDamaged;
    public event Action<EnemyHealth> OnEnemyDied;

    private void Awake()
    {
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

        Debug.Log(gameObject.name + " recibe " + amount + " de dano. Vida restante: " + CurrentHealth);

        if (CurrentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        Debug.Log(gameObject.name + " ha muerto");
        OnEnemyDied?.Invoke(this);
        Destroy(gameObject);
    }
}
