using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    public struct DamageFeedbackData
    {
        public float DamageAmount;
        public Vector3 HitPoint;
        public Vector3 HitDirection;
        public Transform SourceTransform;
    }

    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private bool destroyOnDeath;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public bool IsDead { get; private set; }
    public bool DestroyOnDeath => destroyOnDeath;

    public event Action<float, float> OnHealthChanged;
    public event Action<DamageFeedbackData> OnDamaged;
    public event Action OnDied;

    private void Awake()
    {
        CurrentHealth = maxHealth;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void TakeDamage(float amount)
    {
        TakeDamage(amount, null);
    }

    public void TakeDamage(float amount, Transform sourceTransform)
    {
        if (IsDead || amount <= 0f)
            return;

        DamageFeedbackData feedbackData = BuildDamageFeedbackData(amount, sourceTransform);

        CurrentHealth = Mathf.Max(CurrentHealth - amount, 0f);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        OnDamaged?.Invoke(feedbackData);

        if (CurrentHealth <= 0f)
        {
            Die();
        }
    }

    private DamageFeedbackData BuildDamageFeedbackData(float amount, Transform sourceTransform)
    {
        Vector3 hitDirection = transform.forward;

        if (sourceTransform != null)
        {
            hitDirection = (transform.position - sourceTransform.position).normalized;
        }

        if (hitDirection.sqrMagnitude < 0.001f)
        {
            hitDirection = transform.forward;
        }

        Vector3 hitPoint = transform.position + Vector3.up;
        hitPoint += hitDirection.normalized * 0.35f;

        return new DamageFeedbackData
        {
            DamageAmount = amount,
            HitPoint = hitPoint,
            HitDirection = hitDirection.normalized,
            SourceTransform = sourceTransform
        };
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        CurrentHealth = Mathf.Min(CurrentHealth + amount, maxHealth);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void ApplyMaxHealthBonus(float bonus, bool healByBonus)
    {
        if (bonus <= 0f)
            return;

        maxHealth += bonus;

        if (healByBonus && !IsDead)
        {
            CurrentHealth = Mathf.Min(CurrentHealth + bonus, maxHealth);
        }
        else
        {
            CurrentHealth = Mathf.Min(CurrentHealth, maxHealth);
        }

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    private void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        OnDied?.Invoke();

        GameOverMenuController gameOverMenuController = GetComponent<GameOverMenuController>() ??
            GetComponentInParent<GameOverMenuController>() ??
            GetComponentInChildren<GameOverMenuController>(true);

        if (gameOverMenuController == null)
        {
            Transform root = transform.root;

            if (root != null)
            {
                gameOverMenuController = root.GetComponentInChildren<GameOverMenuController>(true);
            }
        }

        if (gameOverMenuController == null)
        {
            gameOverMenuController = FindFirstObjectByType<GameOverMenuController>(FindObjectsInactive.Include);
        }

        if (gameOverMenuController != null)
        {
            gameOverMenuController.ShowGameOverFromPlayerDeathEvent();
        }
    }

    public void DestroyPlayerObject()
    {
        GameObject targetObject = transform.root != null ? transform.root.gameObject : gameObject;

        if (targetObject != null)
        {
            targetObject.SetActive(false);
            Destroy(targetObject);
        }
    }
}
