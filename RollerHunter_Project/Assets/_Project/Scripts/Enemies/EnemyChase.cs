using UnityEngine;
using UnityEngine.AI;

public class EnemyChase : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyDetection detectionRange;
    [SerializeField] private NavMeshAgent agent;

    [Header("Chase")]
    [SerializeField] private float updateRate = 0.2f;
    [SerializeField] private float stopDistance = 1.5f;

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 8f;

    private float nextUpdateTime;

    private void Reset()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void Awake()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (agent != null)
        {
            agent.updateRotation = false;
        }
    }

    private void Update()
    {
        if (detectionRange == null || agent == null || !agent.isOnNavMesh)
            return;

        PlayerHealth target = detectionRange.CurrentTarget;

        if (target == null || target.IsDead)
        {
            agent.ResetPath();
            return;
        }

        agent.stoppingDistance = stopDistance;
        RotateTowardsTarget(target.transform);

        if (Time.time < nextUpdateTime)
            return;

        nextUpdateTime = Time.time + updateRate;
        agent.SetDestination(target.transform.position);
    }

    private void RotateTowardsTarget(Transform target)
    {
        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }
}
