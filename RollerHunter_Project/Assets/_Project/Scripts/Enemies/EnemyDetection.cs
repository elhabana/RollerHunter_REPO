using UnityEngine;

public class EnemyDetection : MonoBehaviour
{
    public PlayerHealth CurrentTarget { get; private set; }

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<PlayerHealth>(out var playerHealth))
        {
            CurrentTarget = playerHealth;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.TryGetComponent<PlayerHealth>(out var playerHealth) && playerHealth == CurrentTarget)
        {
            CurrentTarget = null;
        }
    }
}
