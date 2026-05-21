using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuOptions : MonoBehaviour
{
    public static bool IsGameplayOptionsOpen { get; private set; }
    public static bool WasEscapeHandledThisFrame => lastEscapeHandledFrame == Time.frameCount;

    private static int lastEscapeHandledFrame = -1;
    private const string MainMenuSceneName = "MainMenu";
    private const string GameplaySceneName = "Gameplay";
    private const string MainMenuObjectName = "MainMenu";
    private const string OptionsPanelObjectName = "OptionsPanel";

    public static bool TryOpenGameplayOptionsMenu(Transform preferredRoot = null)
    {
        if (SceneManager.GetActiveScene().name != GameplaySceneName)
            return false;

        MainMenuOptions optionsController = ResolveGameplayOptionsController(preferredRoot);

        if (optionsController == null)
            return false;

        MarkEscapeHandledThisFrame();
        optionsController.OpenOptionsMenu();
        return true;
    }

    [SerializeField] private bool enableEscapeToggle = true;
    [SerializeField] private bool pauseGameplayWhileOpen;

    public GameObject optionsMenu;
    public GameObject mainMenu;

    private bool hasStoredGameplayState;
    private float previousTimeScale = 1f;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLockMode;

    private bool ShouldPauseGameplay => pauseGameplayWhileOpen || IsGameplayScene();

    private void Awake()
    {
        ResolveMissingReferences();
        SyncGameplayOptionsState(false);
    }

    private void OnEnable()
    {
        ResolveMissingReferences();

        if (ShouldPauseGameplay && IsOptionsMenuOpen())
        {
            StoreGameplayStateIfNeeded();
            Time.timeScale = 0f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        if (IsOptionsMenuOpen())
        {
            ConfigureOptionsPanelControls();
        }

        SyncGameplayOptionsState(IsOptionsMenuOpen());
    }

    private void OnDisable()
    {
        if (IsGameplayOptionsOpen && ShouldPauseGameplay)
        {
            RestoreGameplayState();
        }

        SyncGameplayOptionsState(false);
    }

    private void Update()
    {
        if (!enableEscapeToggle || !Input.GetKeyDown(KeyCode.Escape))
            return;

        MarkEscapeHandledThisFrame();
        ToggleOptionsMenu();
    }

    public void OpenOptionsMenu()
    {
        ResolveMissingReferences();

        if (optionsMenu != null)
        {
            optionsMenu.SetActive(true);
            ConfigureOptionsPanelControls();
        }

        if (mainMenu != null)
        {
            mainMenu.SetActive(false);
        }

        if (ShouldPauseGameplay)
        {
            StoreGameplayStateIfNeeded();
            Time.timeScale = 0f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        SyncGameplayOptionsState(true);
    }

    public void OpenMainMenu()
    {
        ResolveMissingReferences();

        if (optionsMenu != null)
        {
            optionsMenu.SetActive(false);
        }

        if (mainMenu != null)
        {
            mainMenu.SetActive(true);
        }

        if (ShouldPauseGameplay)
        {
            RestoreGameplayState();
        }

        SyncGameplayOptionsState(false);
    }

    public void CloseOptionsMenu()
    {
        OpenMainMenu();
    }

    public void ToggleOptionsMenu()
    {
        if (IsOptionsMenuOpen())
        {
            OpenMainMenu();
        }
        else
        {
            OpenOptionsMenu();
        }
    }

    private void ResolveMissingReferences()
    {
        if (optionsMenu == null)
        {
            optionsMenu = IsGameplayScene()
                ? ResolveSceneObjectByName(OptionsPanelObjectName) ?? gameObject
                : gameObject;
        }

        if (mainMenu == null && SceneManager.GetActiveScene().name == MainMenuSceneName)
        {
            GameObject mainMenuObject = GameObject.Find(MainMenuObjectName);

            if (mainMenuObject != null && mainMenuObject != optionsMenu)
            {
                mainMenu = mainMenuObject;
            }
        }
    }

    private bool IsOptionsMenuOpen()
    {
        return optionsMenu != null && optionsMenu.activeSelf;
    }

    private bool IsGameplayScene()
    {
        return SceneManager.GetActiveScene().name == GameplaySceneName;
    }

    private void StoreGameplayStateIfNeeded()
    {
        if (hasStoredGameplayState)
            return;

        previousTimeScale = Time.timeScale;
        previousCursorVisible = Cursor.visible;
        previousCursorLockMode = Cursor.lockState;

        if (Input.GetKeyDown(KeyCode.Escape) && IsGameplayScene())
        {
            previousCursorVisible = false;
            previousCursorLockMode = CursorLockMode.Locked;
        }

        hasStoredGameplayState = true;
    }

    private void RestoreGameplayState()
    {
        if (!hasStoredGameplayState)
            return;

        Time.timeScale = previousTimeScale;
        Cursor.visible = previousCursorVisible;
        Cursor.lockState = previousCursorLockMode;
        hasStoredGameplayState = false;
    }

    private void SyncGameplayOptionsState(bool isOpen)
    {
        if (!ShouldPauseGameplay)
            return;

        IsGameplayOptionsOpen = isOpen;
    }

    private static void MarkEscapeHandledThisFrame()
    {
        lastEscapeHandledFrame = Time.frameCount;
    }

    private static MainMenuOptions ResolveGameplayOptionsController(Transform preferredRoot)
    {
        MainMenuOptions preferredController = ResolveGameplayOptionsControllerInRoot(preferredRoot);

        if (preferredController != null)
        {
            return preferredController;
        }

        MainMenuOptions[] controllers = Object.FindObjectsByType<MainMenuOptions>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        MainMenuOptions fallbackController = null;

        for (int i = 0; i < controllers.Length; i++)
        {
            MainMenuOptions controller = controllers[i];

            if (controller == null)
                continue;

            controller.ResolveMissingReferences();

            if (controller.optionsMenu != null && controller.optionsMenu.name == OptionsPanelObjectName)
            {
                return controller;
            }

            if (controller.gameObject.name == OptionsPanelObjectName)
            {
                return controller;
            }

            fallbackController ??= controller;
        }

        GameObject optionsPanel = ResolveSceneObjectByName(OptionsPanelObjectName);

        if (optionsPanel != null)
        {
            MainMenuOptions controller = optionsPanel.GetComponent<MainMenuOptions>();

            if (controller == null)
            {
                controller = optionsPanel.AddComponent<MainMenuOptions>();
            }

            controller.optionsMenu = optionsPanel;
            controller.ConfigureOptionsPanelControls();
            return controller;
        }

        return fallbackController;
    }

    private static MainMenuOptions ResolveGameplayOptionsControllerInRoot(Transform preferredRoot)
    {
        if (preferredRoot == null)
            return null;

        GameObject optionsPanel = GameplayReferenceCache.FindChildObjectByName(preferredRoot.gameObject, OptionsPanelObjectName);

        if (optionsPanel != null)
        {
            MainMenuOptions controller = optionsPanel.GetComponent<MainMenuOptions>();

            if (controller == null)
            {
                controller = optionsPanel.AddComponent<MainMenuOptions>();
            }

            controller.optionsMenu = optionsPanel;
            controller.ConfigureOptionsPanelControls();
            return controller;
        }

        MainMenuOptions[] childControllers = preferredRoot.GetComponentsInChildren<MainMenuOptions>(true);

        for (int i = 0; i < childControllers.Length; i++)
        {
            MainMenuOptions controller = childControllers[i];

            if (controller == null)
                continue;

            controller.ResolveMissingReferences();

            if (controller.optionsMenu != null && controller.optionsMenu.name == OptionsPanelObjectName)
            {
                return controller;
            }

            if (controller.gameObject.name == OptionsPanelObjectName)
            {
                return controller;
            }
        }

        return null;
    }

    private static GameObject ResolveSceneObjectByName(string objectName)
    {
        GameObject sceneObject = GameplayReferenceCache.FindSceneObjectByName(objectName);

        if (sceneObject != null)
            return sceneObject;

        Transform[] transforms = Object.FindObjectsByType<Transform>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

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

    private void ConfigureOptionsPanelControls()
    {
        if (optionsMenu == null)
            return;

        OptionsPanelControls panelControls = optionsMenu.GetComponent<OptionsPanelControls>();

        if (panelControls == null)
        {
            panelControls = optionsMenu.AddComponent<OptionsPanelControls>();
        }

        panelControls.Initialize(this);
    }

}
