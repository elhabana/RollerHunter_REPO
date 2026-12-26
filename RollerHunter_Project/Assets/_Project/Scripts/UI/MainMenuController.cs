using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string gameplaySceneName = "Gameplay";
    [SerializeField] private UILoading loadingPanel;

    [Header("Loading")]
    [SerializeField] private string loadingMessage = "Loading";
    [SerializeField] [Range(0.1f, 0.9f)] private float sceneLoadProgressShare = 0.65f;

    [Header("Player")]
    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private MainMenuPlayerNameInput playerNameInputController;
    [SerializeField] private GameObject playerNameLabelObject;
    [SerializeField] private GameObject playerNameInputObject;

    private bool isLoadingGameplay;

    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (loadingPanel == null)
        {
            loadingPanel = GameplayReferenceCache.GetLoadingPanel();
        }

        ResolvePlayerNameInput();
    }

    public void PlayGame()
    {
        if (isLoadingGameplay)
            return;

        SavePlayerName();

        if (string.IsNullOrWhiteSpace(gameplaySceneName))
        {
            Debug.LogWarning("No gameplay scene is configured in MainMenuController.");
            return;
        }

        StartCoroutine(LoadGameplayAsyncCoroutine());
    }

    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Quitting game...");
    }

    private System.Collections.IEnumerator LoadGameplayAsyncCoroutine()
    {
        isLoadingGameplay = true;
        CameraController.CaptureMouseOnNextSceneLoad = true;
        Time.timeScale = 1f;

        loadingPanel = ResolveLoadingPanel();

        if (loadingPanel == null)
        {
            Debug.LogWarning("MainMenuController could not find UILoading in the scene. Gameplay will load without showing a loading panel.", this);

            CleanupPreviousGameplayRuntimeState();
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
        yield return null;

        CleanupPreviousGameplayRuntimeState();
        loadingPanel.SetProgress(0.05f);
        yield return null;

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(gameplaySceneName, LoadSceneMode.Single);

        if (loadOperation == null)
        {
            Debug.LogWarning("Could not start async loading for the gameplay scene.");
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

    private void CleanupPreviousGameplayRuntimeState()
    {
        RuntimePrefabPool.ClearAll();
    }

    private UILoading ResolveLoadingPanel()
    {
        if (loadingPanel != null)
            return loadingPanel;

        loadingPanel = GameplayReferenceCache.GetLoadingPanel();
        return loadingPanel;
    }

    private void ResolvePlayerNameInput()
    {
        if (playerNameLabelObject == null)
        {
            GameObject nameScoreObject = GameplayReferenceCache.FindSceneObjectByName("NameScore");

            if (nameScoreObject != null)
            {
                playerNameLabelObject = nameScoreObject;
            }
        }

        if (playerNameInputController == null)
        {
            playerNameInputController = GetComponent<MainMenuPlayerNameInput>() ??
                GetComponentInChildren<MainMenuPlayerNameInput>(true) ??
                GameplayReferenceCache.FindFirst<MainMenuPlayerNameInput>();
        }

        if (playerNameInput == null)
        {
            playerNameInput = GetComponentInChildren<TMP_InputField>(true) ??
                GameplayReferenceCache.FindFirst<TMP_InputField>();
        }

        if (playerNameInputController == null && playerNameInput != null)
        {
            playerNameInputController = playerNameInput.GetComponent<MainMenuPlayerNameInput>();

            if (playerNameInputController == null)
            {
                playerNameInputController = playerNameInput.gameObject.AddComponent<MainMenuPlayerNameInput>();
            }
        }

        if (playerNameInputObject == null && playerNameInput != null)
        {
            playerNameInputObject = playerNameInput.gameObject;
        }
    }

    private void SavePlayerName()
    {
        ResolvePlayerNameInput();

        if (playerNameInputController != null)
        {
            playerNameInputController.SaveCurrentName();
            return;
        }

        PlayerProfileStore.SavePlayerName(playerNameInput != null ? playerNameInput.text : string.Empty);
    }

    private void HidePlayerNameUI()
    {
        ResolvePlayerNameInput();

        if (playerNameLabelObject != null)
        {
            playerNameLabelObject.SetActive(false);
        }

        if (playerNameInputObject != null)
        {
            playerNameInputObject.SetActive(false);
        }
    }
}
