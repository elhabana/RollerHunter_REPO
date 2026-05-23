using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class GameplayHudVisibility : MonoBehaviour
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
    private bool wasLoadingVisible;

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
        wasLoadingVisible = UILoading.IsAnyVisible;

        if (wasLoadingVisible)
        {
            HideGameplayIntroIconsForLoading();
        }

        ApplyVisibility(!wasLoadingVisible);
    }

    private void Update()
    {
        bool isLoadingVisible = UILoading.IsAnyVisible;

        if (isLoadingVisible == wasLoadingVisible)
            return;

        wasLoadingVisible = isLoadingVisible;

        if (!isLoadingVisible)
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
}
