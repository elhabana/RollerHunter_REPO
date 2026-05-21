using UnityEngine;

public partial class UILoading
{
    private void SetMouseBlocking(bool isBlocking)
    {
        if (raycastBlocker == null)
        {
            TryAutoBind();
        }

        if (raycastBlocker == null)
            return;

        raycastBlocker.interactable = isBlocking;
        raycastBlocker.blocksRaycasts = isBlocking;
    }

    private void HideCursorForLoading()
    {
        if (!hasStoredCursorState)
        {
            previousCursorVisible = Cursor.visible;
            previousCursorLockMode = Cursor.lockState;
            hasStoredCursorState = true;
        }

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.None;
    }

    private void RestoreCursorAfterLoading()
    {
        if (!hasStoredCursorState)
            return;

        Cursor.visible = previousCursorVisible;
        Cursor.lockState = previousCursorLockMode;
        hasStoredCursorState = false;
    }

    private void PromoteLoadingCanvas()
    {
        if (ownerCanvas == null)
            return;

        if (!hasStoredCanvasSortingState)
        {
            previousOverrideSorting = ownerCanvas.overrideSorting;
            previousSortingOrder = ownerCanvas.sortingOrder;
            hasStoredCanvasSortingState = true;
        }

        ownerCanvas.overrideSorting = true;
        ownerCanvas.sortingOrder = LoadingCanvasSortingOrder;
        PromoteLoadingPanelCanvas();
    }

    private void RestoreCanvasSorting()
    {
        RestoreLoadingPanelCanvas();

        if (ownerCanvas == null || !hasStoredCanvasSortingState)
            return;

        ownerCanvas.overrideSorting = previousOverrideSorting;
        ownerCanvas.sortingOrder = previousSortingOrder;
        hasStoredCanvasSortingState = false;
    }

    private void PromoteLoadingPanelCanvas()
    {
        if (panelRoot == null)
            return;

        if (loadingPanelCanvas == null)
        {
            loadingPanelCanvas = panelRoot.GetComponent<Canvas>();

            if (loadingPanelCanvas == null)
            {
                loadingPanelCanvas = panelRoot.AddComponent<Canvas>();
            }
        }

        if (!hasStoredPanelCanvasSortingState)
        {
            previousPanelOverrideSorting = loadingPanelCanvas.overrideSorting;
            previousPanelSortingOrder = loadingPanelCanvas.sortingOrder;
            hasStoredPanelCanvasSortingState = true;
        }

        loadingPanelCanvas.overrideSorting = true;
        loadingPanelCanvas.sortingOrder = LoadingCanvasSortingOrder;
    }

    private void RestoreLoadingPanelCanvas()
    {
        if (loadingPanelCanvas == null || !hasStoredPanelCanvasSortingState)
            return;

        loadingPanelCanvas.overrideSorting = previousPanelOverrideSorting;
        loadingPanelCanvas.sortingOrder = previousPanelSortingOrder;
        hasStoredPanelCanvasSortingState = false;
    }

    private void ApplySiblingUiVisibilityForShow()
    {
        if (hideSiblingUiDuringLoading)
        {
            HideSiblingUiDuringLoading();
        }
        else
        {
            hiddenSiblingStates.Clear();
        }
    }

    private void HideSiblingUiDuringLoading()
    {
        if (panelRoot == null)
            return;

        hiddenSiblingStates.Clear();
        Transform root = panelRoot.transform.parent != null ? panelRoot.transform.parent : transform;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);

            if (child == null || child.gameObject == panelRoot)
                continue;

            hiddenSiblingStates.Add(new HiddenSiblingState
            {
                GameObject = child.gameObject,
                WasActive = child.gameObject.activeSelf
            });

            child.gameObject.SetActive(false);
        }
    }

    private void RestoreSiblingUiAfterLoading()
    {
        for (int i = 0; i < hiddenSiblingStates.Count; i++)
        {
            HiddenSiblingState state = hiddenSiblingStates[i];

            if (state.GameObject != null)
            {
                state.GameObject.SetActive(state.WasActive);
            }
        }

        hiddenSiblingStates.Clear();
    }
}
