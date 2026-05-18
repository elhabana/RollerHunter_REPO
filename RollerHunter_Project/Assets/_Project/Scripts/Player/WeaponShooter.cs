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
        public Transform ImpactFollowTarget;
        public Vector3 ImpactFollowLocalPoint;
        public bool HasHit;

        public Vector3 ResolveImpactPoint()
        {
            if (ImpactFollowTarget != null)
            {
                return ImpactFollowTarget.TransformPoint(ImpactFollowLocalPoint);
            }

            return EndPoint;
        }
    }

    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Transform firePoint;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private WeaponConfig weaponConfig;

    [Header("Shooting")]
    [SerializeField] private float damage = 35f;
    [SerializeField] private float fireRate = 0.3f;
    [SerializeField] private float shootDistance = 100f;
    [SerializeField] private float aimPriorityDuration = 0.2f;
    [SerializeField] private float recoilImpulse = 1.5f;
    [SerializeField] private LayerMask hitLayers;

    [Header("Auto Aim")]
    [SerializeField] private float autoAimRadius = 20f;
    [SerializeField] private float autoAimMaxDistance = 40f;
    [SerializeField] private float autoAimMinDistance = 2.5f;
    [SerializeField] private float autoAimDistanceWeight = 1f;
    [SerializeField] private float autoAimLowHealthWeight = 0.45f;
    [SerializeField] private float autoAimScreenCenterWeight = 0.15f;
    [SerializeField] [Min(0.01f)] private float autoAimRefreshInterval = 0.05f;
    [SerializeField] private LayerMask enemyLayers;
    [SerializeField] private bool requireAutoAimLineOfSight = true;
    [SerializeField] private LayerMask autoAimLineOfSightLayers;
    [SerializeField] private bool showDebugShots;

    [Header("Enemy Alert")]
    [SerializeField] private float nearbyEnemyAlertRadius = 12f;
    [SerializeField] private Vector2Int alertedEnemyCountRange = new Vector2Int(3, 5);
    [SerializeField] private float alertedEnemyChaseDuration = 6f;

    public Camera PlayerCamera => playerCamera;
    public bool IsAiming => isAiming;
    public bool HasAutoAimTarget => isAiming && currentAimTarget != null && IsTargetStillValid(currentAimTarget);
    public Vector3 CurrentAutoAimPoint => HasAutoAimTarget ? GetAimPoint(currentAimTarget) : Vector3.zero;

    public event Action<ShotFeedbackData> OnShotFired;
    public event Action<ShotFeedbackData> OnShotHit;
    public event Action<ShotFeedbackData> OnShotMiss;

    private float nextFireTime;
    private float nextAutoAimRefreshTime;
    private bool isAiming;
    private Transform currentAimTarget;
    private readonly Collider[] autoAimHitsBuffer = new Collider[32];
    private readonly Dictionary<Transform, Transform> aimPointCache = new Dictionary<Transform, Transform>();
    private readonly Dictionary<Transform, Transform> visualRootCache = new Dictionary<Transform, Transform>();
    private readonly Dictionary<Transform, Renderer[]> visualRenderersCache = new Dictionary<Transform, Renderer[]>();
    private readonly HashSet<Transform> evaluatedTargets = new HashSet<Transform>();
    private readonly List<EnemyChase> nearbyEnemyChasesBuffer = new List<EnemyChase>(32);

    private void Awake()
    {
        ApplyConfigIfAssigned();

        if (firePoint == null)
        {
            firePoint = transform;
        }

        if (playerHealth == null)
        {
            playerHealth = GetComponentInParent<PlayerHealth>();
        }

        if (cameraController == null && playerCamera != null)
        {
            cameraController = playerCamera.GetComponentInParent<CameraController>();
        }
    }

    private void OnValidate()
    {
        ApplyConfigIfAssigned();
        autoAimRefreshInterval = Mathf.Max(0.01f, autoAimRefreshInterval);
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
            nextAutoAimRefreshTime = 0f;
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

    public bool TryGetCurrentAimPoint(out Vector3 aimPoint)
    {
        if (HasAutoAimTarget)
        {
            aimPoint = CurrentAutoAimPoint;
            return true;
        }

        if (playerCamera == null)
        {
            aimPoint = Vector3.zero;
            return false;
        }

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit, shootDistance, hitLayers, QueryTriggerInteraction.Ignore))
        {
            aimPoint = hit.point;
            return true;
        }

        aimPoint = ray.origin + ray.direction * shootDistance;
        return true;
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
                shotData = BuildShotFeedbackData(
                    aimedHit.point,
                    (aimedHit.point - ResolveShotOrigin()).normalized,
                    aimedHit.normal,
                    true,
                    targetRoot,
                    aimedHit.collider
                );
                NotifyShot(shotData);
                DrawDebugShot(playerCamera.transform.position, aimDirection, aimedHit.distance, Color.red);
            }
            else
            {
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
                DrawDebugShot(playerCamera.transform.position, aimDirection, aimDistance, Color.yellow);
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
            shotData = BuildShotFeedbackData(
                hit.point,
                (hit.point - ResolveShotOrigin()).normalized,
                hit.normal,
                true,
                ResolveTargetRoot(hit.collider),
                hit.collider
            );
            NotifyShot(shotData);
            DrawDebugShot(ray.origin, ray.direction, hit.distance, Color.red);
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
            DrawDebugShot(ray.origin, ray.direction, shootDistance, Color.green);
        }
    }

    private void UpdateAimTarget()
    {
        if (!isAiming || playerCamera == null || playerMovement == null)
        {
            currentAimTarget = null;
            nextAutoAimRefreshTime = 0f;
            ClearCameraAutoAim();
            return;
        }

        bool refreshedThisFrame = false;

        if (Time.time >= nextAutoAimRefreshTime)
        {
            nextAutoAimRefreshTime = Time.time + autoAimRefreshInterval;
            currentAimTarget = FindBestAimTarget();
            refreshedThisFrame = true;
        }

        if (currentAimTarget == null)
        {
            ClearCameraAutoAim();
            return;
        }

        if (refreshedThisFrame && !IsTargetStillValid(currentAimTarget))
        {
            currentAimTarget = null;
            ClearCameraAutoAim();
            return;
        }

        UpdateCurrentAimGuidance();
    }

    private void UpdateCurrentAimGuidance()
    {
        if (currentAimTarget == null || playerCamera == null || playerMovement == null)
            return;

        Vector3 aimPoint = GetAimPoint(currentAimTarget);
        float distanceToAimPoint = Vector3.Distance(playerCamera.transform.position, aimPoint);

        if (distanceToAimPoint < autoAimMinDistance)
        {
            currentAimTarget = null;
            ClearCameraAutoAim();
            return;
        }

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
        int hitCount = Physics.OverlapSphereNonAlloc(
            playerMovement.transform.position,
            autoAimRadius,
            autoAimHitsBuffer,
            enemyLayers,
            QueryTriggerInteraction.Ignore
        );

        evaluatedTargets.Clear();
        Transform bestTarget = null;
        float bestScore = float.MaxValue;
        Vector2 viewportCenter = new Vector2(0.5f, 0.5f);

        for (int i = 0; i < hitCount; i++)
        {
            Collider hit = autoAimHitsBuffer[i];

            if (hit == null)
                continue;

            Transform rootTarget = ResolveTargetRoot(hit);

            if (rootTarget == null || !evaluatedTargets.Add(rootTarget))
                continue;

            Vector3 aimPoint = GetAimPoint(rootTarget);
            Vector3 viewportPoint = playerCamera.WorldToViewportPoint(aimPoint);

            if (viewportPoint.z <= 0f)
                continue;

            if (viewportPoint.x < 0f || viewportPoint.x > 1f || viewportPoint.y < 0f || viewportPoint.y > 1f)
                continue;

            float distanceToPlayer = Vector3.Distance(playerMovement.transform.position, rootTarget.position);
            if (distanceToPlayer > autoAimRadius)
                continue;

            float distanceToCamera = Vector3.Distance(playerCamera.transform.position, aimPoint);

            if (distanceToCamera > autoAimMaxDistance || distanceToCamera < autoAimMinDistance)
                continue;

            if (!HasLineOfSightToTarget(rootTarget, aimPoint, distanceToCamera))
                continue;

            float centerOffset = Vector2.Distance(
                viewportCenter,
                new Vector2(viewportPoint.x, viewportPoint.y)
            );

            float healthRatio = GetTargetHealthRatio(rootTarget);
            float distanceScore = autoAimRadius > 0.01f
                ? distanceToPlayer / autoAimRadius
                : distanceToPlayer;
            float healthScore = Mathf.Clamp01(healthRatio);
            float score =
                (distanceScore * autoAimDistanceWeight) +
                (healthScore * autoAimLowHealthWeight) +
                (centerOffset * autoAimScreenCenterWeight);

            if (score < bestScore)
            {
                bestScore = score;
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
        if (distanceToPlayer > autoAimRadius)
            return false;

        if (playerCamera == null)
            return true;

        Vector3 aimPoint = GetAimPoint(target);
        float distanceToCamera = Vector3.Distance(playerCamera.transform.position, aimPoint);
        return distanceToCamera >= autoAimMinDistance && HasLineOfSightToTarget(target, aimPoint, distanceToCamera);
    }

    private bool HasLineOfSightToTarget(Transform target, Vector3 aimPoint, float distanceToAimPoint)
    {
        if (!requireAutoAimLineOfSight || target == null || playerCamera == null)
            return true;

        Vector3 origin = playerCamera.transform.position;
        Vector3 direction = aimPoint - origin;

        if (direction.sqrMagnitude < 0.001f)
            return true;

        direction.Normalize();
        int lineOfSightMask = autoAimLineOfSightLayers.value != 0 ? autoAimLineOfSightLayers.value : hitLayers.value;

        if (lineOfSightMask == 0)
        {
            lineOfSightMask = Physics.DefaultRaycastLayers;
        }

        if (!Physics.Raycast(origin, direction, out RaycastHit hit, distanceToAimPoint, lineOfSightMask, QueryTriggerInteraction.Ignore))
            return true;

        return IsColliderPartOfTarget(hit.collider, target);
    }

    private bool IsColliderPartOfTarget(Collider sourceCollider, Transform target)
    {
        if (sourceCollider == null || target == null)
            return false;

        Transform hitTransform = sourceCollider.transform;

        if (hitTransform == target || hitTransform.IsChildOf(target))
            return true;

        Transform resolvedRoot = ResolveTargetRoot(sourceCollider);
        return resolvedRoot == target || (resolvedRoot != null && resolvedRoot.IsChildOf(target));
    }

    private float GetTargetHealthRatio(Transform target)
    {
        if (target == null)
            return 1f;

        EnemyHealth enemyHealth = target.GetComponent<EnemyHealth>();

        if (enemyHealth == null || enemyHealth.MaxHealth <= 0f)
            return 1f;

        return enemyHealth.CurrentHealth / enemyHealth.MaxHealth;
    }

    private Vector3 GetAimPoint(Transform target)
    {
        if (target == null)
            return Vector3.zero;

        if (aimPointCache.TryGetValue(target, out Transform cachedAimPoint))
        {
            if (cachedAimPoint != null)
            {
                return cachedAimPoint.position;
            }

            aimPointCache.Remove(target);
        }

        foreach (Transform child in target.GetComponentsInChildren<Transform>(true))
        {
            if (!child.name.Equals("aimpoint", System.StringComparison.OrdinalIgnoreCase))
                continue;

            aimPointCache[target] = child;
            return child.position;
        }

        if (TryGetVisualAimPoint(target, out Vector3 visualAimPoint))
        {
            return visualAimPoint;
        }

        return target.position;
    }

    private bool TryGetVisualAimPoint(Transform target, out Vector3 aimPoint)
    {
        aimPoint = Vector3.zero;

        if (target == null)
            return false;

        Renderer[] renderers = GetVisualRenderers(target);
        Bounds combinedBounds = default;
        bool hasBounds = false;

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer candidate = renderers[i];

            if (candidate == null || !candidate.enabled)
                continue;

            if (!hasBounds)
            {
                combinedBounds = candidate.bounds;
                hasBounds = true;
                continue;
            }

            combinedBounds.Encapsulate(candidate.bounds);
        }

        if (!hasBounds)
            return false;

        aimPoint = combinedBounds.center + Vector3.up * 0.25f;
        return true;
    }

    private Renderer[] GetVisualRenderers(Transform target)
    {
        if (visualRenderersCache.TryGetValue(target, out Renderer[] cachedRenderers))
        {
            return cachedRenderers;
        }

        Transform visualRoot = FindVisualRoot(target);
        Renderer[] renderers = visualRoot.GetComponentsInChildren<Renderer>(false);
        visualRenderersCache[target] = renderers;
        return renderers;
    }

    private Transform FindVisualRoot(Transform target)
    {
        if (visualRootCache.TryGetValue(target, out Transform cachedVisualRoot) && cachedVisualRoot != null)
        {
            return cachedVisualRoot;
        }

        foreach (Transform child in target.GetComponentsInChildren<Transform>(true))
        {
            if (child.name.Equals("Model", System.StringComparison.OrdinalIgnoreCase))
            {
                visualRootCache[target] = child;
                return child;
            }
        }

        visualRootCache[target] = target;
        return target;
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
            ImpactFollowTarget = hitCollider != null ? hitCollider.transform : targetRoot,
            ImpactFollowLocalPoint = hitCollider != null
                ? hitCollider.transform.InverseTransformPoint(endPoint)
                : (targetRoot != null ? targetRoot.InverseTransformPoint(endPoint) : Vector3.zero),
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

    public bool ApplyDamageFromShot(ShotFeedbackData shotData)
    {
        if (!shotData.HasHit)
            return false;

        if (TryApplyDamage(shotData.HitCollider))
            return true;

        return ApplyDamageToTargetRoot(shotData.TargetRoot);
    }

    public void ApplyDamageMultiplier(float multiplier)
    {
        if (multiplier <= 0f)
            return;

        damage *= multiplier;
    }

    public void ApplyFireRateMultiplier(float multiplier)
    {
        if (multiplier <= 0f)
            return;

        fireRate = Mathf.Max(0.03f, fireRate * multiplier);
    }

    public void ApplyAutoAimRangeMultiplier(float multiplier)
    {
        if (multiplier <= 0f)
            return;

        autoAimRadius *= multiplier;
        autoAimMaxDistance *= multiplier;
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

        if (!CanDamageTarget(damageable))
            return false;

        damageable.TakeDamage(damage);
        AlertNearbyEnemiesAfterHit(damageable);

        return true;
    }

    private bool ApplyDamageToTargetRoot(Transform targetRoot)
    {
        IDamageable damageable = ResolveDamageable(targetRoot);

        if (!CanDamageTarget(damageable))
            return false;

        damageable.TakeDamage(damage);
        AlertNearbyEnemiesAfterHit(damageable);
        return true;
    }

    private void AlertNearbyEnemiesAfterHit(IDamageable damageable)
    {
        if (playerHealth == null)
            return;

        EnemyChase hitEnemyChase = ResolveEnemyChaseFromDamageable(damageable);

        if (hitEnemyChase == null)
            return;

        EnemyChase.GetActiveChases(nearbyEnemyChasesBuffer);

        for (int i = nearbyEnemyChasesBuffer.Count - 1; i >= 0; i--)
        {
            EnemyChase enemyChase = nearbyEnemyChasesBuffer[i];

            if (enemyChase == null)
            {
                nearbyEnemyChasesBuffer.RemoveAt(i);
                continue;
            }

            Vector3 planarOffset = enemyChase.transform.position - hitEnemyChase.transform.position;
            planarOffset.y = 0f;

            if (planarOffset.sqrMagnitude > nearbyEnemyAlertRadius * nearbyEnemyAlertRadius)
            {
                nearbyEnemyChasesBuffer.RemoveAt(i);
            }
        }

        if (nearbyEnemyChasesBuffer.Count == 0)
            return;

        nearbyEnemyChasesBuffer.Sort((a, b) =>
        {
            float aDistance = (a.transform.position - hitEnemyChase.transform.position).sqrMagnitude;
            float bDistance = (b.transform.position - hitEnemyChase.transform.position).sqrMagnitude;
            return aDistance.CompareTo(bDistance);
        });

        int minAlertCount = Mathf.Max(1, alertedEnemyCountRange.x);
        int maxAlertCount = Mathf.Max(minAlertCount, alertedEnemyCountRange.y);
        int alertCount = Mathf.Clamp(UnityEngine.Random.Range(minAlertCount, maxAlertCount + 1), 1, nearbyEnemyChasesBuffer.Count);

        for (int i = 0; i < alertCount; i++)
        {
            nearbyEnemyChasesBuffer[i].ForceAggroOnPlayer(playerHealth, alertedEnemyChaseDuration);
        }
    }

    private EnemyChase ResolveEnemyChaseFromDamageable(IDamageable damageable)
    {
        Component component = damageable as Component;

        if (component == null)
            return null;

        EnemyChase enemyChase = component.GetComponent<EnemyChase>();

        if (enemyChase != null)
            return enemyChase;

        enemyChase = component.GetComponentInParent<EnemyChase>();

        if (enemyChase != null)
            return enemyChase;

        return component.GetComponentInChildren<EnemyChase>(true);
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

    private bool CanDamageTarget(IDamageable damageable)
    {
        if (damageable == null)
            return false;

        return !(damageable is DefendableBuilding);
    }

    private void DrawDebugShot(Vector3 origin, Vector3 direction, float distance, Color color)
    {
        if (!showDebugShots)
            return;

        Debug.DrawRay(origin, direction * distance, color, 1f);
    }

    private void ApplyConfigIfAssigned()
    {
        if (weaponConfig == null)
            return;

        damage = weaponConfig.damage;
        fireRate = weaponConfig.fireRate;
        shootDistance = weaponConfig.shootDistance;
        aimPriorityDuration = weaponConfig.aimPriorityDuration;
        recoilImpulse = weaponConfig.recoilImpulse;
        autoAimRadius = weaponConfig.autoAimRadius;
        autoAimMaxDistance = weaponConfig.autoAimMaxDistance;
        autoAimMinDistance = weaponConfig.autoAimMinDistance;
        autoAimDistanceWeight = weaponConfig.autoAimDistanceWeight;
        autoAimLowHealthWeight = weaponConfig.autoAimLowHealthWeight;
        autoAimScreenCenterWeight = weaponConfig.autoAimScreenCenterWeight;
    }
}
