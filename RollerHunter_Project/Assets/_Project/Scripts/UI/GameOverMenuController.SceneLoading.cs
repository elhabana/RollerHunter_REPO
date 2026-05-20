using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class GameOverMenuController
{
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
            CameraController.CaptureMouseOnNextSceneLoad = true;
            CameraController.HideMouseOnNextSceneLoad = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false;
        }

        Time.timeScale = 1f;

        if (isGameplayScene)
        {
            if (!isLoadingScene)
            {
                StartCoroutine(LoadGameplaySceneAsync(sceneName));
            }

            return;
        }

        SceneManager.LoadScene(sceneName);
    }

    private IEnumerator LoadGameplaySceneAsync(string sceneName)
    {
        isLoadingScene = true;
        loadingPanel = ResolveLoadingPanel();

        if (loadingPanel == null)
        {
            AsyncOperation fallbackOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);

            while (fallbackOperation != null && !fallbackOperation.isDone)
            {
                yield return null;
            }

            isLoadingScene = false;
            yield break;
        }

        loadingPanel.BeginPersistentTransition(loadingMessage);
        loadingPanel.SetProgress(0f);

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);

        if (loadOperation == null)
        {
            Debug.LogWarning("No se pudo iniciar la recarga async de gameplay.");
            loadingPanel.HideAndReleasePersistentTransition();
            isLoadingScene = false;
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

        isLoadingScene = false;
    }

    private UILoading ResolveLoadingPanel()
    {
        if (loadingPanel != null)
            return loadingPanel;

        loadingPanel = GameplayReferenceCache.GetLoadingPanel();
        return loadingPanel;
    }
}
