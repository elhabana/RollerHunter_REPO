using UnityEngine;

public partial class CameraController : MonoBehaviour
{
    public const float DefaultMouseSensitivity = 70f;
    public const float MinMouseSensitivity = 1f;
    public const float MaxMouseSensitivity = 200f;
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

    [Header("Dash FOV")]
    [SerializeField] private float dashFovBonus = 10f;
    [SerializeField] private float dashFovHoldDuration = 0.18f;
    [SerializeField] private float dashFovInSpeed = 35f;
    [SerializeField] private float dashFovOutSpeed = 12f;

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
    private float dashFovAmount;
    private float dashFovEndTime;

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
            CaptureMouse();
        }
    }

    private void OnValidate()
    {
        ApplyConfigIfAssigned();
        mouseSensitivity = Mathf.Clamp(mouseSensitivity, MinMouseSensitivity, MaxMouseSensitivity);
        dashFovBonus = Mathf.Max(0f, dashFovBonus);
        dashFovHoldDuration = Mathf.Max(0f, dashFovHoldDuration);
        dashFovInSpeed = Mathf.Max(0.01f, dashFovInSpeed);
        dashFovOutSpeed = Mathf.Max(0.01f, dashFovOutSpeed);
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

        if (GameOverMenuController.IsGameOverVisible)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            return;
        }

        if (MainMenuOptions.IsGameplayOptionsOpen)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            return;
        }

        if (UpgradeManager.IsUpgradeMenuOpen)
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
        mouseSensitivity = NormalizeMouseSensitivity(value, mouseSensitivity);
    }

    public void SetMouseSensitivityFromSlider(float sliderValue)
    {
        SetMouseSensitivity(SliderValueToMouseSensitivity(sliderValue));
    }

    public static float GetSavedMouseSensitivity(float fallback = DefaultMouseSensitivity)
    {
        return SliderValueToMouseSensitivity(GetSavedMouseSensitivitySliderValue(fallback));
    }

    public static float GetSavedMouseSensitivitySliderValue(float fallbackSensitivity = DefaultMouseSensitivity)
    {
        float fallbackSliderValue = MouseSensitivityToSliderValue(fallbackSensitivity);

        if (!PlayerPrefs.HasKey(MouseSensitivityPrefsKey))
            return fallbackSliderValue;

        float savedSliderValue = PlayerPrefs.GetFloat(MouseSensitivityPrefsKey, fallbackSliderValue);

        if (savedSliderValue > 1f)
        {
            savedSliderValue = MouseSensitivityToSliderValue(savedSliderValue);
            PlayerPrefs.SetFloat(MouseSensitivityPrefsKey, savedSliderValue);
            PlayerPrefs.Save();
        }

        return Mathf.Clamp01(savedSliderValue);
    }

    public static void SaveMouseSensitivitySliderValue(float sliderValue)
    {
        PlayerPrefs.SetFloat(MouseSensitivityPrefsKey, Mathf.Clamp01(sliderValue));
        PlayerPrefs.Save();
    }

    private void ApplySavedMouseSensitivity()
    {
        SetMouseSensitivity(GetSavedMouseSensitivity(mouseSensitivity));
    }

    private static float NormalizeMouseSensitivity(float value, float fallback)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f)
        {
            value = fallback;
        }

        if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f)
        {
            value = DefaultMouseSensitivity;
        }

        return Mathf.Clamp(value, MinMouseSensitivity, MaxMouseSensitivity);
    }

    private static float SliderValueToMouseSensitivity(float sliderValue)
    {
        return Mathf.Lerp(MinMouseSensitivity, MaxMouseSensitivity, Mathf.Clamp01(sliderValue));
    }

    private static float MouseSensitivityToSliderValue(float sensitivity)
    {
        float normalizedSensitivity = NormalizeMouseSensitivity(sensitivity, DefaultMouseSensitivity);
        return Mathf.InverseLerp(MinMouseSensitivity, MaxMouseSensitivity, normalizedSensitivity);
    }

}
