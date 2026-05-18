using UnityEngine;
using TMPro;
using System.Collections;

public class ScoreManager : MonoBehaviour
{
    private const int KillScore = 10;
    private const int WaveScore = 100;

    public static ScoreManager instance;

    public TextMeshProUGUI scoreText;
    [SerializeField] private bool showScoreDuringGameplay = true;
    [SerializeField] private TextMeshProUGUI addedScoreText;
    [SerializeField] private float addedScoreVisibleDuration = 0.85f;
    [SerializeField] private float addedScoreRiseDistance = 35f;
    [SerializeField] private Color addedScoreColor = new Color(1f, 0.82f, 0.18f, 1f);

    public int enemiesKilled;
    public int wavesCompleted;

    private float survivalTime;
    private int currentScore;
    private int displayedScore = int.MinValue;
    private bool finalScoreSaved;
    private bool hasAppliedScoreTextVisibility;
    private bool scoreTextForcedHidden;
    private bool scoreSuppressedByWavePanel;
    private CanvasGroup addedScoreCanvasGroup;
    private RectTransform addedScoreRectTransform;
    private Vector2 addedScoreStartPosition;
    private Coroutine addedScoreCoroutine;

    void Awake()
    {
        instance = this;
        showScoreDuringGameplay = true;
        scoreSuppressedByWavePanel = UIWave.IsAnyWaveVisible;
        EnsureGameplayBinder();
        EnsureAddedScoreText();
        UpdateScoreTextVisibility();
    }

    private void OnEnable()
    {
        UIWave.WaveVisibilityChanged -= HandleWaveVisibilityChanged;
        UIWave.WaveVisibilityChanged += HandleWaveVisibilityChanged;
        HandleWaveVisibilityChanged(UIWave.IsAnyWaveVisible);
    }

    private void OnDisable()
    {
        UIWave.WaveVisibilityChanged -= HandleWaveVisibilityChanged;
    }

    void Update()
    {
        if (!finalScoreSaved)
        {
            survivalTime += Time.deltaTime;
        }

        CalculateScore();
        RefreshScoreText();
    }

    private void RefreshScoreText()
    {
        if (scoreText == null)
            return;

        UpdateScoreTextVisibility();

        if (scoreTextForcedHidden || scoreSuppressedByWavePanel || !showScoreDuringGameplay || displayedScore == currentScore)
            return;

        displayedScore = currentScore;
        scoreText.text = "Score: " + currentScore;
    }

    void CalculateScore()
    {
        currentScore =
            Mathf.RoundToInt(survivalTime) +
            enemiesKilled * KillScore +
            wavesCompleted * WaveScore;
    }

    public void AddKill()
    {
        enemiesKilled++;
        ShowAddedScore(KillScore);
    }

    public void AddWave()
    {
        AddWaveCompleted();
    }

    public void AddWaveCompleted()
    {
        wavesCompleted++;
        ShowAddedScore(WaveScore);
    }

    public void SetRemainingZoneHealth(int health)
    {
        // Kept for old inspector/button references. Buildings no longer affect score.
    }

    public int GetFinalScore()
    {
        CalculateScore();
        return currentScore;
    }

    public int GetSurvivalTime()
    {
        return Mathf.RoundToInt(survivalTime);
    }

    public ScoreEntry BuildFinalEntry(string playerName)
    {
        return new ScoreEntry
        {
            playerName = PlayerProfileStore.SanitizePlayerName(playerName),
            score = GetFinalScore(),
            wave = wavesCompleted,
            kills = enemiesKilled
        };
    }

    public void SaveFinalScore()
    {
        if (finalScoreSaved)
            return;

        ScoreEntry entry = BuildFinalEntry(PlayerProfileStore.LoadPlayerName());
        LeaderboardStorage.AddScore(entry);

        PlayerPrefs.SetInt("FinalScore", entry.score);
        PlayerPrefs.SetInt("FinalKills", entry.kills);
        PlayerPrefs.SetInt("FinalWaves", entry.wave);
        PlayerPrefs.Save();

        finalScoreSaved = true;
    }

    public void HideScoreText()
    {
        scoreTextForcedHidden = true;

        if (scoreText != null)
        {
            scoreText.gameObject.SetActive(false);
        }

        if (addedScoreText != null)
        {
            addedScoreText.gameObject.SetActive(false);
        }
    }

    private void UpdateScoreTextVisibility()
    {
        if (scoreText == null)
            return;

        bool shouldShow = showScoreDuringGameplay && !scoreTextForcedHidden && !scoreSuppressedByWavePanel;

        if (hasAppliedScoreTextVisibility && scoreText.gameObject.activeSelf == shouldShow)
            return;

        scoreText.gameObject.SetActive(shouldShow);
        hasAppliedScoreTextVisibility = true;
    }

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

    private void HandleWaveVisibilityChanged(bool isWaveVisible)
    {
        scoreSuppressedByWavePanel = isWaveVisible;

        if (scoreSuppressedByWavePanel)
        {
            HideAddedScorePopup();
        }

        UpdateScoreTextVisibility();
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

    private void EnsureGameplayBinder()
    {
        if (GetComponent<ScoreGameplayBinder>() == null)
        {
            gameObject.AddComponent<ScoreGameplayBinder>();
        }
    }
}



