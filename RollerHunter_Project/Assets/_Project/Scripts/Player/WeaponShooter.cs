using System;
using System.Collections.Generic;
using UnityEngine;

public class WeaponShooter : MonoBehaviour
{
    public struct ShotFeedbackData
    {
        public Vector3 Origin;
        public Vector3 EndPoint;
        public Vector3 Direction;
        public Vector3 SurfaceNormal;
        public Transform TargetRoot;
        public Collider HitCollider;
        public bool HasHit;
    }

    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Transform firePoint;
    [SerializeField] private CameraController cameraController;

    [Header("Shooting")]
    [SerializeField] private float damage = 10f;
    [SerializeField] private float fireRate = 0.3f;
    [SerializeField] private float shootDistance = 100f;
    [SerializeField] private float aimPriorityDuration = 0.2f;
    [SerializeField] private float recoilImpulse = 1.5f;
    [SerializeField] private LayerMask hitLayers;

    [Header("Auto Aim")]
    [SerializeField] private float autoAimRadius = 20f;
    [SerializeField] private float autoAimMaxDistance = 40f;
    [SerializeField] private LayerMask enemyLayers;

    public Camera PlayerCamera => playerCamera;
    public bool HasAutoAimTarget => isAiming && currentAimTarget != null && IsTargetStillValid(currentAimTarget);
    public Vector3 CurrentAutoAimPoint => HasAutoAimTarget ? GetAimPoint(currentAimTarget) : Vector3.zero;

    public event Action<ShotFeedbackData> OnShotFired;
    public event Action<ShotFeedbackData> OnShotHit;
    public event Action<ShotFeedbackData> OnShotMiss;

    private float nextFireTime;
    private bool isAiming;
    private Transform currentAimTarget;

    private void Awake()
    {
        if (firePoint == null)
        {
            firePoint = transform;
        }

        if (cameraController == null && playerCamera != null)
        {
            cameraController = playerCamera.GetComponentInParent<CameraController>();
        }
    }

    private void Update()
    {
        UpdateAimTarget();
    }

    public void SetAiming(bool aiming)
    {
        isAiming = aiming;

        if (cameraController != null)
        {
            cameraController.SetAimZoom(isAiming);
        }

        if (!isAiming)
        {
            currentAimTarget = null;
            ClearCameraAutoAim();
        }
    }

    public void TryShoot()
    {
        if (Time.time < nextFireTime)
            return;

        nextFireTime = Time.time + fireRate;
        Shoot();
    }

    private void Shoot()
    {
        if (playerCamera == null || playerMovement == null)
            return;

        ShotFeedbackData shotData;

        if (isAiming && currentAimTarget != null && IsTargetStillValid(currentAimTarget))
        {
            Vector3 aimPoint = GetAimPoint(currentAimTarget);
            Vector3 aimDirection = (aimPoint - playerCamera.transform.position).normalized;
            float aimDistance = Vector3.Distance(playerCamera.transform.position, aimPoint);

            if (Physics.Raycast(
                playerCamera.transform.position,
                aimDirection,
                out RaycastHit aimedHit,
                aimDistance,
                hitLayers,
                QueryTriggerInteraction.Ignore))
            {
                Transform targetRoot = ResolveTargetRoot(aimedHit.collider);
                bool damageApplied = TryApplyDamage(aimedHit.collider);
                shotData = BuildShotFeedbackData(
                    aimedHit.point,
                    (aimedHit.point - ResolveShotOrigin()).normalized,
                    aimedHit.normal,
                    true,
                    targetRoot,
                    aimedHit.collider
                );
                NotifyShot(shotData);

                if (!damageApplied)
                {
                    Debug.Log("Bloqueado por: " + aimedHit.collider.name);
                }

                Debug.DrawRay(playerCamera.transform.position, aimDirection * aimedHit.distance, Color.red, 1f);
            }
            else
            {
                ApplyDamageToTargetRoot(currentAimTarget);
                Vector3 shotDirection = (aimPoint - ResolveShotOrigin()).normalized;
                shotData = BuildShotFeedbackData(
                    aimPoint,
                    shotDirection,
                    -shotDirection,
                    true,
                    currentAimTarget,
                    null
                );
                NotifyShot(shotData);
                Debug.DrawRay(playerCamera.transform.position, aimDirection * aimDistance, Color.yellow, 1f);
            }

            return;
        }

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        Vector3 lookDirection = playerCamera.transform.forward;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.01f)
        {
            lookDirection.Normalize();
            playerMovement.OverrideRotationFromAim(lookDirection, aimPriorityDuration);
        }

