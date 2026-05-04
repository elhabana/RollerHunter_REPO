using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Rotation")]
    [SerializeField] private float mouseSensitivity = 120f;
    [SerializeField] private float minPitch = -20f;
    [SerializeField] private float maxPitch = 60f;

    [Header("Camera Distance")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float defaultDistance = 6f;
    [SerializeField] private float minDistance = 1.5f;
    [SerializeField] private float collisionRadius = 0.5f;
    [SerializeField] private float collisionOffset = 0.35f;
    [SerializeField] private float distanceSmoothSpeed = 12f;
    [SerializeField] private LayerMask collisionLayers;
    [SerializeField] private int collisionResolveIterations = 5;
    [SerializeField] private float collisionStepBack = 0.1f;

    private float yaw;
    private float pitch;
    private float currentDistance;

    private void Start()
    {
        Vector3 currentRotation = transform.eulerAngles;

        yaw = currentRotation.y;
        pitch = currentRotation.x;

        if (pitch > 180f)
        {
            pitch -= 360f;
        }

        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        currentDistance = defaultDistance;

        Vector3 localPosition = cameraTransform.localPosition;
        localPosition.z = -defaultDistance;
        cameraTransform.localPosition = localPosition;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        RotateCamera();
    }

    private void LateUpdate()
    {
        FollowTarget();
        HandleCameraCollision();
    }

    private void RotateCamera()
    {
        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        yaw += mouseX * mouseSensitivity * Time.deltaTime;
        pitch -= mouseY * mouseSensitivity * Time.deltaTime;

        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void FollowTarget()
    {
        if (target == null)
            return;

        transform.position = target.position;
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
            collisionLayers,
            QueryTriggerInteraction.Ignore))
        {
            targetDistance = Mathf.Clamp(
                hit.distance - collisionOffset,
                minDistance,
                defaultDistance
            );
        }

        for (int i = 0; i < collisionResolveIterations; i++)
        {
            Vector3 checkPosition = origin + direction * targetDistance;

            bool isStillColliding = Physics.CheckSphere(
                checkPosition,
                collisionRadius,
                collisionLayers,
                QueryTriggerInteraction.Ignore
            );

            if (!isStillColliding)
                break;

            targetDistance = Mathf.Max(minDistance, targetDistance - collisionStepBack);
        }

        if (targetDistance < currentDistance)
        {
            currentDistance = targetDistance;
        }
        else
        {
            currentDistance = Mathf.Lerp(
                currentDistance,
                targetDistance,
                distanceSmoothSpeed * Time.deltaTime
            );
        }

        cameraTransform.localPosition = new Vector3(
            cameraTransform.localPosition.x,
            cameraTransform.localPosition.y,
            -currentDistance
        );
    }
}
