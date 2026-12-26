using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class UpgradeManager
{
    private void EnsureMenu()
    {
        EnsureEventSystem();

        if (upgradesMenuRoot == null)
        {
            upgradesMenuRoot = UpgradeMenuFactory.CreateFallbackMenu();
        }

        upgradeMenuView ??= new UpgradeMenuView(optionButtons, optionTitleLabels, optionValueLabels, optionButtonLabels, optionRoots);
        upgradeMenuView.Clear();

        CollectExistingUpgradePanels();

        while (optionButtons.Count < Mathf.Max(1, optionSlotsToShow))
        {
            Transform panel = UpgradeMenuFactory.CreateOptionPanel(upgradesMenuRoot.transform, optionButtons.Count);
            RegisterOptionPanel(panel, optionButtons.Count);
        }

        ConfigureButtonNavigation();
        EnsureCanvasCanReceiveInput();
    }

    private void ConfigureButtonNavigation()
    {
        upgradeMenuView?.ConfigureButtonNavigation();
    }

    private void EnsureCanvasCanReceiveInput()
    {
        if (upgradesMenuRoot == null)
            return;

        Canvas canvas = upgradesMenuRoot.GetComponentInParent<Canvas>(true);

        if (canvas == null)
            return;

        if (canvas.transform.localScale.sqrMagnitude < 0.001f)
        {
            canvas.transform.localScale = Vector3.one;
        }

        if (canvas.renderMode != RenderMode.ScreenSpaceOverlay && canvas.worldCamera == null && upgradesCameraObject != null)
        {
            canvas.worldCamera = upgradesCameraObject.GetComponent<Camera>();
        }

        if (canvas.GetComponent<GraphicRaycaster>() == null)
        {
            canvas.gameObject.AddComponent<GraphicRaycaster>();
        }
    }

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) != null)
            return;

        GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(eventSystemObject);
    }
}
