using System;
using UnityEngine;

public class DefendableBuilding : MonoBehaviour, IDamageable
{
    [Header("Identity")]
    [SerializeField] private string displayName;

    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;

    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? gameObject.name : displayName;
    public float MaxHealth => maxHealth;
    public float CurrentHealth { get; private set; }
    public bool IsDestroyed { get; private set; }

    public event Action<DefendableBuilding> OnHealthChanged;
    public event Action<DefendableBuilding> OnDestroyed;

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (IsDestroyed || amount <= 0f)
            return;

        Debug.Log($"[DefendableBuilding] '{DisplayName}' recibe {amount} de daño. Vida antes: {CurrentHealth}/{MaxHealth}", this);

        CurrentHealth = Mathf.Max(CurrentHealth - amount, 0f);
        OnHealthChanged?.Invoke(this);

        Debug.Log($"[DefendableBuilding] '{DisplayName}' vida actual: {CurrentHealth}/{MaxHealth}", this);

        if (CurrentHealth <= 0f)
        {
            IsDestroyed = true;
            Debug.Log($"[DefendableBuilding] '{DisplayName}' destruido.", this);
            OnDestroyed?.Invoke(this);
        }
    }

    public void RestoreFullHealth()
    {
        CurrentHealth = maxHealth;
        IsDestroyed = false;
        OnHealthChanged?.Invoke(this);
    }

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1f, maxHealth);

        if (!Application.isPlaying)
        {
            CurrentHealth = maxHealth;
            IsDestroyed = false;
        }
    }
}
