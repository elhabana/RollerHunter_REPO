using UnityEngine;

public partial class GameplayHudVisibility
{
    private static void SetGameplayIntroIconsActive(bool active)
    {
        for (int i = 0; i < RequiredGameplayIconNames.Length; i++)
        {
            GameObject iconObject = FindSceneObjectByExactName(RequiredGameplayIconNames[i]);

            if (iconObject != null && iconObject.activeSelf != active)
            {
                iconObject.SetActive(active);
            }
        }
    }

    private static GameObject FindSceneObjectByExactName(string objectName)
    {
        GameObject cachedObject = GameplayReferenceCache.FindSceneObjectByName(objectName);

        if (cachedObject != null)
            return cachedObject;

        Transform[] transforms = FindObjectsByType<Transform>(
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

    private static void SetGameplayCrosshairsActive(bool freeCrosshairActive, bool autoAimCrosshairActive)
    {
        for (int i = 0; i < GameplayCrosshairNames.Length; i++)
        {
            GameObject crosshairObject = FindSceneObjectByExactName(GameplayCrosshairNames[i]);

            if (crosshairObject == null)
                continue;

            bool active = crosshairObject.name == "Crosshair"
                ? freeCrosshairActive
                : autoAimCrosshairActive;

            if (crosshairObject.activeSelf != active)
            {
                crosshairObject.SetActive(active);
            }
        }
    }
}
