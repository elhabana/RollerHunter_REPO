using UnityEngine;

public class EnemyMeleeAttack : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private float damage = 10f;
    [SerializeField] private float attackRate = 1f;

    private PlayerHealth currentTarget;
    private float nextAttackTime;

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

        Debug.Log(gameObject.name + " ataca al jugador e inflige " + damage + " de dano");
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
