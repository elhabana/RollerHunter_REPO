using System.Collections;
using UnityEngine;

public class EnemyMeleeAttack : MonoBehaviour, IPooledObjectLifecycle
{
    [Header("Attack")]
    [SerializeField] private float damage = 18f;
    [SerializeField] private float attackRate = 1f;
    [SerializeField] private float damageDelay = 0.35f;
    [SerializeField] [Min(0.1f)] private float buildingAttackRange = 2.4f;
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
    private DefendableBuilding cachedBuildingForColliders;
    private Collider[] cachedBuildingColliders;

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

    public void CancelPendingAttack()
    {
        if (pendingAttack != null)
        {
            StopCoroutine(pendingAttack);
            pendingAttack = null;
        }

        nextAttackTime = 0f;
    }

    private void OnTriggerEnter(Collider other)
    {
        TrySetTriggerTarget(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TrySetTriggerTarget(other);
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

    private void TrySetTriggerTarget(Collider other)
    {
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            if (!playerHealth.IsDead)
            {
                currentPlayerTarget = playerHealth;
            }

            return;
        }

        DefendableBuilding assignedBuilding = enemyChase != null ? enemyChase.GetTargetBuilding() : null;
        DefendableBuilding building = other.GetComponentInParent<DefendableBuilding>();

        if (assignedBuilding != null && building == assignedBuilding)
        {
            currentBuildingTarget = building;
        }
    }

    private IDamageable ResolveCurrentTarget()
    {
        if (enemyChase != null && enemyChase.IsReturningToSpawn)
        {
            currentPlayerTarget = null;
            currentBuildingTarget = null;
            return null;
        }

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

        DefendableBuilding assignedBuilding = enemyChase != null ? enemyChase.GetTargetBuilding() : null;

        if (currentBuildingTarget != null)
        {
            if (currentBuildingTarget.IsDestroyed ||
                (enemyChase != null && currentBuildingTarget != assignedBuilding) ||
                !IsBuildingInAttackRange(currentBuildingTarget))
            {
                currentBuildingTarget = null;
            }
            else
            {
                return currentBuildingTarget;
            }
        }

        if (assignedBuilding != null &&
            !assignedBuilding.IsDestroyed &&
            IsBuildingInAttackRange(assignedBuilding))
        {
            currentBuildingTarget = assignedBuilding;
            return currentBuildingTarget;
        }

        return null;
    }

    private bool IsBuildingInAttackRange(DefendableBuilding building)
    {
        if (building == null)
            return false;

        RefreshBuildingColliderCache(building);

        Vector3 attackOrigin = transform.position;
        float sqrAttackRange = buildingAttackRange * buildingAttackRange;
        bool hasUsableCollider = false;

        if (cachedBuildingColliders != null)
        {
            for (int i = 0; i < cachedBuildingColliders.Length; i++)
            {
                Collider buildingCollider = cachedBuildingColliders[i];

                if (buildingCollider == null || !buildingCollider.enabled || !buildingCollider.gameObject.activeInHierarchy)
                    continue;

                hasUsableCollider = true;
                Vector3 closestPoint = GetSafeClosestPoint(buildingCollider, attackOrigin);
                Vector3 planarOffset = closestPoint - attackOrigin;
                planarOffset.y = 0f;

                if (planarOffset.sqrMagnitude <= sqrAttackRange)
                    return true;
            }
        }

        if (hasUsableCollider)
            return false;

        Vector3 fallbackOffset = building.transform.position - attackOrigin;
        fallbackOffset.y = 0f;
        return fallbackOffset.sqrMagnitude <= sqrAttackRange;
    }

    private Vector3 GetSafeClosestPoint(Collider targetCollider, Vector3 attackOrigin)
    {
        if (CanUsePreciseClosestPoint(targetCollider))
        {
            return targetCollider.ClosestPoint(attackOrigin);
        }

        return targetCollider.bounds.ClosestPoint(attackOrigin);
    }

    private bool CanUsePreciseClosestPoint(Collider targetCollider)
    {
        if (targetCollider is BoxCollider ||
            targetCollider is SphereCollider ||
            targetCollider is CapsuleCollider)
        {
            return true;
        }

        MeshCollider meshCollider = targetCollider as MeshCollider;
        return meshCollider != null && meshCollider.convex;
    }

    private void RefreshBuildingColliderCache(DefendableBuilding building)
    {
        if (building == cachedBuildingForColliders && cachedBuildingColliders != null)
            return;

        cachedBuildingForColliders = building;
        cachedBuildingColliders = building != null ? building.GetComponentsInChildren<Collider>() : null;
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
        cachedBuildingForColliders = null;
        cachedBuildingColliders = null;
        nextAttackTime = 0f;
        appliedDifficultyDamageMultiplier = 1f;
        appliedDifficultyAttackCooldownMultiplier = 1f;
        damage = baseDamage > 0f ? baseDamage : damage;
        attackRate = baseAttackRate > 0f ? baseAttackRate : attackRate;
    }

    private void OnValidate()
    {
        damage = Mathf.Max(0f, damage);
        attackRate = Mathf.Max(0.05f, attackRate);
        damageDelay = Mathf.Max(0f, damageDelay);
        buildingAttackRange = Mathf.Max(0.1f, buildingAttackRange);
    }
}
