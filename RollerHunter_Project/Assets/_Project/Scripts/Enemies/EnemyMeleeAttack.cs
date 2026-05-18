using UnityEngine;

public class EnemyMeleeAttack : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private float damage = 18f;
    [SerializeField] private float attackRate = 1f;
    [SerializeField] private EnemyChase enemyChase;

    private PlayerHealth currentPlayerTarget;
    private DefendableBuilding currentBuildingTarget;
    private float nextAttackTime;
    private float appliedDifficultyDamageMultiplier = 1f;
    private float appliedDifficultyAttackCooldownMultiplier = 1f;

    private void Awake()
    {
        if (enemyChase == null)
        {
            enemyChase = GetComponentInParent<EnemyChase>();
        }
    }

    private void Update()
    {
        IDamageable target = ResolveCurrentTarget();

        if (target == null)
            return;

        if (Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + attackRate;
        target.TakeDamage(damage);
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
}
