using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameplayHudVisibility : MonoBehaviour
{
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
    }

    private void Awake()
    {
        RefreshTargets();
        ApplyVisibility(!UILoading.IsAnyVisible);
    }

    private void Update()
    {
        bool shouldShow = !UILoading.IsAnyVisible;

        if (shouldShow != isShowing)
        {
            SetGameplayHudVisible(shouldShow);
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
            AddNamedTargets(DefaultObjectNames);
        }
    }

    public void SetGameplayHudVisible(bool visible)
    {
        if (!targetsResolved)
        {
            RefreshTargets();
        }

        ApplyVisibility(visible);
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
                    state.PreviousAlpha = state.CanvasGroup.alpha;
                    state.PreviousInteractable = state.CanvasGroup.interactable;
                    state.PreviousBlocksRaycasts = state.CanvasGroup.blocksRaycasts;
                    state.PreviousSelectableInteractable = state.Selectable == null || state.Selectable.interactable;
                    state.HasStoredState = true;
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

            AddTarget(healthUi.GetVisibilityRoot());
        }
    }

    private void AddNamedTargets(string[] objectNames)
    {
        if (objectNames == null)
            return;

        for (int i = 0; i < objectNames.Length; i++)
        {
            GameObject sceneObject = GameplayReferenceCache.FindSceneObjectByName(objectNames[i]);
            AddTarget(sceneObject);
        }
    }

    private void AddTarget(GameObject target)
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
            Selectable = target.GetComponent<Selectable>()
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
