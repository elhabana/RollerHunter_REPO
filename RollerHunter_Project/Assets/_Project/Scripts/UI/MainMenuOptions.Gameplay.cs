using UnityEngine;
using UnityEngine.SceneManagement;

public partial class MainMenuOptions
{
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
}
