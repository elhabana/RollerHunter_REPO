using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class GameOverMenuController
{
    private void LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("No scene name is configured for this button.");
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
        IsGameOverVisible = false;

        if (isGameplayScene)
        {
            if (!isLoadingScene)
            {
                StartCoroutine(LoadGameplaySceneAsync(sceneName));
            }

            return;
        }

        CleanupGameplayBeforeSceneLoad();
        SceneManager.LoadScene(sceneName);
    }

    private void CleanupGameplayBeforeSceneLoad()
    {
        WaveSpawner[] waveSpawners = FindObjectsByType<WaveSpawner>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        for (int i = 0; i < waveSpawners.Length; i++)
        {
            if (waveSpawners[i] != null)
            {
                waveSpawners[i].AbortGameplayAndClearEnemies();
            }
        }

        RuntimePrefabPool.ClearAll();
    }

    private IEnumerator LoadGameplaySceneAsync(string sceneName)
    {
        isLoadingScene = true;
        loadingPanel = ResolveLoadingPanel();

        if (loadingPanel == null)
        {
            loadingPanel = UILoading.CreateRuntimeOverlay(loadingMessage);
        }

        loadingPanel.BeginPersistentTransition(loadingMessage);
        loadingPanel.SetProgress(0f);
        yield return null;

        RuntimePrefabPool.ClearAll();
        loadingPanel.SetProgress(0.05f);
        yield return null;

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);

        if (loadOperation == null)
        {
            Debug.LogWarning("Could not start async gameplay reload.");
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
        if (CanShowLoadingPanel(loadingPanel))
            return loadingPanel;

        UILoading cameraLoadingPanel = FindLoadingPanelInMainCamera();
        if (CanShowLoadingPanel(cameraLoadingPanel))
        {
            loadingPanel = cameraLoadingPanel;
            return loadingPanel;
        }

        UILoading anyLoadingPanel = GameplayReferenceCache.FindFirst<UILoading>();
        if (CanShowLoadingPanel(anyLoadingPanel))
        {
            loadingPanel = anyLoadingPanel;
            return loadingPanel;
        }

        loadingPanel = null;
        return loadingPanel;
    }

    private static bool CanShowLoadingPanel(UILoading candidate)
    {
        return candidate != null && candidate.gameObject.activeInHierarchy;
    }

    private static UILoading FindLoadingPanelInMainCamera()
    {
        Camera mainCamera = Camera.main;

        if (mainCamera != null)
        {
            UILoading loadingInMainCamera = mainCamera.GetComponentInChildren<UILoading>(true);

            if (loadingInMainCamera != null)
                return loadingInMainCamera;
        }

        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int i = 0; i < cameras.Length; i++)
        {
            Camera candidate = cameras[i];

            if (candidate == null || !IsMainCameraName(candidate.name))
                continue;

            UILoading loadingInCamera = candidate.GetComponentInChildren<UILoading>(true);

            if (loadingInCamera != null)
                return loadingInCamera;
        }

        return null;
    }

    private static bool IsMainCameraName(string cameraName)
    {
        if (string.IsNullOrWhiteSpace(cameraName))
            return false;

        string normalizedName = cameraName.Replace(" ", string.Empty).ToLowerInvariant();
        return normalizedName == "maincamera";
    }
}
