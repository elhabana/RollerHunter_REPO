using UnityEngine;
using UnityEngine.UI;

public partial class OptionsPanelControls
{
    private void BringPanelToFront()
    {
        transform.SetAsLastSibling();
        ResolveOptionsCanvas();
        CopyParentCanvasSettings();

        optionsCanvas.overrideSorting = true;
        optionsCanvas.sortingOrder = OptionsSortingOrder;

        if (GetComponent<GraphicRaycaster>() == null)
        {
            gameObject.AddComponent<GraphicRaycaster>();
        }

        ResolveOptionsCanvasGroup();
        optionsCanvasGroup.alpha = 1f;
        optionsCanvasGroup.interactable = true;
        optionsCanvasGroup.blocksRaycasts = true;
    }

    private void CloseOptionsPanel()
    {
        if (menuOptions == null)
        {
            menuOptions = GetComponent<MainMenuOptions>() ??
                GetComponentInParent<MainMenuOptions>(true);
        }

        if (menuOptions != null)
        {
            menuOptions.CloseOptionsMenu();
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private void HandleExitButtonPressed()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameplaySceneName)
        {
            LoadMainMenuScene();
            return;
        }

        CloseOptionsPanel();
    }

    private void LoadMainMenuScene()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        CleanupGameplayBeforeMainMenuLoad();
        UnityEngine.SceneManagement.SceneManager.LoadScene(MainMenuSceneName);
    }

    private void CleanupGameplayBeforeMainMenuLoad()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != GameplaySceneName)
            return;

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
    }

    private void ResolveOptionsCanvas()
    {
        if (optionsCanvas == null)
        {
            optionsCanvas = GetComponent<Canvas>();
        }

        if (optionsCanvas == null)
        {
            optionsCanvas = gameObject.AddComponent<Canvas>();
        }
    }

    private void ResolveOptionsCanvasGroup()
    {
        if (optionsCanvasGroup == null)
        {
            optionsCanvasGroup = GetComponent<CanvasGroup>();
        }

        if (optionsCanvasGroup == null)
        {
            optionsCanvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    private void CopyParentCanvasSettings()
    {
        Canvas parentCanvas = transform.parent != null
            ? transform.parent.GetComponentInParent<Canvas>()
            : null;

        if (parentCanvas == null)
            return;

        optionsCanvas.renderMode = parentCanvas.renderMode;
        optionsCanvas.worldCamera = parentCanvas.worldCamera;
        optionsCanvas.planeDistance = parentCanvas.planeDistance;
        optionsCanvas.sortingLayerID = parentCanvas.sortingLayerID;
    }
}
