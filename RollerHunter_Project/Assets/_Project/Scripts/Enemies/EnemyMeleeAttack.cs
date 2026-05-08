using UnityEngine;

public class EnemyMeleeAttack : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private float damage = 10f;
    [SerializeField] private float attackRate = 1f;
    [SerializeField] private EnemyChase enemyChase;

    private PlayerHealth currentTarget;
    private float nextAttackTime;

    private void Awake()
    {
        if (enemyChase == null)
        {
            enemyChase = GetComponentInParent<EnemyChase>();
        }
    }

    private void Update()
    {
        if (currentTarget == null)
            return;

        if (currentTarget.IsDead)
        {
            currentTarget = null;
            return;
        }

        if (Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + attackRate;
        currentTarget.TakeDamage(damage, transform);

        if (enemyChase != null)
        {
            enemyChase.ApplyHitRecoil(currentTarget.transform.position);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<PlayerHealth>(out var playerHealth))
        {
            currentTarget = playerHealth;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.TryGetComponent<PlayerHealth>(out var playerHealth) && playerHealth == currentTarget)
        {
            currentTarget = null;
        }
    }
}
