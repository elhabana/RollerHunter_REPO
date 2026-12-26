using UnityEngine;
using UnityEngine.SceneManagement;

public partial class MainMenuOptions
{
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
