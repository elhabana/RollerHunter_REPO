using TMPro;
using UnityEngine;
using UnityEngine.Video;

public partial class UILoading
{
    private void HandleComicPlaybackCompleted(VideoPlayer source)
    {
        comicPlaybackCompleted = true;
    }

    private void HandleComicFrameReady(VideoPlayer source, long frameIndex)
    {
        comicFirstFrameReady = true;

        if (comicVideoPlayer == null)
            return;

        comicVideoPlayer.frameReady -= HandleComicFrameReady;
        comicVideoPlayer.sendFrameReadyEvents = false;
    }

    private void PrepareComicView()
    {
        wasLoadingTextActive = loadingText != null && loadingText.gameObject.activeSelf;
        wasProgressSliderActive = progressSlider != null && progressSlider.gameObject.activeSelf;

        if (loadingText != null)
        {
            loadingText.gameObject.SetActive(false);
        }

        if (progressSlider != null)
        {
            progressSlider.gameObject.SetActive(false);
        }

        if (comicImage != null)
        {
            RectTransform comicRect = comicImage.rectTransform;
            comicRect.anchorMin = Vector2.zero;
            comicRect.anchorMax = Vector2.one;
            comicRect.offsetMin = Vector2.zero;
            comicRect.offsetMax = Vector2.zero;
            comicImage.gameObject.SetActive(true);
            comicImage.transform.SetAsLastSibling();

            if (comicOverlayCanvas != null)
            {
                comicOverlayCanvas.overrideSorting = true;
                comicOverlayCanvas.sortingOrder = ComicCanvasSortingOrder;
            }

            if (comicCanvasGroup != null)
            {
                comicCanvasGroup.alpha = 1f;
                comicCanvasGroup.interactable = false;
                comicCanvasGroup.blocksRaycasts = false;
            }

            EnsureComicSkipPrompt();

            if (comicSkipPrompt != null)
            {
                comicSkipPrompt.gameObject.SetActive(true);
                comicSkipPrompt.transform.SetAsLastSibling();
            }
        }
    }

    private void PauseGameForComic()
    {
        if (isComicPausingGame)
            return;

        previousTimeScaleBeforeComic = Time.timeScale;
        Time.timeScale = 0f;
        isComicPausingGame = true;
    }

    private void RestoreGameAfterComic()
    {
        if (!isComicPausingGame)
            return;

        Time.timeScale = previousTimeScaleBeforeComic;
        isComicPausingGame = false;
    }

    private void RestoreLoadingViewAfterComic()
    {
        HideComicVisualOnly();

        if (loadingText != null)
        {
            loadingText.gameObject.SetActive(wasLoadingTextActive);
        }

        if (progressSlider != null)
        {
            progressSlider.gameObject.SetActive(wasProgressSliderActive);
        }
    }

    private void StopComicPlayback()
    {
        if (comicVideoPlayer != null)
        {
            comicVideoPlayer.playOnAwake = false;
            comicVideoPlayer.Stop();
        }

        if (comicAudioSource != null)
        {
            comicAudioSource.Stop();
        }
    }

    private void HideComicVisualOnly()
    {
        if (comicCanvasGroup != null)
        {
            comicCanvasGroup.alpha = 0f;
            comicCanvasGroup.interactable = false;
            comicCanvasGroup.blocksRaycasts = false;
        }

        if (comicSkipPrompt != null)
        {
            comicSkipPrompt.gameObject.SetActive(false);
        }
    }

    private void EnsureComicSkipPrompt()
    {
        if (comicImage == null)
            return;

        if (comicSkipPrompt == null)
        {
            Transform existingPrompt = FindDirectChildByName(comicImage.transform, "ComicSkipPrompt");

            if (existingPrompt != null)
            {
                comicSkipPrompt = existingPrompt.GetComponent<TMP_Text>();
            }
        }

        if (comicSkipPrompt == null)
        {
            GameObject promptObject = new GameObject("ComicSkipPrompt", typeof(RectTransform), typeof(TextMeshProUGUI));
            promptObject.transform.SetParent(comicImage.transform, false);
            comicSkipPrompt = promptObject.GetComponent<TextMeshProUGUI>();
        }

        RectTransform promptRect = comicSkipPrompt.rectTransform;
        promptRect.anchorMin = new Vector2(1f, 0f);
        promptRect.anchorMax = new Vector2(1f, 0f);
        promptRect.pivot = new Vector2(1f, 0f);
        promptRect.sizeDelta = new Vector2(360f, 40f);
        promptRect.anchoredPosition = new Vector2(-26f, 22f);

        comicSkipPrompt.text = "hold space to skip";
        comicSkipPrompt.alignment = TextAlignmentOptions.BottomRight;
        comicSkipPrompt.fontSize = 16f;
        comicSkipPrompt.enableAutoSizing = false;
        comicSkipPrompt.raycastTarget = false;
        comicSkipPrompt.color = new Color(1f, 0.96f, 0.78f, 0.72f);
        ApplyLoadingFont(comicSkipPrompt);
        comicSkipPrompt.gameObject.SetActive(false);
    }

    private void SyncComicVolume()
    {
        float savedVolume = LogicaVolumen.GetSavedVolume();
        AudioListener.volume = savedVolume;

        if (comicAudioSource != null)
        {
            comicAudioSource.volume = savedVolume;
        }

        if (comicVideoPlayer != null)
        {
            comicVideoPlayer.SetDirectAudioMute(0, savedVolume <= 0.0001f);
            comicVideoPlayer.SetDirectAudioVolume(0, savedVolume);
        }
    }

    private void MuteComicPlayback()
    {
        if (comicAudioSource != null)
        {
            comicAudioSource.volume = 0f;
        }

        if (comicVideoPlayer != null)
        {
            comicVideoPlayer.SetDirectAudioMute(0, true);
            comicVideoPlayer.SetDirectAudioVolume(0, 0f);
        }
    }
}
