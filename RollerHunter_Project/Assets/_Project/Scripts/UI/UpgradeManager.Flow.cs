using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public partial class UpgradeManager
{
    private IEnumerator ShowUpgradeUi()
    {
        IsUpgradeMenuOpen = true;
        previousCursorVisible = Cursor.visible;
        previousCursorLockMode = Cursor.lockState;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (pauseGameplay)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        if (upgradesCameraObject != null)
        {
            previousCameraActive = upgradesCameraObject.activeSelf;
        }

        HideGameplayUiForUpgrades();
        SetUpgradeUiVisible(true);
        SetOptionButtonsInteractable(false);
        SetFadeOverlayVisible(false);
        SetUpgradeMenuAlpha(0f);
        yield return FadeUpgradeMenu(0f, 1f, Mathf.Max(cameraFadeInDuration, minimumUpgradeFadeInDuration));
        SetOptionButtonsInteractable(true);
    }

    private IEnumerator WaitBeforeUpgradeUi()
    {
        if (delayBeforeUpgradeUi <= 0f)
            yield break;

        float elapsed = 0f;

        while (elapsed < delayBeforeUpgradeUi)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private IEnumerator HideUpgradeUi()
    {
        SetOptionButtonsInteractable(false);
        yield return FadeUpgradeMenu(1f, 0f, cameraFadeOutDuration);
        SetUpgradeUiVisible(false);
        RestoreGameplayUiAfterUpgrades();
        SetFadeOverlayVisible(false);
        SetFadeOverlayAlpha(0f);
        SetUpgradeMenuAlpha(1f);

        if (pauseGameplay)
        {
            Time.timeScale = previousTimeScale;
        }

        IsUpgradeMenuOpen = false;
        Cursor.visible = previousCursorVisible;
        Cursor.lockState = previousCursorLockMode;
    }

    private void SetUpgradeUiVisible(bool visible)
    {
        if (upgradesCameraObject != null)
        {
            upgradesCameraObject.SetActive(visible ? true : previousCameraActive);
        }

        if (upgradesMenuRoot != null)
        {
            upgradesMenuRoot.SetActive(visible);
        }
    }

    private IEnumerator FadeUpgradeMenu(float fromAlpha, float toAlpha, float duration)
    {
        EnsureUpgradeMenuCanvasGroup();

        if (upgradesMenuCanvasGroup == null)
            yield break;

        SetUpgradeMenuAlpha(fromAlpha);

        if (duration <= 0f)
        {
            SetUpgradeMenuAlpha(toAlpha);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);
            SetUpgradeMenuAlpha(Mathf.Lerp(fromAlpha, toAlpha, t));
            yield return null;
        }

        SetUpgradeMenuAlpha(toAlpha);
    }

    private void EnsureUpgradeMenuCanvasGroup()
    {
        if (upgradesMenuRoot == null)
            return;

        if (upgradesMenuCanvasGroup != null && upgradesMenuCanvasGroup.gameObject == upgradesMenuRoot)
            return;

        upgradesMenuCanvasGroup = upgradesMenuRoot.GetComponent<CanvasGroup>();

        if (upgradesMenuCanvasGroup == null)
        {
            upgradesMenuCanvasGroup = upgradesMenuRoot.AddComponent<CanvasGroup>();
        }
    }

    private void SetUpgradeMenuAlpha(float alpha)
    {
        EnsureUpgradeMenuCanvasGroup();

        if (upgradesMenuCanvasGroup == null)
            return;

        upgradesMenuCanvasGroup.alpha = Mathf.Clamp01(alpha);
    }

    private IEnumerator FadeCameraOverlay(float fromAlpha, float toAlpha, float duration)
    {
        EnsureFadeOverlay();

        if (fadeOverlayCanvasGroup == null)
            yield break;

        SetFadeOverlayVisible(true);
        SetFadeOverlayAlpha(fromAlpha);

        if (duration <= 0f)
        {
            SetFadeOverlayAlpha(toAlpha);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);
            SetFadeOverlayAlpha(Mathf.Lerp(fromAlpha, toAlpha, t));
            yield return null;
        }

        SetFadeOverlayAlpha(toAlpha);
    }

    private void EnsureFadeOverlay()
    {
        if (upgradesMenuRoot == null)
            return;

        if (fadeOverlayObject != null)
        {
            UpdateFadeOverlayVisuals();
            return;
        }

        Canvas canvas = upgradesMenuRoot.GetComponentInParent<Canvas>(true);
        Transform overlayParent = canvas != null ? canvas.transform : upgradesMenuRoot.transform;

        fadeOverlayObject = new GameObject("UpgradeCameraFade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        fadeOverlayObject.transform.SetParent(overlayParent, false);

        RectTransform overlayRect = fadeOverlayObject.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        overlayRect.pivot = new Vector2(0.5f, 0.5f);

        fadeOverlayImage = fadeOverlayObject.GetComponent<Image>();
        fadeOverlayCanvasGroup = fadeOverlayObject.GetComponent<CanvasGroup>();
        fadeOverlayCanvasGroup.blocksRaycasts = false;
        fadeOverlayCanvasGroup.interactable = false;
        UpdateFadeOverlayVisuals();
        SetFadeOverlayAlpha(0f);
        SetFadeOverlayVisible(false);
    }

    private void UpdateFadeOverlayVisuals()
    {
        if (fadeOverlayImage != null)
        {
            fadeOverlayImage.color = cameraFadeColor;
            fadeOverlayImage.raycastTarget = false;
        }
    }

    private void SetFadeOverlayVisible(bool visible)
    {
        if (fadeOverlayObject == null)
            return;

        fadeOverlayObject.SetActive(visible);

        if (visible)
        {
            fadeOverlayObject.transform.SetAsLastSibling();
        }
    }

    private void SetFadeOverlayAlpha(float alpha)
    {
        if (fadeOverlayCanvasGroup != null)
        {
            fadeOverlayCanvasGroup.alpha = Mathf.Clamp01(alpha);
        }
    }

    private void SetOptionButtonsInteractable(bool interactable)
    {
        for (int i = 0; i < optionButtons.Count; i++)
        {
            if (optionButtons[i] != null)
            {
                optionButtons[i].interactable = interactable;
            }
        }
    }
}