        if (Physics.Raycast(ray, out RaycastHit hit, shootDistance, hitLayers, QueryTriggerInteraction.Ignore))
        {
            bool damageApplied = TryApplyDamage(hit.collider);
            shotData = BuildShotFeedbackData(
                hit.point,
                (hit.point - ResolveShotOrigin()).normalized,
                hit.normal,
                true,
                ResolveTargetRoot(hit.collider),
                hit.collider
            );
            NotifyShot(shotData);

            Debug.DrawRay(ray.origin, ray.direction * hit.distance, Color.red, 1f);
            Debug.Log("He golpeado: " + hit.collider.name);
        }
        else
        {
            Vector3 missPoint = ray.origin + ray.direction * shootDistance;
            Vector3 shotDirection = (missPoint - ResolveShotOrigin()).normalized;
            shotData = BuildShotFeedbackData(
                missPoint,
                shotDirection,
                -shotDirection,
                false,
                null,
                null
            );
            NotifyShot(shotData);

            Debug.DrawRay(ray.origin, ray.direction * shootDistance, Color.green, 1f);
            Debug.Log("No he golpeado nada");
        }
    }

    private void UpdateAimTarget()
    {
        if (!isAiming || playerCamera == null || playerMovement == null)
        {
            ClearCameraAutoAim();
            return;
        }

        if (currentAimTarget == null || !IsTargetStillValid(currentAimTarget))
        {
            currentAimTarget = FindBestAimTarget();
        }

        if (currentAimTarget == null)
        {
            ClearCameraAutoAim();
            return;
        }

        Vector3 aimPoint = GetAimPoint(currentAimTarget);

        Vector3 lookDirection = aimPoint - playerMovement.transform.position;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.01f)
        {
            playerMovement.OverrideRotationFromAim(lookDirection.normalized, aimPriorityDuration);
        }

        if (cameraController != null)
        {
            cameraController.SetAutoAimTarget(aimPoint);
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

        HashSet<Transform> evaluatedTargets = new HashSet<Transform>();
        Transform bestTarget = null;
        float bestScore = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            Transform rootTarget = ResolveTargetRoot(hits[i]);

            if (rootTarget == null || !evaluatedTargets.Add(rootTarget))
                continue;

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

        EnemyHealth enemyHealth = target.GetComponent<EnemyHealth>();

        if (enemyHealth != null && enemyHealth.IsDead)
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

    private Transform ResolveTargetRoot(Collider sourceCollider)
    {
        IDamageable damageable = ResolveDamageable(sourceCollider);

        if (damageable is MonoBehaviour behaviour)
        {
            return behaviour.transform;
        }

        return sourceCollider.transform.root;
    }

    private ShotFeedbackData BuildShotFeedbackData(
        Vector3 endPoint,
        Vector3 shotDirection,
        Vector3 surfaceNormal,
        bool hasHit,
        Transform targetRoot,
        Collider hitCollider)
    {
        Vector3 origin = ResolveShotOrigin();
        Vector3 finalDirection = shotDirection.sqrMagnitude > 0.001f
            ? shotDirection.normalized
            : (endPoint - origin).normalized;

        return new ShotFeedbackData
        {
            Origin = origin,
            EndPoint = endPoint,
            Direction = finalDirection,
            SurfaceNormal = surfaceNormal.sqrMagnitude > 0.001f ? surfaceNormal.normalized : -finalDirection,
            TargetRoot = targetRoot,
            HitCollider = hitCollider,
            HasHit = hasHit
        };
    }

    private void NotifyShot(ShotFeedbackData shotData)
    {
        OnShotFired?.Invoke(shotData);

        if (shotData.HasHit)
        {
            OnShotHit?.Invoke(shotData);
        }
        else
        {
            OnShotMiss?.Invoke(shotData);
        }

        ApplyRecoil(shotData.Direction);
    }

    private Vector3 ResolveShotOrigin()
    {
        return firePoint != null ? firePoint.position : transform.position;
    }

    private void ClearCameraAutoAim()
    {
        if (cameraController != null)
        {
            cameraController.ClearAutoAimTarget();
        }
    }

    private void ApplyRecoil(Vector3 shotDirection)
    {
        if (playerMovement == null || recoilImpulse <= 0f)
            return;

        Vector3 recoilDirection = -shotDirection;
        recoilDirection.y = 0f;

        if (recoilDirection.sqrMagnitude < 0.001f)
            return;

        playerMovement.ApplyPlanarImpulse(recoilDirection.normalized * recoilImpulse);
    }

    private bool TryApplyDamage(Collider sourceCollider)
    {
        IDamageable damageable = ResolveDamageable(sourceCollider);

        if (damageable == null)
        {
            Debug.Log("El collider golpeado no tiene IDamageable ni en padre");
            return false;
        }

        damageable.TakeDamage(damage);

        if (damageable is MonoBehaviour behaviour)
        {
            Debug.Log("Dano aplicado a: " + behaviour.gameObject.name);
        }

        return true;
    }

    private void ApplyDamageToTargetRoot(Transform targetRoot)
    {
        IDamageable damageable = ResolveDamageable(targetRoot);

        if (damageable == null)
            return;

        damageable.TakeDamage(damage);

        if (damageable is MonoBehaviour behaviour)
        {
            Debug.Log("Dano directo al objetivo fijado: " + behaviour.gameObject.name);
        }
    }

    private IDamageable ResolveDamageable(Component source)
    {
        if (source == null)
            return null;

        if (source.TryGetComponent<IDamageable>(out var damageable))
        {
            return damageable;
        }

        return source.GetComponentInParent<IDamageable>();
    }
}
