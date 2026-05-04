using UnityEngine;

public class WeaponShooter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private PlayerMovement playerMovement;

    [Header("Shooting")]
    [SerializeField] private float damage = 20f;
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

    private bool IsAiming()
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

        if (currentAimTarget == null || !IsTargetStillValid(currentAimTarget))
        {
            currentAimTarget = FindBestAimTarget();
        }

        if (currentAimTarget == null)
            return;

        Vector3 lookDirection = GetAimPoint(currentAimTarget) - playerMovement.transform.position;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.01f)
        {
            playerMovement.OverrideRotationFromAim(lookDirection.normalized, Time.deltaTime + 0.05f);
        }
    }

    private void Shoot()
{
    if (IsAiming() && currentAimTarget != null && IsTargetStillValid(currentAimTarget))
    {
        Vector3 aimPoint = GetAimPoint(currentAimTarget);
        Vector3 direction = (aimPoint - playerCamera.transform.position).normalized;
        float distanceToAimPoint = Vector3.Distance(playerCamera.transform.position, aimPoint);

        if (Physics.Raycast(
            playerCamera.transform.position,
            direction,
            out RaycastHit hit,
            distanceToAimPoint,
            hitLayers,
            QueryTriggerInteraction.Ignore))
        {
            IDamageable damageable = hit.collider.GetComponent<IDamageable>();

            if (damageable == null)
            {
                damageable = hit.collider.GetComponentInParent<IDamageable>();
            }

            if (damageable != null)
            {
                damageable.TakeDamage(damage);
                Debug.Log("Daño aplicado a: " + ((MonoBehaviour)damageable).gameObject.name);
            }
            else
            {
                Debug.Log("Bloqueado por: " + hit.collider.name);
            }

            Debug.DrawRay(playerCamera.transform.position, direction * hit.distance, Color.red, 1f);
        }
        else
        {
            IDamageable targetDamageable = currentAimTarget.GetComponent<IDamageable>();

            if (targetDamageable == null)
            {
                targetDamageable = currentAimTarget.GetComponentInParent<IDamageable>();
            }

            if (targetDamageable != null)
            {
                targetDamageable.TakeDamage(damage);
                Debug.Log("Daño directo al objetivo fijado: " + ((MonoBehaviour)targetDamageable).gameObject.name);
            }

            Debug.DrawRay(playerCamera.transform.position, direction * distanceToAimPoint, Color.yellow, 1f);
        }

        return;
    }

    Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

    if (Physics.Raycast(ray, out RaycastHit normalHit, shootDistance, hitLayers, QueryTriggerInteraction.Ignore))
    {
        IDamageable damageable = normalHit.collider.GetComponent<IDamageable>();

        if (damageable == null)
        {
            damageable = normalHit.collider.GetComponentInParent<IDamageable>();
        }

        if (damageable != null)
        {
            damageable.TakeDamage(damage);
            Debug.Log("Daño aplicado a: " + ((MonoBehaviour)damageable).gameObject.name);
        }
        else
        {
            Debug.Log("He golpeado: " + normalHit.collider.name);
        }

        Debug.DrawRay(ray.origin, ray.direction * normalHit.distance, Color.green, 1f);
    }
    else
    {
        Debug.DrawRay(ray.origin, ray.direction * shootDistance, Color.white, 1f);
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
            Transform rootTarget = hits[i].transform.root;
            Vector3 aimPoint = GetAimPoint(rootTarget);
            Vector3 viewportPoint = playerCamera.WorldToViewportPoint(aimPoint);

            if (viewportPoint.z <= 0f)
                continue;

            if (viewportPoint.x < 0f || viewportPoint.x > 1f || viewportPoint.y < 0f || viewportPoint.y > 1f)
                continue;

            float distanceToCamera = Vector3.Distance(playerCamera.transform.position, aimPoint);

            if (distanceToCamera > autoAimMaxDistance)
                continue;

            float centerOffset = Vector2.Distance(
                new Vector2(0.5f, 0.5f),
                new Vector2(viewportPoint.x, viewportPoint.y)
            );

            if (centerOffset < bestScore)
            {
                bestScore = centerOffset;
                bestTarget = rootTarget;
            }
        }

        return bestTarget;
    }

    private bool IsTargetStillValid(Transform target)
    {
        if (target == null)
            return false;

        float distanceToPlayer = Vector3.Distance(playerMovement.transform.position, target.position);
        return distanceToPlayer <= autoAimRadius;
    }

    private Vector3 GetAimPoint(Transform target)
    {
        foreach (Transform child in target.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "aimpoint")
            {
                return child.position;
            }
        }

        return target.position;
    }
}
