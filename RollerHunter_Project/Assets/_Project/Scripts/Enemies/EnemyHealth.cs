using System;
using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 30f;

    private float currentHealth;
    private bool isDead;

    public event Action<EnemyHealth> OnEnemyDied;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (isDead)
            return;

        currentHealth -= amount;

        Debug.Log(gameObject.name + " recibe " + amount + " de daño. Vida restante: " + currentHealth);

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log(gameObject.name + " ha muerto");
        OnEnemyDied?.Invoke(this);

        Destroy(gameObject);
    }
}
