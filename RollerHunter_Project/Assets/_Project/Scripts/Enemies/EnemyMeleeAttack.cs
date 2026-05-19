using System.Collections;
using UnityEngine;

public class EnemyMeleeAttack : MonoBehaviour, IPooledObjectLifecycle
{
    [Header("Attack")]
    [SerializeField] private float damage = 18f;
    [SerializeField] private float attackRate = 1f;
    [SerializeField] private float damageDelay = 0.35f;
    [SerializeField] private EnemyChase enemyChase;
    [SerializeField] private EnemyAnimationController animationController;

    private PlayerHealth currentPlayerTarget;
    private DefendableBuilding currentBuildingTarget;
    private float nextAttackTime;
    private float appliedDifficultyDamageMultiplier = 1f;
    private float appliedDifficultyAttackCooldownMultiplier = 1f;
    private float baseDamage;
    private float baseAttackRate;
    private Coroutine pendingAttack;

    private void Awake()
    {
        baseDamage = damage;
        baseAttackRate = attackRate;

        if (enemyChase == null)
        {
            enemyChase = GetComponentInParent<EnemyChase>();
        }

        if (animationController == null)
        {
            animationController = GetComponentInParent<EnemyAnimationController>();
        }
    }

    private void OnDisable()
    {
        if (pendingAttack == null)
            return;

        StopCoroutine(pendingAttack);
        pendingAttack = null;
    }

    public void OnSpawnedFromPool()
    {
        ResetRuntimeState();
    }

    public void OnReleasedToPool()
    {
        ResetRuntimeState();
    }

    private void Update()
    {
        IDamageable target = ResolveCurrentTarget();

        if (target == null)
            return;

        if (Time.time < nextAttackTime)
            return;

        if (animationController != null && !animationController.PlayAttack())
            return;

        float animationLockedAttackRate = animationController != null
            ? Mathf.Max(attackRate, animationController.AttackLockDuration)
            : attackRate;
        nextAttackTime = Time.time + animationLockedAttackRate;

        if (pendingAttack != null)
        {
            StopCoroutine(pendingAttack);
        }

        pendingAttack = StartCoroutine(ApplyDamageAfterDelay(target));
    }

    public void ApplyDifficultyMultipliers(float damageMultiplier, float attackCooldownMultiplier)
    {
        if (damageMultiplier > 0f)
        {
            float damageRatio = damageMultiplier / Mathf.Max(0.001f, appliedDifficultyDamageMultiplier);
            appliedDifficultyDamageMultiplier = damageMultiplier;
            damage *= damageRatio;
        }

        if (attackCooldownMultiplier > 0f)
        {
            float cooldownRatio = attackCooldownMultiplier / Mathf.Max(0.001f, appliedDifficultyAttackCooldownMultiplier);
            appliedDifficultyAttackCooldownMultiplier = attackCooldownMultiplier;
            attackRate = Mathf.Max(0.05f, attackRate * cooldownRatio);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            currentPlayerTarget = playerHealth;
            return;
        }

        DefendableBuilding assignedBuilding = enemyChase != null ? enemyChase.GetTargetBuilding() : null;
        DefendableBuilding building = other.GetComponentInParent<DefendableBuilding>();

        if (assignedBuilding != null && building == assignedBuilding)
        {
            currentBuildingTarget = building;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null && playerHealth == currentPlayerTarget)
        {
            currentPlayerTarget = null;
            return;
        }

        DefendableBuilding building = other.GetComponentInParent<DefendableBuilding>();

        if (building != null && building == currentBuildingTarget)
        {
            currentBuildingTarget = null;
        }
    }

    private IDamageable ResolveCurrentTarget()
    {
        if (currentPlayerTarget != null)
        {
            if (currentPlayerTarget.IsDead)
            {
                currentPlayerTarget = null;
            }
            else
            {
                return currentPlayerTarget;
            }
        }

        if (currentBuildingTarget != null)
        {
            if (currentBuildingTarget.IsDestroyed)
            {
                currentBuildingTarget = null;
            }
            else
            {
                return currentBuildingTarget;
            }
        }

        return null;
    }

    private IEnumerator ApplyDamageAfterDelay(IDamageable target)
    {
        if (damageDelay > 0f)
        {
            yield return new WaitForSeconds(damageDelay);
        }

        pendingAttack = null;

        if (target == null || ResolveCurrentTarget() != target)
            yield break;

        target.TakeDamage(damage);
    }

    private void ResetRuntimeState()
    {
        if (pendingAttack != null)
        {
            StopCoroutine(pendingAttack);
            pendingAttack = null;
        }

        currentPlayerTarget = null;
        currentBuildingTarget = null;
        nextAttackTime = 0f;
        appliedDifficultyDamageMultiplier = 1f;
        appliedDifficultyAttackCooldownMultiplier = 1f;
        damage = baseDamage > 0f ? baseDamage : damage;
        attackRate = baseAttackRate > 0f ? baseAttackRate : attackRate;
    }
}
