using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameplayHudVisibility : MonoBehaviour
{
    private static readonly string[] RequiredGameplayIconNames =
    {
        "IconoConfig",
        "IconoJugador"
    };

    private static readonly string[] GameplayCrosshairNames =
    {
        "Crosshair",
        "CrosshairAutoAim"
    };

    private static readonly string[] DefaultObjectNames =
    {
        "Button_Options (1)",
        "Button_Options",
        "OptionsButton",
        "SettingsButton"
    };

    [SerializeField] private GameObject[] explicitTargets;
    [SerializeField] private bool includePlayerHealthUi = true;
    [SerializeField] private bool includeOptionsButton = true;

    private readonly List<TargetState> targets = new List<TargetState>();
    private bool targetsResolved;
    private bool isShowing = true;

    private struct TargetState
    {
        public GameObject Target;
        public CanvasGroup CanvasGroup;
        public Selectable Selectable;
        public bool HasStoredState;
        public float PreviousAlpha;
        public bool PreviousInteractable;
        public bool PreviousBlocksRaycasts;
        public bool PreviousSelectableInteractable;
        public bool UseActiveToggle;
        public bool PreviousActiveSelf;
    }

    private void Awake()
    {
        RefreshTargets();
        ApplyVisibility(!UILoading.IsAnyVisible);
    }

    private void Update()
    {
        if (!UILoading.IsAnyVisible)
            return;

        HideGameplayIntroIconsForLoading();

        if (isShowing)
        {
            SetGameplayHudVisible(false);
        }
    }

    public void RefreshTargets()
    {
        targets.Clear();
        targetsResolved = true;

        if (explicitTargets != null)
        {
            for (int i = 0; i < explicitTargets.Length; i++)
            {
                AddTarget(explicitTargets[i]);
            }
        }

        if (includePlayerHealthUi)
        {
            AddPlayerHealthUiTargets();
        }

        if (includeOptionsButton)
        {
            AddNamedTargets(RequiredGameplayIconNames, true);
            AddNamedTargets(DefaultObjectNames, false);
        }
    }

    public void SetGameplayHudVisible(bool visible)
    {
        if (!targetsResolved)
        {
            RefreshTargets();
        }

        if (!visible)
        {
            HideGameplayIntroIconsForLoading();
        }

        ApplyVisibility(visible);
    }

    public void ShowAfterComicVideo()
    {
        RefreshTargets();
        ApplyVisibility(true);
        ShowGameplayIntroIconsAfterComic();
    }

    public static void HideGameplayIntroIconsForLoading()
    {
        SetGameplayIntroIconsActive(false);
        SetGameplayCrosshairsActive(false, false);
    }

    public static void ShowGameplayIntroIconsAfterComic()
    {
        SetGameplayIntroIconsActive(true);
        SetGameplayCrosshairsActive(true, false);
    }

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

    private void ApplyVisibility(bool visible)
    {
        for (int i = 0; i < targets.Count; i++)
        {
            TargetState state = targets[i];

            if (state.Target == null || state.CanvasGroup == null)
                continue;

            if (!visible)
            {
                if (!state.HasStoredState)
                {
                    state.PreviousActiveSelf = state.Target.activeSelf;
                    state.PreviousAlpha = state.CanvasGroup.alpha;
                    state.PreviousInteractable = state.CanvasGroup.interactable;
                    state.PreviousBlocksRaycasts = state.CanvasGroup.blocksRaycasts;
                    state.PreviousSelectableInteractable = state.Selectable == null || state.Selectable.interactable;
                    state.HasStoredState = true;
                }

                if (state.UseActiveToggle)
                {
                    state.Target.SetActive(false);
                    targets[i] = state;
                    continue;
                }

                state.CanvasGroup.alpha = 0f;
                state.CanvasGroup.interactable = false;
                state.CanvasGroup.blocksRaycasts = false;

                if (state.Selectable != null)
                {
                    state.Selectable.interactable = false;
                }
            }
            else if (state.HasStoredState)
            {
                if (state.UseActiveToggle)
                {
                    state.Target.SetActive(true);
                    state.HasStoredState = false;
                    targets[i] = state;
                    continue;
                }

                state.CanvasGroup.alpha = state.PreviousAlpha;
                state.CanvasGroup.interactable = state.PreviousInteractable;
                state.CanvasGroup.blocksRaycasts = state.PreviousBlocksRaycasts;

                if (state.Selectable != null)
                {
                    state.Selectable.interactable = state.PreviousSelectableInteractable;
                }

                state.HasStoredState = false;
            }
            else
            {
                if (state.UseActiveToggle)
                {
                    state.Target.SetActive(true);
                    targets[i] = state;
                    continue;
                }

                state.CanvasGroup.alpha = 1f;
                state.CanvasGroup.interactable = true;
                state.CanvasGroup.blocksRaycasts = true;

                if (state.Selectable != null)
                {
                    state.Selectable.interactable = true;
                }
            }

            targets[i] = state;
        }

        isShowing = visible;
    }

    private void AddPlayerHealthUiTargets()
    {
        PlayerHealthUI[] healthUis = FindObjectsByType<PlayerHealthUI>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        for (int i = 0; i < healthUis.Length; i++)
        {
            PlayerHealthUI healthUi = healthUis[i];

            if (healthUi == null)
                continue;

            AddTarget(healthUi.GetVisibilityRoot(), false);
        }
    }

    private void AddNamedTargets(string[] objectNames, bool useActiveToggle)
    {
        if (objectNames == null)
            return;

        for (int i = 0; i < objectNames.Length; i++)
        {
            GameObject sceneObject = GameplayReferenceCache.FindSceneObjectByName(objectNames[i]);
            AddTarget(sceneObject, useActiveToggle);
        }
    }

    private void AddTarget(GameObject target)
    {
        AddTarget(target, false);
    }

    private void AddTarget(GameObject target, bool useActiveToggle)
    {
        if (target == null || IsLoadingUi(target) || ContainsTarget(target))
            return;

        CanvasGroup canvasGroup = target.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
        {
            canvasGroup = target.AddComponent<CanvasGroup>();
        }

        targets.Add(new TargetState
        {
            Target = target,
            CanvasGroup = canvasGroup,
            Selectable = target.GetComponent<Selectable>(),
            UseActiveToggle = useActiveToggle
        });
    }

    private bool ContainsTarget(GameObject target)
    {
        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i].Target == target)
                return true;
        }

        return false;
    }

    private bool IsLoadingUi(GameObject target)
    {
        return target.GetComponentInParent<UILoading>(true) != null ||
            target.GetComponentInChildren<UILoading>(true) != null;
    }
}
