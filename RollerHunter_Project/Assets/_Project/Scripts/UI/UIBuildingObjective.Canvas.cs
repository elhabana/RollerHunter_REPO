using UnityEngine;
using UnityEngine.UI;

public partial class UIBuildingObjective
{
    private void EnsureCanvasSetup()
    {
        if (root == null)
            return;

        if (!root.activeSelf)
        {
            root.SetActive(true);
        }

        canvasGroup = root.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
        {
            canvasGroup = root.AddComponent<CanvasGroup>();
        }

        rootCanvas = root.GetComponent<Canvas>();

        if (rootCanvas == null)
        {
            rootCanvas = root.AddComponent<Canvas>();
        }

        Canvas parentCanvas = root.transform.parent != null
            ? root.transform.parent.GetComponentInParent<Canvas>()
            : null;

        if (parentCanvas != null)
        {
            rootCanvas.renderMode = parentCanvas.renderMode;
            rootCanvas.worldCamera = parentCanvas.worldCamera;
            rootCanvas.planeDistance = parentCanvas.planeDistance;
            rootCanvas.sortingLayerID = parentCanvas.sortingLayerID;
        }

        rootCanvas.overrideSorting = true;
        rootCanvas.sortingOrder = Mathf.Min(sortingOrder, MaxGameplaySortingOrder);

        if (root.GetComponent<GraphicRaycaster>() == null)
        {
            root.AddComponent<GraphicRaycaster>();
        }
    }
}
