using UnityEngine;

public partial class CameraController : MonoBehaviour
{
    private const float MinMouseSensitivity = 1f;
    private const float MaxMouseSensitivity = 200f;
    public const string MouseSensitivityPrefsKey = "mouseSensitivity";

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

    public float CurrentMouseSensitivity => mouseSensitivity;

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
        ApplySavedMouseSensitivity();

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

        if (MainMenuOptions.IsGameplayOptionsOpen)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            return;
        }

        if (!MainMenuOptions.WasEscapeHandledThisFrame &&
            Input.GetKeyDown(KeyCode.Escape) &&
            MainMenuOptions.TryOpenGameplayOptionsMenu(cameraTransform != null ? cameraTransform : transform))
        {
            return;
        }

        UpdateMouseCapture();
        FollowTarget();
        RotateCamera();
        HandleCameraCollision();
        UpdateAimZoom();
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

    public void SetMouseSensitivity(float value)
    {
        mouseSensitivity = Mathf.Clamp(value, MinMouseSensitivity, MaxMouseSensitivity);
    }

    private void ApplySavedMouseSensitivity()
    {
        if (PlayerPrefs.HasKey(MouseSensitivityPrefsKey))
        {
            SetMouseSensitivity(PlayerPrefs.GetFloat(MouseSensitivityPrefsKey, mouseSensitivity));
        }
    }

}
