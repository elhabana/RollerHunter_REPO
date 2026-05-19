using UnityEngine;

public class CameraController : MonoBehaviour
{
    private const float MinMouseSensitivity = 1f;
    private const float MaxMouseSensitivity = 200f;

    public static bool CaptureMouseOnNextSceneLoad { get; set; }
    public static bool HideMouseOnNextSceneLoad { get; set; }

    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private CameraConfig cameraConfig;

    [Header("Follow")]
    [SerializeField] private float followSpeed = 10f;
    [SerializeField] private bool snapFollowDuringAutoAim = true;
    [SerializeField] private float autoAimFollowSpeedMultiplier = 3f;

    [Header("Rotation")]
    [SerializeField] [Range(MinMouseSensitivity, MaxMouseSensitivity)] private float mouseSensitivity = 70f;
    [SerializeField] private float minPitch = -20f;
    [SerializeField] private float maxPitch = 60f;
    [SerializeField] private float autoAimRotationSpeed = 10f;

    [Header("Camera Distance")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float defaultDistance = 6f;
    [SerializeField] private float minDistance = 1.5f;
    [SerializeField] private float collisionRadius = 0.3f;
    [SerializeField] private float collisionOffset = 0.2f;
    [SerializeField] private float distanceSmoothSpeed = 10f;
    [SerializeField] private float collisionRetractionSpeed = 30f;
    [SerializeField] private bool useNearClipCollisionCheck = true;
    [SerializeField] private float nearClipCollisionPadding = 0.05f;
    [SerializeField] private int overlapResolutionSteps = 6;
    [SerializeField] private LayerMask collisionLayers;

    [Header("Aim Zoom")]
    [SerializeField] private float defaultFieldOfView = 60f;
    [SerializeField] private float aimFieldOfView = 52f;
    [SerializeField] private float aimZoomSpeed = 10f;

    [Header("Speed FOV")]
    [SerializeField] private bool enableSpeedFieldOfView = true;
    [SerializeField] private float speedFovStartSpeed = 10f;
    [SerializeField] private float speedFovMaxSpeed = 24f;
    [SerializeField] private float speedFovBonus = 8f;
    [SerializeField] private float speedFovSmoothSpeed = 6f;

    private float yaw;
    private float pitch;
    private float currentDistance;
    private bool isAutoAimControlling;
    private Vector3 autoAimWorldPoint;
    private bool isMouseCaptured;
    private bool isAimZoomActive;
    private Camera controlledCamera;
    private readonly Collider[] nearClipOverlapBuffer = new Collider[16];
    private bool isCameraOverlappingGeometry;
    private bool captureMouseWhenLoadingFinishes;
    private UILoading currentLoadingPanel;

    private void Start()
    {
        ApplyConfigIfAssigned();
        CacheControlledCamera();

        Vector3 currentRotation = transform.eulerAngles;
        yaw = currentRotation.y;
        pitch = currentRotation.x;

        if (controlledCamera != null)
        {
            defaultFieldOfView = controlledCamera.fieldOfView;
        }

        if (playerMovement == null && target != null)
        {
            playerMovement = target.GetComponentInParent<PlayerMovement>();
        }

        currentDistance = defaultDistance;

        if (CaptureMouseOnNextSceneLoad)
        {
            CaptureMouseOnNextSceneLoad = false;
            HideMouseOnNextSceneLoad = false;

            if (IsLoadingScreenVisible())
            {
                captureMouseWhenLoadingFinishes = true;
                HideMouse();
            }
            else
            {
                CaptureMouse();
            }
        }
        else if (HideMouseOnNextSceneLoad)
        {
            HideMouseOnNextSceneLoad = false;
            HideMouse();
        }
        else
        {
            ReleaseMouseCapture();
        }
    }

    private void OnValidate()
    {
        ApplyConfigIfAssigned();
        mouseSensitivity = Mathf.Clamp(mouseSensitivity, MinMouseSensitivity, MaxMouseSensitivity);
    }

    private void LateUpdate()
    {
        if (cameraTransform == null)
            return;

        if (IsLoadingScreenVisible())
        {
            HideMouse();
            return;
        }

        if (captureMouseWhenLoadingFinishes)
        {
            captureMouseWhenLoadingFinishes = false;
            CaptureMouse();
        }

        UpdateMouseCapture();
        FollowTarget();
        RotateCamera();
        HandleCameraCollision();
        UpdateAimZoom();
    }

    private void RotateCamera()
    {
        if (!isMouseCaptured && !isAutoAimControlling)
            return;

        if (isAutoAimControlling)
        {
            RotateTowardsAutoAimPoint();
            return;
        }

        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        yaw += mouseX * mouseSensitivity * Time.deltaTime;
        pitch -= mouseY * mouseSensitivity * Time.deltaTime;

        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    public void SetAutoAimTarget(Vector3 worldPoint)
    {
        autoAimWorldPoint = worldPoint;
        isAutoAimControlling = true;
    }

    public void ClearAutoAimTarget()
    {
        isAutoAimControlling = false;
    }

    public void SetAimZoom(bool isActive)
    {
        isAimZoomActive = isActive;
    }

    private void UpdateMouseCapture()
    {
        if (!isMouseCaptured && Input.GetMouseButtonDown(0))
        {
            CaptureMouse();
            return;
        }

        if (isMouseCaptured && Input.GetKeyDown(KeyCode.Escape))
        {
            ReleaseMouseCapture();
        }
    }

    private void CaptureMouse()
    {
        isMouseCaptured = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void ReleaseMouseCapture()
    {
        isMouseCaptured = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void HideMouse()
    {
        isMouseCaptured = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
    }

    private bool IsLoadingScreenVisible()
    {
        if (currentLoadingPanel == null)
        {
            currentLoadingPanel = UILoading.ResolveActiveInstance();
        }

        return currentLoadingPanel != null && currentLoadingPanel.IsVisible;
    }

    private void RotateTowardsAutoAimPoint()
    {
        Quaternion desiredRigRotation = SolveAutoAimRigRotation();
        Vector3 desiredEulerAngles = desiredRigRotation.eulerAngles;

        float targetYaw = desiredEulerAngles.y;
        float targetPitch = NormalizeAngle(desiredEulerAngles.x);
        targetPitch = Mathf.Clamp(targetPitch, minPitch, maxPitch);

        yaw = Mathf.LerpAngle(yaw, targetYaw, autoAimRotationSpeed * Time.deltaTime);
        pitch = Mathf.Lerp(pitch, targetPitch, autoAimRotationSpeed * Time.deltaTime);

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private Quaternion SolveAutoAimRigRotation()
    {
        if (cameraTransform == null || cameraTransform.parent != transform)
        {
            Vector3 direction = autoAimWorldPoint - transform.position;

            if (direction.sqrMagnitude < 0.001f)
                return transform.rotation;

            return Quaternion.LookRotation(direction.normalized);
        }

        Quaternion localCameraRotation = cameraTransform.localRotation;
        Vector3 localCameraPosition = cameraTransform.localPosition;
        Quaternion candidateRigRotation = transform.rotation;

        // The camera is orbiting around the rig pivot, so we iterate a few times
        // to solve both its final world position and the required forward vector.
        for (int i = 0; i < 3; i++)
        {
            Vector3 candidateCameraPosition = transform.position + (candidateRigRotation * localCameraPosition);
            Vector3 direction = autoAimWorldPoint - candidateCameraPosition;

            if (direction.sqrMagnitude < 0.001f)
                return candidateRigRotation;

            Quaternion desiredCameraRotation = Quaternion.LookRotation(direction.normalized);
            candidateRigRotation = desiredCameraRotation * Quaternion.Inverse(localCameraRotation);
        }

        return candidateRigRotation;
    }

    private float NormalizeAngle(float angle)
    {
        if (angle > 180f)
            angle -= 360f;

        return angle;
    }

    private void FollowTarget()
    {
        if (target == null)
            return;

        if (isAutoAimControlling && snapFollowDuringAutoAim)
        {
            transform.position = target.position;
            return;
        }

        float activeFollowSpeed = isAutoAimControlling
            ? followSpeed * autoAimFollowSpeedMultiplier
            : followSpeed;

        transform.position = Vector3.Lerp(
            transform.position,
            target.position,
            activeFollowSpeed * Time.deltaTime
        );
    }

    private void HandleCameraCollision()
    {
        if (cameraTransform == null)
            return;

        float targetDistance = ResolveTargetDistance();

        if (targetDistance < currentDistance)
        {
            float retractionSpeed = isCameraOverlappingGeometry
                ? Mathf.Max(collisionRetractionSpeed, distanceSmoothSpeed)
                : distanceSmoothSpeed;

            currentDistance = Mathf.MoveTowards(
                currentDistance,
                targetDistance,
                retractionSpeed * Time.deltaTime
            );
        }
        else
        {
            currentDistance = Mathf.Lerp(
                currentDistance,
                targetDistance,
                distanceSmoothSpeed * Time.deltaTime
            );
        }

        Vector3 localPosition = cameraTransform.localPosition;
        localPosition.z = -currentDistance;
        cameraTransform.localPosition = localPosition;
    }

    private float ResolveTargetDistance()
    {
        Vector3 pivotPosition = transform.position;
        Vector3 desiredCameraPosition = GetDesiredCameraWorldPosition(defaultDistance);
        Vector3 castVector = desiredCameraPosition - pivotPosition;
        float castDistance = castVector.magnitude;

        if (castDistance <= 0.001f)
        {
            isCameraOverlappingGeometry = false;
            return Mathf.Clamp(defaultDistance, minDistance, defaultDistance);
        }

        Vector3 castDirection = castVector / castDistance;
        float targetDistance = defaultDistance;
        float resolvedMinDistance = minDistance;
        isCameraOverlappingGeometry = false;

        if (Physics.SphereCast(
            pivotPosition,
            collisionRadius,
            castDirection,
            out RaycastHit sphereHit,
            castDistance,
            collisionLayers,
            QueryTriggerInteraction.Ignore))
        {
            targetDistance = Mathf.Min(targetDistance, sphereHit.distance - collisionOffset);
        }

        if (useNearClipCollisionCheck && controlledCamera != null)
        {
            Vector3 nearClipHalfExtents = GetNearClipHalfExtents();
            Quaternion cameraRotation = transform.rotation * cameraTransform.localRotation;

            if (Physics.BoxCast(
                pivotPosition,
                nearClipHalfExtents,
                castDirection,
                out RaycastHit boxHit,
                cameraRotation,
                castDistance,
                collisionLayers,
                QueryTriggerInteraction.Ignore))
            {
                targetDistance = Mathf.Min(targetDistance, boxHit.distance - collisionOffset);
            }

            targetDistance = ResolveNearClipOverlaps(
                targetDistance,
                ref resolvedMinDistance,
                nearClipHalfExtents,
                cameraRotation
            );
        }

        return Mathf.Clamp(targetDistance, resolvedMinDistance, defaultDistance);
    }

    private float ResolveNearClipOverlaps(
        float targetDistance,
        ref float resolvedMinDistance,
        Vector3 nearClipHalfExtents,
        Quaternion cameraRotation)
    {
        float resolvedDistance = Mathf.Clamp(targetDistance, 0.01f, defaultDistance);

        for (int step = 0; step < overlapResolutionSteps; step++)
        {
            Vector3 cameraPosition = GetDesiredCameraWorldPosition(resolvedDistance);
            Vector3 nearClipCenter = cameraPosition + (cameraRotation * Vector3.forward * controlledCamera.nearClipPlane);

            int overlapCount = Physics.OverlapBoxNonAlloc(
                nearClipCenter,
                nearClipHalfExtents,
                nearClipOverlapBuffer,
                cameraRotation,
                collisionLayers,
                QueryTriggerInteraction.Ignore
            );

            if (overlapCount == 0)
                break;

            isCameraOverlappingGeometry = true;
            resolvedMinDistance = 0.01f;
            resolvedDistance = Mathf.Max(0.01f, resolvedDistance - Mathf.Max(collisionOffset, 0.05f));
        }

        return resolvedDistance;
    }

    private Vector3 GetDesiredCameraWorldPosition(float distance)
    {
        Vector3 localPosition = cameraTransform.localPosition;
        localPosition.z = -distance;
        return transform.TransformPoint(localPosition);
    }

    private Vector3 GetNearClipHalfExtents()
    {
        float nearClip = controlledCamera.nearClipPlane;
        float halfHeight = Mathf.Tan(controlledCamera.fieldOfView * 0.5f * Mathf.Deg2Rad) * nearClip;
        float halfWidth = halfHeight * controlledCamera.aspect;
        float depth = Mathf.Max(nearClipCollisionPadding, 0.01f);

        return new Vector3(
            halfWidth + nearClipCollisionPadding,
            halfHeight + nearClipCollisionPadding,
            depth
        );
    }

    private void CacheControlledCamera()
    {
        if (cameraTransform == null)
        {
            controlledCamera = null;
            return;
        }

        controlledCamera = cameraTransform.GetComponent<Camera>();
    }

    private void UpdateAimZoom()
    {
        if (controlledCamera == null)
            return;

        float targetFieldOfView = isAimZoomActive ? aimFieldOfView : ResolveSpeedFieldOfView();
        float activeZoomSpeed = isAimZoomActive ? aimZoomSpeed : Mathf.Max(0.01f, speedFovSmoothSpeed);

        controlledCamera.fieldOfView = Mathf.Lerp(
            controlledCamera.fieldOfView,
            targetFieldOfView,
            activeZoomSpeed * Time.deltaTime
        );
    }

    private float ResolveSpeedFieldOfView()
    {
        if (playerMovement == null && target != null)
        {
            playerMovement = target.GetComponentInParent<PlayerMovement>();
        }

        if (!enableSpeedFieldOfView || playerMovement == null || speedFovBonus <= 0f)
            return defaultFieldOfView;

        float maxSpeed = Mathf.Max(speedFovStartSpeed + 0.01f, speedFovMaxSpeed);
        float speedRatio = Mathf.InverseLerp(speedFovStartSpeed, maxSpeed, playerMovement.CurrentPlanarSpeed);
        return defaultFieldOfView + speedFovBonus * speedRatio;
    }

    private void ApplyConfigIfAssigned()
    {
        if (cameraConfig == null)
            return;

        followSpeed = cameraConfig.followSpeed;
        snapFollowDuringAutoAim = cameraConfig.snapFollowDuringAutoAim;
        autoAimFollowSpeedMultiplier = cameraConfig.autoAimFollowSpeedMultiplier;
        mouseSensitivity = cameraConfig.mouseSensitivity;
        minPitch = cameraConfig.minPitch;
        maxPitch = cameraConfig.maxPitch;
        autoAimRotationSpeed = cameraConfig.autoAimRotationSpeed;
        defaultDistance = cameraConfig.defaultDistance;
        minDistance = cameraConfig.minDistance;
        collisionRadius = cameraConfig.collisionRadius;
        collisionOffset = cameraConfig.collisionOffset;
        distanceSmoothSpeed = cameraConfig.distanceSmoothSpeed;
        collisionRetractionSpeed = cameraConfig.collisionRetractionSpeed;
        useNearClipCollisionCheck = cameraConfig.useNearClipCollisionCheck;
        nearClipCollisionPadding = cameraConfig.nearClipCollisionPadding;
        overlapResolutionSteps = cameraConfig.overlapResolutionSteps;
        aimFieldOfView = cameraConfig.aimFieldOfView;
        aimZoomSpeed = cameraConfig.aimZoomSpeed;
        enableSpeedFieldOfView = cameraConfig.enableSpeedFieldOfView;
        speedFovStartSpeed = cameraConfig.speedFovStartSpeed;
        speedFovMaxSpeed = cameraConfig.speedFovMaxSpeed;
        speedFovBonus = cameraConfig.speedFovBonus;
        speedFovSmoothSpeed = cameraConfig.speedFovSmoothSpeed;
    }
}
