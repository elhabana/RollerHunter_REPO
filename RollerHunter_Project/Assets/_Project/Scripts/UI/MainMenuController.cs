using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string gameplaySceneName = "Gameplay";
    [SerializeField] private UILoading loadingPanel;

    [Header("Loading")]
    [SerializeField] private string loadingMessage = "Cargando...";
    [SerializeField] [Range(0.1f, 0.9f)] private float sceneLoadProgressShare = 0.65f;

    private bool isLoadingGameplay;

    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (loadingPanel == null)
        {
            loadingPanel = UILoading.ResolveActiveInstance();
        }
    }

    public void PlayGame()
    {
        if (isLoadingGameplay)
            return;

        if (string.IsNullOrWhiteSpace(gameplaySceneName))
        {
            Debug.LogWarning("No hay escena de gameplay configurada en MainMenuController.");
            return;
        }

        StartCoroutine(LoadGameplayAsyncCoroutine());
    }

    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Saliendo del juego...");
    }

    private System.Collections.IEnumerator LoadGameplayAsyncCoroutine()
    {
        isLoadingGameplay = true;
        CameraController.CaptureMouseOnNextSceneLoad = true;
        Time.timeScale = 1f;

        loadingPanel = ResolveLoadingPanel();

        if (loadingPanel == null)
        {
            Debug.LogWarning("MainMenuController no encuentra UILoading en la escena. Se cargara Gameplay sin mostrar panel de carga.", this);

            AsyncOperation fallbackOperation = SceneManager.LoadSceneAsync(gameplaySceneName, LoadSceneMode.Single);

            while (fallbackOperation != null && !fallbackOperation.isDone)
            {
                yield return null;
            }

            isLoadingGameplay = false;
            yield break;
        }

        loadingPanel.BeginPersistentTransition(loadingMessage);
        loadingPanel.SetProgress(0f);

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(gameplaySceneName, LoadSceneMode.Single);

        if (loadOperation == null)
        {
            Debug.LogWarning("No se pudo iniciar la carga async de la escena de gameplay.");
            loadingPanel.HideAndReleasePersistentTransition();
            isLoadingGameplay = false;
            yield break;
        }

        loadOperation.allowSceneActivation = false;

        while (loadOperation.progress < 0.9f)
        {
            float normalizedProgress = Mathf.Clamp01(loadOperation.progress / 0.9f);
            loadingPanel.SetProgress(normalizedProgress * sceneLoadProgressShare);
            yield return null;
        }

        loadingPanel.SetProgress(sceneLoadProgressShare);
        loadOperation.allowSceneActivation = true;

        while (!loadOperation.isDone)
        {
            yield return null;
        }

        isLoadingGameplay = false;
    }

    private UILoading ResolveLoadingPanel()
    {
        if (loadingPanel != null)
            return loadingPanel;

        loadingPanel = UILoading.ResolveActiveInstance();
        return loadingPanel;
    }
}
