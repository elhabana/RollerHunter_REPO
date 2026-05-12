using UnityEngine;

public class PlayerDeathCameraSwitch : MonoBehaviour
{
    private const string DefaultGameplayCameraName = "MainCamera";
    private const string DefaultDeadCameraName = "DeadCam";

    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private GameObject gameplayCamera;
    [SerializeField] private GameObject deadCamera;
    [SerializeField] private MainMenuMusicPlayer musicPlayer;

    [Header("Audio")]
    [SerializeField] private AudioClip deadCameraMusicClip;
    [SerializeField] [Range(0f, 1f)] private float deadCameraMusicVolume = 0.2f;

    private void Awake()
    {
        ResolveCameraReferences();

        if (musicPlayer == null)
        {
            musicPlayer = FindFirstObjectByType<MainMenuMusicPlayer>();
        }

        SetCameraState(gameplayCamera, true);
        SetCameraState(deadCamera, false);
        EnsureSingleAudioListener(gameplayCamera);
    }

    private void OnEnable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDied += SwitchToDeadCamera;
        }
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDied -= SwitchToDeadCamera;
        }
    }

    public void TriggerDeadCamera()
    {
        SwitchToDeadCamera();
    }

    private void SwitchToDeadCamera()
    {
        ResolveCameraReferences();
        DisableAllGameplayCamerasExcept(deadCamera);
        SetCameraState(gameplayCamera, false);
        SetCameraState(deadCamera, true);
        EnsureSingleAudioListener(deadCamera);

        if (musicPlayer != null && deadCameraMusicClip != null)
        {
            musicPlayer.FadeToClip(deadCameraMusicClip, deadCameraMusicVolume);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void ResolveCameraReferences()
    {
        if (gameplayCamera == null)
        {
            Camera mainCamera = Camera.main;

            if (mainCamera != null)
            {
                gameplayCamera = mainCamera.gameObject;
            }
            else
            {
                GameObject namedGameplayCamera = GameObject.Find(DefaultGameplayCameraName);

                if (namedGameplayCamera != null)
                {
                    gameplayCamera = namedGameplayCamera;
                }
            }
        }

        if (deadCamera == null)
        {
            GameObject namedDeadCamera = GameObject.Find(DefaultDeadCameraName);

            if (namedDeadCamera != null)
            {
                deadCamera = namedDeadCamera;
            }
        }
    }

    private void DisableAllGameplayCamerasExcept(GameObject allowedCameraObject)
    {
        Camera[] sceneCameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int i = 0; i < sceneCameras.Length; i++)
        {
            Camera cameraComponent = sceneCameras[i];

            if (cameraComponent == null)
                continue;

            GameObject cameraObject = cameraComponent.gameObject;
            bool isAllowedCamera = allowedCameraObject != null &&
                (cameraObject == allowedCameraObject || cameraObject.transform.IsChildOf(allowedCameraObject.transform));

            if (isAllowedCamera)
                continue;

            SetCameraState(cameraObject, false);
        }
    }

    private void SetCameraState(GameObject cameraObject, bool isActive)
    {
        if (cameraObject == null)
            return;

        AudioListener audioListener = cameraObject.GetComponentInChildren<AudioListener>(true);

        if (audioListener != null)
        {
            audioListener.enabled = isActive;
        }

        cameraObject.SetActive(isActive);
    }

    private void EnsureSingleAudioListener(GameObject preferredCameraObject)
    {
        AudioListener preferredListener = preferredCameraObject != null
            ? preferredCameraObject.GetComponentInChildren<AudioListener>(true)
            : null;

        AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int i = 0; i < listeners.Length; i++)
        {
            AudioListener listener = listeners[i];

            if (listener == null)
                continue;

            listener.enabled = listener == preferredListener;
        }
    }
}
