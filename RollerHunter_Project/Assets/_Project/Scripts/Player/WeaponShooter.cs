using System;
using System.Collections.Generic;
using UnityEngine;

public partial class WeaponShooter : MonoBehaviour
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

        InitializeSlingshotAnimator();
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
        UpdateSlingshotAnimatorAiming(false);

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
