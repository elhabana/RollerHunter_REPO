using UnityEngine;

public class EnemyDetection : MonoBehaviour, IPooledObjectLifecycle
{
    public PlayerHealth CurrentTarget { get; private set; }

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
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            CurrentTarget = playerHealth;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null && playerHealth == CurrentTarget)
        {
            CurrentTarget = null;
        }
    }
}
