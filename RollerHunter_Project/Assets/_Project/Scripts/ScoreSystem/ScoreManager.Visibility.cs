public partial class ScoreManager
{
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

    private void HandleWaveVisibilityChanged(bool isWaveVisible)
    {
        scoreSuppressedByWavePanel = isWaveVisible;

        if (scoreSuppressedByWavePanel)
        {
            HideAddedScorePopup();
        }

        UpdateScoreTextVisibility();

        if (!scoreSuppressedByWavePanel)
        {
            RefreshScoreForCurrentState(true);
        }
    }
}
