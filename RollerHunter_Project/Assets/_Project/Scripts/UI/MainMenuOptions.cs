using UnityEngine;

public partial class MainMenuOptions : MonoBehaviour
{
    public static bool IsGameplayOptionsOpen { get; private set; }
    public static bool WasEscapeHandledThisFrame => lastEscapeHandledFrame == Time.frameCount;

    private static int lastEscapeHandledFrame = -1;
    private const string MainMenuSceneName = "MainMenu";
    private const string GameplaySceneName = "Gameplay";
    private const string MainMenuObjectName = "MainMenu";
    private const string OptionsPanelObjectName = "OptionsPanel";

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

        if (ShouldPauseGameplay)
        {
            RestoreGameplayState();
        }

        if (optionsMenu != null)
        {
            optionsMenu.SetActive(false);
        }

        if (mainMenu != null)
        {
            mainMenu.SetActive(true);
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

        if (IsGameplayScene())
        {
            CameraController cameraController = GameplayReferenceCache.GetCameraController();

            if (cameraController != null)
            {
                cameraController.CaptureMouseForGameplay();
            }
            else
            {
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;
            }

            hasStoredGameplayState = false;
            return;
        }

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
}
