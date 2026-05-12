using UnityEngine;
using UnityEngine.AI;

public class EnemyChase : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyDetection detectionRange;
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private Rigidbody rb;
    [SerializeField] private EnemyConfig enemyConfig;
    [SerializeField] private DefendableBuilding targetBuilding;

    [Header("Chase")]
    [SerializeField] private float updateRate = 0.05f;
    [SerializeField] private float stopDistance = 1.5f;
    [SerializeField] private float navMeshRecoveryRadius = 1.5f;

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 8f;
    [SerializeField] private float destinationRefreshDistance = 0.35f;

    [Header("Roaming")]
    [SerializeField] private bool roamWhenIdle = true;
    [SerializeField] private float roamRadius = 12f;
    [SerializeField] private float roamArrivalDistance = 1f;
    [SerializeField] private Vector2 roamPauseRange = new Vector2(0.5f, 1.5f);

    [Header("Hit Recoil")]
    [SerializeField] private float hitRecoilDistance = 2f;
    [SerializeField] private float hitRetreatDuration = 0.6f;

    private float nextUpdateTime;
    private float nextRoamTime;
    private float retreatUntilTime;
    private Vector3 roamOrigin;
    private Vector3 retreatDestination;
    private Vector3 lastRequestedDestination;
    private bool hasRequestedDestination;

    private void Reset()
    {
        agent = GetComponent<NavMeshAgent>();
        rb = GetComponent<Rigidbody>();
    }

    private void Awake()
    {
        ApplyConfigIfAssigned();

        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (agent != null)
        {
            agent.updatePosition = true;
            agent.updateRotation = false;
        }

        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        roamOrigin = transform.position;
    }

    private void OnValidate()
    {
        ApplyConfigIfAssigned();
    }

    private void Update()
    {
        if (agent == null)
            return;

        if (!agent.isOnNavMesh && !TryRecoverToNavMesh())
            return;

        PlayerHealth target = detectionRange != null ? detectionRange.CurrentTarget : null;

        if (target != null && !target.IsDead)
        {
            UpdatePlayerChase(target.transform);
            return;
        }

        if (targetBuilding == null || targetBuilding.IsDestroyed)
        {
            UpdateRoaming();
            return;
        }

        UpdateBuildingChase(targetBuilding.transform);
    }

    private void UpdateRoaming()
    {
        if (!roamWhenIdle)
        {
            agent.ResetPath();
            return;
        }

        agent.stoppingDistance = 0f;

        if (agent.pathPending)
            return;

        if (HasReachedCurrentRoamDestination())
        {
            if (nextRoamTime <= 0f)
            {
                nextRoamTime = Time.time + Random.Range(roamPauseRange.x, roamPauseRange.y);
            }

            if (Time.time >= nextRoamTime)
            {
                TrySetNextRoamDestination();
            }

            return;
        }

        RotateTowardsVelocity();
    }

    private void UpdateRetreat(Transform target)
    {
        agent.stoppingDistance = 0f;

        Vector3 directionFromTarget = transform.position - target.position;
        directionFromTarget.y = 0f;

        if (agent.desiredVelocity.sqrMagnitude > 0.01f)
        {
            RotateTowardsDirection(agent.desiredVelocity.normalized);
        }
        else if (directionFromTarget.sqrMagnitude > 0.01f)
        {
            RotateTowardsDirection(directionFromTarget.normalized);
        }

        if (Time.time < nextUpdateTime)
            return;

        nextUpdateTime = Time.time + updateRate;
        RequestDestination(retreatDestination, true);
    }

    private bool TryRecoverToNavMesh()
    {
        if (!NavMesh.SamplePosition(transform.position, out NavMeshHit hit, navMeshRecoveryRadius, NavMesh.AllAreas))
            return false;

        bool warped = agent.Warp(hit.position);

        if (warped && rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        return warped;
    }

    private bool HasReachedCurrentRoamDestination()
    {
        if (!agent.hasPath)
            return true;

        return agent.remainingDistance <= roamArrivalDistance;
    }

    private void TrySetNextRoamDestination()
    {
        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector2 randomCircle = Random.insideUnitCircle * roamRadius;
            Vector3 candidate = roamOrigin + new Vector3(randomCircle.x, 0f, randomCircle.y);

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, roamRadius, NavMesh.AllAreas))
                continue;

            RequestDestination(hit.position, true);
            nextRoamTime = 0f;
            return;
        }

        nextRoamTime = Time.time + 0.5f;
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

    private void RotateTowardsVelocity()
    {
        Vector3 direction = agent.desiredVelocity;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
            return;

        RotateTowardsDirection(direction.normalized);
    }

    public void ApplyHitRecoil(Vector3 sourcePosition)
    {
        if (agent == null || !agent.isOnNavMesh || hitRecoilDistance <= 0f)
            return;

        Vector3 recoilDirection = transform.position - sourcePosition;
        recoilDirection.y = 0f;

        if (recoilDirection.sqrMagnitude < 0.001f)
            return;

        Vector3 targetPosition = transform.position + (recoilDirection.normalized * hitRecoilDistance);

        if (!NavMesh.SamplePosition(targetPosition, out NavMeshHit hit, hitRecoilDistance + 0.75f, NavMesh.AllAreas))
            return;

        retreatDestination = hit.position;
        retreatUntilTime = Time.time + hitRetreatDuration;
        nextUpdateTime = 0f;
        agent.ResetPath();
        agent.stoppingDistance = 0f;
        agent.SetDestination(retreatDestination);
    }

    public void SetTargetBuilding(DefendableBuilding building)
    {
        targetBuilding = building;
    }

    public DefendableBuilding GetTargetBuilding()
    {
        return targetBuilding;
    }

    private void UpdatePlayerChase(Transform target)
    {
        if (Time.time < retreatUntilTime)
        {
            UpdateRetreat(target);
            return;
        }

        agent.stoppingDistance = stopDistance;
        RotateTowardsMovementOrTarget(target);

        if (Time.time < nextUpdateTime)
            return;

        nextUpdateTime = Time.time + updateRate;
        RequestDestination(target.position, false);
    }

    private void UpdateBuildingChase(Transform target)
    {
        agent.stoppingDistance = stopDistance;
        RotateTowardsMovementOrTarget(target);

        if (Time.time < nextUpdateTime)
            return;

        nextUpdateTime = Time.time + updateRate;
        RequestDestination(target.position, false);
    }

    private void RotateTowardsMovementOrTarget(Transform target)
    {
        Vector3 desiredVelocity = agent.desiredVelocity;
        desiredVelocity.y = 0f;

        if (desiredVelocity.sqrMagnitude > 0.01f)
        {
            RotateTowardsDirection(desiredVelocity.normalized);
            return;
        }

        RotateTowardsTarget(target);
    }

    private void RequestDestination(Vector3 destination, bool force)
    {
        if (!force && hasRequestedDestination)
        {
            float sqrDistance = (destination - lastRequestedDestination).sqrMagnitude;

            if (sqrDistance < destinationRefreshDistance * destinationRefreshDistance)
                return;
        }

        agent.SetDestination(destination);
        lastRequestedDestination = destination;
        hasRequestedDestination = true;
    }

    private void RotateTowardsDirection(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.01f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    private void ApplyConfigIfAssigned()
    {
        if (enemyConfig == null)
            return;

        updateRate = enemyConfig.updateRate;
        stopDistance = enemyConfig.stopDistance;
        navMeshRecoveryRadius = enemyConfig.navMeshRecoveryRadius;
        rotationSpeed = enemyConfig.rotationSpeed;
        destinationRefreshDistance = enemyConfig.destinationRefreshDistance;
        roamWhenIdle = enemyConfig.roamWhenIdle;
        roamRadius = enemyConfig.roamRadius;
        roamArrivalDistance = enemyConfig.roamArrivalDistance;
        roamPauseRange = enemyConfig.roamPauseRange;
        hitRecoilDistance = enemyConfig.hitRecoilDistance;
        hitRetreatDuration = enemyConfig.hitRetreatDuration;
    }
}
