using UnityEngine;
using UnityEngine.UI;

public partial class GameplayHudVisibility
{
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
