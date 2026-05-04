using UnityEngine;

public class WeaponShooter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private PlayerMovement playerMovement;

    [Header("Shooting")]
    [SerializeField] private float damage = 10f;
    [SerializeField] private float fireRate = 0.3f;
    [SerializeField] private float shootDistance = 100f;
    [SerializeField] private LayerMask hitLayers;

    [Header("Auto Aim")]
    [SerializeField] private float autoAimRadius = 20f;
    [SerializeField] private float autoAimMaxDistance = 40f;
    [SerializeField] private LayerMask enemyLayers;

    private float nextFireTime;
    private Transform currentAimTarget;

    private void Update()
    {
        HandleAimTarget();
    }

    public void TryShoot()
    {
        if (Time.time < nextFireTime)
            return;

        nextFireTime = Time.time + fireRate;
        Shoot();
    }

    public bool IsAiming()
    {
        return Input.GetMouseButton(1);
    }

    private void HandleAimTarget()
    {
        if (!IsAiming())
        {
            currentAimTarget = null;
            return;
        }

        currentAimTarget = FindBestAimTarget();

        if (currentAimTarget == null)
            return;

        Vector3 lookDirection = currentAimTarget.position - playerMovement.transform.position;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.01f)
        {
            playerMovement.OverrideRotationFromAim(lookDirection.normalized, Time.deltaTime + 0.05f);
        }
    }

    private void Shoot()
    {
        Ray ray;

        if (IsAiming() && currentAimTarget != null)
        {
            Vector3 aimPoint = currentAimTarget.position;
            Vector3 direction = (aimPoint - playerCamera.transform.position).normalized;
            ray = new Ray(playerCamera.transform.position, direction);
        }
        else
        {
            ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        }

        if (Physics.Raycast(ray, out RaycastHit hit, shootDistance, hitLayers))
        {
            if (hit.collider.TryGetComponent<IDamageable>(out var damageable))
            {
                damageable.TakeDamage(damage);
            }

            Debug.DrawRay(ray.origin, ray.direction * hit.distance, Color.red, 1f);
            Debug.Log("He golpeado: " + hit.collider.name);
        }
        else
        {
            Debug.DrawRay(ray.origin, ray.direction * shootDistance, Color.green, 1f);
            Debug.Log("No he golpeado nada");
        }
    }

    private Transform FindBestAimTarget()
    {
        Collider[] hits = Physics.OverlapSphere(
            playerMovement.transform.position,
            autoAimRadius,
            enemyLayers,
            QueryTriggerInteraction.Ignore
        );

        Transform bestTarget = null;
        float bestScore = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            Transform target = hits[i].transform;

            Vector3 viewportPoint = playerCamera.WorldToViewportPoint(target.position);

            if (viewportPoint.z <= 0f)
                continue;

            if (viewportPoint.x < 0f || viewportPoint.x > 1f || viewportPoint.y < 0f || viewportPoint.y > 1f)
                continue;

            float distanceToCamera = Vector3.Distance(playerCamera.transform.position, target.position);

            if (distanceToCamera > autoAimMaxDistance)
                continue;

            Vector2 screenCenter = new Vector2(0.5f, 0.5f);
            Vector2 targetPoint = new Vector2(viewportPoint.x, viewportPoint.y);
            float centerOffset = Vector2.Distance(screenCenter, targetPoint);

            if (centerOffset < bestScore)
            {
                bestScore = centerOffset;
                bestTarget = target;
            }
        }

        return bestTarget;
    }
}
