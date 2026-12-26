using System.Collections;
using TMPro;
using UnityEngine;

public partial class ScoreManager
{
    private void ShowAddedScore(int amount)
    {
        if (amount <= 0 || scoreTextForcedHidden || scoreSuppressedByWavePanel)
            return;

        EnsureAddedScoreText();

        if (addedScoreText == null)
            return;

        if (addedScoreCoroutine != null)
        {
            StopCoroutine(addedScoreCoroutine);
        }

        addedScoreCoroutine = StartCoroutine(AnimateAddedScore(amount));
    }

    private void HideAddedScorePopup()
    {
        if (addedScoreCoroutine != null)
        {
            StopCoroutine(addedScoreCoroutine);
            addedScoreCoroutine = null;
        }

        if (addedScoreCanvasGroup != null)
        {
            addedScoreCanvasGroup.alpha = 0f;
        }

        if (addedScoreRectTransform != null)
        {
            addedScoreRectTransform.anchoredPosition = addedScoreStartPosition;
        }

        if (addedScoreText != null)
        {
            addedScoreText.gameObject.SetActive(false);
        }
    }

    private IEnumerator AnimateAddedScore(int amount)
    {
        addedScoreText.gameObject.SetActive(true);
        addedScoreText.text = "+" + amount;
        addedScoreText.color = addedScoreColor;

        if (addedScoreCanvasGroup != null)
        {
            addedScoreCanvasGroup.alpha = 1f;
        }

        if (addedScoreRectTransform != null)
        {
            addedScoreRectTransform.anchoredPosition = addedScoreStartPosition;
        }

        float duration = Mathf.Max(0.05f, addedScoreVisibleDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 2f);

            if (addedScoreRectTransform != null)
            {
                addedScoreRectTransform.anchoredPosition = addedScoreStartPosition + Vector2.up * addedScoreRiseDistance * eased;
            }

            if (addedScoreCanvasGroup != null)
            {
                addedScoreCanvasGroup.alpha = 1f - t;
            }

            yield return null;
        }

        if (addedScoreText != null)
        {
            addedScoreText.gameObject.SetActive(false);
        }

        if (addedScoreRectTransform != null)
        {
            addedScoreRectTransform.anchoredPosition = addedScoreStartPosition;
        }

        addedScoreCoroutine = null;
    }

    private void EnsureAddedScoreText()
    {
        if (scoreText == null)
            return;

        if (addedScoreText == null)
        {
            addedScoreText = FindExistingAddedScoreText();
        }

        if (addedScoreText == null)
        {
            addedScoreText = CreateAddedScoreText();
        }

        if (addedScoreText == null)
            return;

        addedScoreRectTransform = addedScoreText.rectTransform;
        addedScoreStartPosition = addedScoreRectTransform.anchoredPosition;
        addedScoreCanvasGroup = addedScoreText.GetComponent<CanvasGroup>();

        if (addedScoreCanvasGroup == null)
        {
            addedScoreCanvasGroup = addedScoreText.gameObject.AddComponent<CanvasGroup>();
        }

        addedScoreCanvasGroup.alpha = 0f;
        addedScoreText.gameObject.SetActive(false);
    }

    private TextMeshProUGUI FindExistingAddedScoreText()
    {
        Transform parent = scoreText.transform.parent;

        if (parent == null)
            return null;

        TextMeshProUGUI[] texts = parent.GetComponentsInChildren<TextMeshProUGUI>(true);

        for (int i = 0; i < texts.Length; i++)
        {
            TextMeshProUGUI text = texts[i];

            if (text == null || text == scoreText)
                continue;

            string objectName = text.gameObject.name.ToLowerInvariant();

            if (objectName.Contains("add") || objectName.Contains("popup") || objectName.Contains("bonus") || objectName.Contains("plus"))
            {
                return text;
            }
        }

        return null;
    }

    private TextMeshProUGUI CreateAddedScoreText()
    {
        Transform parent = scoreText.transform.parent != null ? scoreText.transform.parent : scoreText.transform;
        GameObject popupObject = new GameObject("AddedScorePopup", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(CanvasGroup));
        popupObject.transform.SetParent(parent, false);

        TextMeshProUGUI popupText = popupObject.GetComponent<TextMeshProUGUI>();
        RectTransform popupRect = popupText.rectTransform;
        RectTransform scoreRect = scoreText.rectTransform;

        popupText.font = scoreText.font;
        popupText.fontSharedMaterial = scoreText.fontSharedMaterial;
        popupText.fontSize = Mathf.Max(18f, scoreText.fontSize * 0.75f);
        popupText.alignment = TextAlignmentOptions.Center;
        popupText.raycastTarget = false;
        popupText.text = string.Empty;
        popupText.color = addedScoreColor;

        popupRect.anchorMin = scoreRect.anchorMin;
        popupRect.anchorMax = scoreRect.anchorMax;
        popupRect.pivot = scoreRect.pivot;
        popupRect.sizeDelta = scoreRect.sizeDelta;
        popupRect.anchoredPosition = scoreRect.anchoredPosition + new Vector2(0f, -Mathf.Max(30f, scoreRect.rect.height * 0.65f));
        popupRect.localScale = Vector3.one;
        popupRect.localRotation = Quaternion.identity;

        return popupText;
    }
}
