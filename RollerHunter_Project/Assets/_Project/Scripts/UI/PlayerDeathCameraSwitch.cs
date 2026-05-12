using UnityEngine;

public class PlayerDeathCameraSwitch : MonoBehaviour
{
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

    private void SwitchToDeadCamera()
    {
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
