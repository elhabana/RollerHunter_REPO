using UnityEngine;

public class EnemyDetection : MonoBehaviour, IPooledObjectLifecycle
{
    public PlayerHealth CurrentTarget { get; private set; }

    public void ClearCurrentTarget()
    {
        CurrentTarget = null;
    }

    public void OnSpawnedFromPool()
    {
        CurrentTarget = null;
    }

    public void OnReleasedToPool()
    {
        CurrentTarget = null;
    }

    private void OnTriggerEnter(Collider other)
    {
        TrySetCurrentTarget(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TrySetCurrentTarget(other);
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null && playerHealth == CurrentTarget)
        {
            CurrentTarget = null;
        }
    }

    private void TrySetCurrentTarget(Collider other)
    {
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null && !playerHealth.IsDead)
        {
            CurrentTarget = playerHealth;
        }
    }
}
