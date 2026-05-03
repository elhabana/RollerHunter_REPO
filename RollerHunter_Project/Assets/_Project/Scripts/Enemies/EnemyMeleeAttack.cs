using UnityEngine;

public class EnemyMeleeAttack : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private float damage = 10f;
    [SerializeField] private float attackRate = 1f;

    private IDamageable currentTarget;
    private float nextAttackTime;

    private void Update()
    {
        if (currentTarget == null)
            return;

        if (Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + attackRate;
        currentTarget.TakeDamage(damage);

        Debug.Log(gameObject.name + " ataca e inflige " + damage + " de daño");
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<IDamageable>(out var damageable))
        {
            currentTarget = damageable;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.TryGetComponent<IDamageable>(out var damageable) && damageable == currentTarget)
        {
            currentTarget = null;
        }
    }
}
