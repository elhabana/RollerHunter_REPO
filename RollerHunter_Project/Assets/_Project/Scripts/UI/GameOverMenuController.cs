using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverMenuController : MonoBehaviour
{
    private const string DefaultGameplayCameraName = "MainCamera";
    private const string DefaultDeadCameraName = "DeadCam";

    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerDeathCameraSwitch playerDeathCameraSwitch;

    [Header("Scenes")]
    [SerializeField] private string gameplaySceneName = "Gameplay";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Behavior")]
    [SerializeField] private bool pauseGameOnPlayerDeath = false;
    [SerializeField] private bool pauseGameOnExternalGameOver = false;

    private bool hasShownGameOver;

    private void Awake()
    {
        if (playerDeathCameraSwitch == null)
        {
            playerDeathCameraSwitch = FindFirstObjectByType<PlayerDeathCameraSwitch>(FindObjectsInactive.Include);
        }

        Time.timeScale = 1f;
    }

    private void OnEnable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDied += ShowGameOverFromPlayerDeath;
        }
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDied -= ShowGameOverFromPlayerDeath;
        }
    }

    public void RestartGameplay()
    {
        LoadScene(gameplaySceneName);
    }

    public void GoToMainMenu()
    {
        LoadScene(mainMenuSceneName);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();
        Debug.Log("Saliendo del juego...");
    }

    public void ShowGameOverFromExternal()
    {
        ShowGameOver(pauseGameOnExternalGameOver);
    }

    private void ShowGameOverFromPlayerDeath()
    {
        ShowGameOver(pauseGameOnPlayerDeath);
    }

    private void ShowGameOver(bool pauseGame)
    {
        if (hasShownGameOver)
            return;

        hasShownGameOver = true;
        EnsureDeathCameraSwitchReference();

        if (playerDeathCameraSwitch != null)
        {
            playerDeathCameraSwitch.TriggerDeadCamera();
        }
        else
        {
            ForceDeadCameraFallback();
        }

        if (pauseGame)
        {
            Time.timeScale = 0f;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("No hay nombre de escena configurado para este boton.");
            return;
        }

        bool isGameplayScene = sceneName == gameplaySceneName;

        if (isGameplayScene)
        {
            CameraController.CaptureMouseOnNextSceneLoad = false;
            CameraController.HideMouseOnNextSceneLoad = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    private void EnsureDeathCameraSwitchReference()
    {
        if (playerDeathCameraSwitch != null)
            return;

        playerDeathCameraSwitch = FindFirstObjectByType<PlayerDeathCameraSwitch>(FindObjectsInactive.Include);
    }

    private void ForceDeadCameraFallback()
    {
        GameObject deadCameraObject = GameObject.Find(DefaultDeadCameraName);
        Camera[] sceneCameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int i = 0; i < sceneCameras.Length; i++)
        {
            Camera cameraComponent = sceneCameras[i];

            if (cameraComponent == null)
                continue;

            GameObject cameraObject = cameraComponent.gameObject;
            bool isDeadCamera = deadCameraObject != null &&
                (cameraObject == deadCameraObject || cameraObject.transform.IsChildOf(deadCameraObject.transform));

            AudioListener audioListener = cameraObject.GetComponentInChildren<AudioListener>(true);

            if (audioListener != null)
            {
                audioListener.enabled = isDeadCamera;
            }

            cameraObject.SetActive(isDeadCamera);
        }

        if (deadCameraObject == null)
        {
            GameObject gameplayCameraObject = GameObject.Find(DefaultGameplayCameraName);

            if (gameplayCameraObject != null)
            {
                gameplayCameraObject.SetActive(false);
            }
        }
    }
}
