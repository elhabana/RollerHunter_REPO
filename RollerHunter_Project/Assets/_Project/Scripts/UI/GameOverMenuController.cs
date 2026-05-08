using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverMenuController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;

    [Header("Scenes")]
    [SerializeField] private string gameplaySceneName = "Gameplay";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Behavior")]
    [SerializeField] private bool pauseGameOnDeath = true;

    private bool hasShownGameOver;

    private void Awake()
    {
        Time.timeScale = 1f;
    }

    private void OnEnable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDied += ShowGameOver;
        }
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDied -= ShowGameOver;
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

    private void ShowGameOver()
    {
        if (hasShownGameOver)
            return;

        hasShownGameOver = true;

        if (pauseGameOnDeath)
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
}
