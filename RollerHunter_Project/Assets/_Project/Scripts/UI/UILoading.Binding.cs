using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class UILoading
{
    private void TryAutoBind()
    {
        if (ownerCanvas == null)
        {
            ownerCanvas = GetComponent<Canvas>();
        }

        if (panelRoot == null)
        {
            Transform panelTransform = transform.Find("LoadingPanel");

            if (panelTransform != null)
            {
                panelRoot = panelTransform.gameObject;
            }
        }

        if (loadingText == null && panelRoot != null)
        {
            loadingText = panelRoot.GetComponentInChildren<TMP_Text>(true);
        }

        ApplyLoadingFont(loadingText);

        if (progressSlider == null && panelRoot != null)
        {
            progressSlider = panelRoot.GetComponentInChildren<Slider>(true);
        }

        if (raycastBlocker == null && panelRoot != null)
        {
            raycastBlocker = panelRoot.GetComponent<CanvasGroup>();

            if (raycastBlocker == null)
            {
                raycastBlocker = panelRoot.AddComponent<CanvasGroup>();
            }
        }

        WarnIfReferencesAreMissing();
    }

    private void WarnIfReferencesAreMissing()
    {
        if (hasWarnedMissingReferences)
            return;

        if (panelRoot != null && progressSlider != null)
            return;

        Debug.LogWarning(
            "UILoading has unresolved references. Check LoadingPanel and Slider in the inspector.",
            this
        );
        hasWarnedMissingReferences = true;
    }
}
