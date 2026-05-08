using UnityEngine;

public class CameraController : MonoBehaviour
{
    public static bool CaptureMouseOnNextSceneLoad { get; set; }
    public static bool HideMouseOnNextSceneLoad { get; set; }

    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Follow")]
    [SerializeField] private float followSpeed = 10f;
    [SerializeField] private bool snapFollowDuringAutoAim = true;
    [SerializeField] private float autoAimFollowSpeedMultiplier = 3f;

    [Header("Rotation")]
    [SerializeField] private float mouseSensitivity = 120f;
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
    [SerializeField] private LayerMask collisionLayers;

    [Header("Aim Zoom")]
    [SerializeField] private float defaultFieldOfView = 60f;
    [SerializeField] private float aimFieldOfView = 52f;
    [SerializeField] private float aimZoomSpeed = 10f;

    private float yaw;
    private float pitch;
    private float currentDistance;
    private bool isAutoAimControlling;
    private Vector3 autoAimWorldPoint;
    private bool isMouseCaptured;
    private bool isAimZoomActive;
    private Camera controlledCamera;

    private void Start()
    {
        Vector3 currentRotation = transform.eulerAngles;
        yaw = currentRotation.y;
        pitch = currentRotation.x;

        if (cameraTransform != null)
        {
            controlledCamera = cameraTransform.GetComponent<Camera>();
        }

        if (controlledCamera != null)
        {
            defaultFieldOfView = controlledCamera.fieldOfView;
        }

        currentDistance = defaultDistance;

        if (CaptureMouseOnNextSceneLoad)
        {
            CaptureMouseOnNextSceneLoad = false;
            HideMouseOnNextSceneLoad = false;
            CaptureMouse();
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

    private void LateUpdate()
    {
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
        Vector3 origin = transform.position;
        Vector3 direction = -transform.forward;

        float targetDistance = defaultDistance;

        if (Physics.SphereCast(
            origin,
            collisionRadius,
            direction,
            out RaycastHit hit,
            defaultDistance,
            collisionLayers))
        {
            targetDistance = Mathf.Clamp(
                hit.distance - collisionOffset,
                minDistance,
                defaultDistance
            );
        }

        currentDistance = Mathf.Lerp(
            currentDistance,
            targetDistance,
            distanceSmoothSpeed * Time.deltaTime
        );

        Vector3 localPosition = cameraTransform.localPosition;
        localPosition.z = -currentDistance;
        cameraTransform.localPosition = localPosition;
    }

    private void UpdateAimZoom()
    {
        if (controlledCamera == null)
            return;

        float targetFieldOfView = isAimZoomActive ? aimFieldOfView : defaultFieldOfView;
        controlledCamera.fieldOfView = Mathf.Lerp(
            controlledCamera.fieldOfView,
            targetFieldOfView,
            aimZoomSpeed * Time.deltaTime
        );
    }
}
