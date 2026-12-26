using UnityEngine;

public partial class GameOverMenuController
{
    private void Awake()
    {
        IsGameOverVisible = false;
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
        Debug.Log("Quitting game...");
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
        IsGameOverVisible = true;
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
}
