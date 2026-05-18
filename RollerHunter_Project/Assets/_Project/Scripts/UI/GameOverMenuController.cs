using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverMenuController : MonoBehaviour
{
    private const string DefaultGameplayCameraName = "MainCamera";
    private const string DefaultDeadCameraName = "DeadCam";

    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerDeathCameraSwitch playerDeathCameraSwitch;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private PlayerDash playerDash;
    [SerializeField] private WeaponShooter weaponShooter;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private ScoreManager scoreManager;
    [SerializeField] private LeaderboardScrollViewUI leaderboardScrollViewUI;
    [SerializeField] private UILoading loadingPanel;

    [Header("Scenes")]
    [SerializeField] private string gameplaySceneName = "Gameplay";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Loading")]
    [SerializeField] private string loadingMessage = "Cargando...";
    [SerializeField] [Range(0.1f, 0.9f)] private float sceneLoadProgressShare = 0.65f;

    [Header("Behavior")]
    [SerializeField] private bool pauseGameOnPlayerDeath = false;
    [SerializeField] private bool pauseGameOnExternalGameOver = false;
    [SerializeField] private bool destroyPlayerOnGameOver = true;

    private bool hasShownGameOver;
    private bool isSubscribedToPlayerDeath;
    private bool isLoadingScene;

    private void Awake()
    {
        ResolvePlayerReferences();
        EnsureDeathCameraSwitchReference();

        Time.timeScale = 1f;
    }

    private void OnEnable()
    {
        ResolvePlayerReferences();
        SubscribeToPlayerDeath();
    }

    private void OnDisable()
    {
        UnsubscribeFromPlayerDeath();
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

    public void ShowGameOverFromPlayerDeathEvent()
    {
        ShowGameOver(pauseGameOnPlayerDeath);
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
        ResolvePlayerReferences();
        SaveFinalScore();
        HideGameplayScoreText();
        DisablePlayerGameplay();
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

        RefreshLeaderboardUI();
        DestroyPlayerAfterCameraSwitch();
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

    private void EnsureDeathCameraSwitchReference()
    {
        if (playerDeathCameraSwitch != null)
            return;

        if (playerHealth != null)
        {
            playerDeathCameraSwitch = playerHealth.GetComponent<PlayerDeathCameraSwitch>() ??
                playerHealth.GetComponentInParent<PlayerDeathCameraSwitch>() ??
                playerHealth.GetComponentInChildren<PlayerDeathCameraSwitch>(true);
        }

        if (playerDeathCameraSwitch != null)
            return;

        playerDeathCameraSwitch = GameplayReferenceCache.FindFirst<PlayerDeathCameraSwitch>();
    }

    private void ResolvePlayerReferences()
    {
        if (playerHealth == null)
        {
            playerHealth = GetComponent<PlayerHealth>() ??
                GetComponentInParent<PlayerHealth>() ??
                GetComponentInChildren<PlayerHealth>(true);
        }

        if (playerHealth == null)
        {
            Transform root = transform.root;

            if (root != null)
            {
                playerHealth = root.GetComponentInChildren<PlayerHealth>(true);
            }
        }

        if (playerHealth == null)
        {
            playerHealth = GameplayReferenceCache.GetPlayerHealth();
        }

        if (playerHealth == null)
            return;

        if (playerMovement == null)
        {
            playerMovement = playerHealth.GetComponent<PlayerMovement>() ??
                playerHealth.GetComponentInParent<PlayerMovement>() ??
                playerHealth.GetComponentInChildren<PlayerMovement>(true);
        }

        if (playerCombat == null)
        {
            playerCombat = playerHealth.GetComponent<PlayerCombat>() ??
                playerHealth.GetComponentInParent<PlayerCombat>() ??
                playerHealth.GetComponentInChildren<PlayerCombat>(true);
        }

        if (playerDash == null)
        {
            playerDash = playerHealth.GetComponent<PlayerDash>() ??
                playerHealth.GetComponentInParent<PlayerDash>() ??
                playerHealth.GetComponentInChildren<PlayerDash>(true);
        }

        if (weaponShooter == null)
        {
            weaponShooter = playerHealth.GetComponent<WeaponShooter>() ??
                playerHealth.GetComponentInParent<WeaponShooter>() ??
                playerHealth.GetComponentInChildren<WeaponShooter>(true);
        }

        if (cameraController == null)
        {
            cameraController = playerHealth.GetComponent<CameraController>() ??
                playerHealth.GetComponentInParent<CameraController>() ??
                playerHealth.GetComponentInChildren<CameraController>(true);
        }

        if (scoreManager == null)
        {
            scoreManager = GameplayReferenceCache.GetScoreManager() ??
                playerHealth.GetComponent<ScoreManager>() ??
                playerHealth.GetComponentInParent<ScoreManager>() ??
                playerHealth.GetComponentInChildren<ScoreManager>(true) ??
                GameplayReferenceCache.FindFirst<ScoreManager>();
        }
    }

    private void SubscribeToPlayerDeath()
    {
        if (isSubscribedToPlayerDeath || playerHealth == null)
            return;

        playerHealth.OnDied += ShowGameOverFromPlayerDeath;
        isSubscribedToPlayerDeath = true;
    }

    private void UnsubscribeFromPlayerDeath()
    {
        if (!isSubscribedToPlayerDeath || playerHealth == null)
            return;

        playerHealth.OnDied -= ShowGameOverFromPlayerDeath;
        isSubscribedToPlayerDeath = false;
    }

    private void ForceDeadCameraFallback()
    {
        GameObject deadCameraObject = playerDeathCameraSwitch != null
            ? playerDeathCameraSwitch.DeadCamera
            : null;

        if (deadCameraObject == null)
        {
            deadCameraObject = GameplayReferenceCache.FindSceneObjectByName(DefaultDeadCameraName);
        }

        Camera[] sceneCameras = playerHealth != null && playerHealth.transform.root != null
            ? playerHealth.transform.root.GetComponentsInChildren<Camera>(true)
            : FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);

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
            GameObject gameplayCameraObject = playerDeathCameraSwitch != null
                ? playerDeathCameraSwitch.GameplayCamera
                : null;

            if (gameplayCameraObject == null)
            {
                gameplayCameraObject = GameplayReferenceCache.FindSceneObjectByName(DefaultGameplayCameraName);
            }

            if (gameplayCameraObject != null)
            {
                gameplayCameraObject.SetActive(false);
            }
        }
    }

    private void DisablePlayerGameplay()
    {
        if (playerMovement != null)
        {
            Rigidbody playerRigidbody = playerMovement.GetComponent<Rigidbody>();

            if (playerRigidbody != null)
            {
                playerRigidbody.linearVelocity = Vector3.zero;
                playerRigidbody.angularVelocity = Vector3.zero;
            }

            playerMovement.enabled = false;
        }

        if (playerCombat != null)
        {
            playerCombat.enabled = false;
        }

        if (playerDash != null)
        {
            playerDash.enabled = false;
        }

        if (weaponShooter != null)
        {
            weaponShooter.SetAiming(false);
            weaponShooter.enabled = false;
        }

        if (cameraController != null)
        {
            cameraController.enabled = false;
        }
    }

    private void DestroyPlayerAfterCameraSwitch()
    {
        ResolvePlayerReferences();

        if (playerHealth == null)
            return;

        bool shouldDestroyPlayer = destroyPlayerOnGameOver || playerHealth.DestroyOnDeath;

        if (!shouldDestroyPlayer)
            return;

        playerHealth.DestroyPlayerObject();
    }

    private void SaveFinalScore()
    {
        if (scoreManager == null)
        {
            scoreManager = GameplayReferenceCache.GetScoreManager();
        }

        if (scoreManager != null)
        {
            scoreManager.SaveFinalScore();
        }
    }

    private void HideGameplayScoreText()
    {
        if (scoreManager == null)
        {
            scoreManager = GameplayReferenceCache.GetScoreManager();
        }

        if (scoreManager != null)
        {
            scoreManager.HideScoreText();
        }
    }

    private void RefreshLeaderboardUI()
    {
        if (leaderboardScrollViewUI == null)
        {
            leaderboardScrollViewUI = GameplayReferenceCache.FindFirst<LeaderboardScrollViewUI>();
        }

        if (leaderboardScrollViewUI == null)
        {
            GameObject panelScore = GameplayReferenceCache.FindSceneObjectByName("Panel_Score");

            if (panelScore != null)
            {
                leaderboardScrollViewUI = panelScore.GetComponent<LeaderboardScrollViewUI>();

                if (leaderboardScrollViewUI == null)
                {
                    leaderboardScrollViewUI = panelScore.AddComponent<LeaderboardScrollViewUI>();
                }
            }
        }

        if (leaderboardScrollViewUI != null)
        {
            leaderboardScrollViewUI.Refresh();
        }
    }
}
