using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameplayReferenceCache
{
    private static bool subscribedToSceneChanges;
    private static Camera activeCamera;
    private static CameraController cameraController;
    private static PlayerHealth playerHealth;
    private static UILoading loadingPanel;
    private static ScoreManager scoreManager;
    private static MainMenuMusicPlayer musicPlayer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
        subscribedToSceneChanges = false;
        Clear();
    }

    public static void Clear()
    {
        activeCamera = null;
        cameraController = null;
        playerHealth = null;
        loadingPanel = null;
        scoreManager = null;
        musicPlayer = null;
    }

    public static Camera GetActiveCamera()
    {
        EnsureSubscribed();

        if (activeCamera != null && activeCamera.isActiveAndEnabled)
            return activeCamera;

        CameraController controller = GetCameraController();

        if (controller != null)
        {
            Camera controllerCamera = controller.GetComponentInChildren<Camera>(true);

            if (controllerCamera != null && controllerCamera.isActiveAndEnabled)
            {
                activeCamera = controllerCamera;
                return activeCamera;
            }
        }

        Camera mainCamera = Camera.main;

        if (mainCamera != null && mainCamera.isActiveAndEnabled)
        {
            activeCamera = mainCamera;
            return activeCamera;
        }

        Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null && cameras[i].isActiveAndEnabled)
            {
                activeCamera = cameras[i];
                return activeCamera;
            }
        }

        return null;
    }

    public static CameraController GetCameraController()
    {
        EnsureSubscribed();

        if (cameraController != null)
            return cameraController;

        cameraController = Object.FindFirstObjectByType<CameraController>(FindObjectsInactive.Include);
        return cameraController;
    }

    public static PlayerHealth GetPlayerHealth()
    {
        EnsureSubscribed();

        if (playerHealth != null)
            return playerHealth;

        playerHealth = Object.FindFirstObjectByType<PlayerHealth>(FindObjectsInactive.Include);
        return playerHealth;
    }

    public static UILoading GetLoadingPanel()
    {
        EnsureSubscribed();

        if (loadingPanel != null)
            return loadingPanel;

        loadingPanel = UILoading.ResolveActiveInstance();
        return loadingPanel;
    }

    public static ScoreManager GetScoreManager()
    {
        EnsureSubscribed();

        if (scoreManager != null)
            return scoreManager;

        scoreManager = ScoreManager.instance ?? Object.FindFirstObjectByType<ScoreManager>(FindObjectsInactive.Include);
        return scoreManager;
    }

    public static MainMenuMusicPlayer GetMusicPlayer()
    {
        EnsureSubscribed();

        if (musicPlayer != null)
            return musicPlayer;

        musicPlayer = Object.FindFirstObjectByType<MainMenuMusicPlayer>(FindObjectsInactive.Include);
        return musicPlayer;
    }

    public static T FindFirst<T>(FindObjectsInactive inactive = FindObjectsInactive.Include) where T : Object
    {
        EnsureSubscribed();
        return Object.FindFirstObjectByType<T>(inactive);
    }

    public static GameObject FindSceneObjectByName(string objectName)
    {
        EnsureSubscribed();

        if (string.IsNullOrWhiteSpace(objectName))
            return null;

        Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int i = 0; i < transforms.Length; i++)
        {
            Transform candidate = transforms[i];

            if (candidate != null && candidate.name == objectName)
            {
                return candidate.gameObject;
            }
        }

        return null;
    }

    public static GameObject FindChildObjectByName(GameObject root, string objectName)
    {
        if (root == null || string.IsNullOrWhiteSpace(objectName))
            return null;

        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < transforms.Length; i++)
        {
            Transform candidate = transforms[i];

            if (candidate != null && candidate.name == objectName)
            {
                return candidate.gameObject;
            }
        }

        return null;
    }

    private static void EnsureSubscribed()
    {
        if (subscribedToSceneChanges)
            return;

        SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
        SceneManager.activeSceneChanged += HandleActiveSceneChanged;
        subscribedToSceneChanges = true;
    }

    private static void HandleActiveSceneChanged(Scene previousScene, Scene nextScene)
    {
        Clear();
    }
}
