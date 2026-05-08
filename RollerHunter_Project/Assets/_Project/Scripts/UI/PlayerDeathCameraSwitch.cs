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
    }

    private void Start()
    {
        if (deadCamera != null)
        {
            deadCamera.SetActive(false);
        }

        if (gameplayCamera != null)
        {
            gameplayCamera.SetActive(true);
        }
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
        if (gameplayCamera != null)
        {
            gameplayCamera.SetActive(false);
        }

        if (deadCamera != null)
        {
            deadCamera.SetActive(true);
        }

        if (musicPlayer != null && deadCameraMusicClip != null)
        {
            musicPlayer.FadeToClip(deadCameraMusicClip, deadCameraMusicVolume);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
