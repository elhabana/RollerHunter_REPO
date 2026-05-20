using UnityEngine;

public partial class GameOverMenuController
{
    private void SaveFinalScore()
    {
        if (scoreManager == null)
        {
            scoreManager = GameplayReferenceCache.GetScoreManager();
        }

        if (scoreManager != null)
        {
            scoreManager.SaveFinalScore();
        }
    }

    private void HideGameplayScoreText()
    {
        if (scoreManager == null)
        {
            scoreManager = GameplayReferenceCache.GetScoreManager();
        }

        if (scoreManager != null)
        {
            scoreManager.HideScoreText();
        }
    }

    private void RefreshLeaderboardUI()
    {
        if (leaderboardScrollViewUI == null)
        {
            leaderboardScrollViewUI = GameplayReferenceCache.FindFirst<LeaderboardScrollViewUI>();
        }

        if (leaderboardScrollViewUI == null)
        {
            GameObject panelScore = GameplayReferenceCache.FindSceneObjectByName("Panel_Score");

            if (panelScore != null)
            {
                leaderboardScrollViewUI = panelScore.GetComponent<LeaderboardScrollViewUI>();

                if (leaderboardScrollViewUI == null)
                {
                    leaderboardScrollViewUI = panelScore.AddComponent<LeaderboardScrollViewUI>();
                }
            }
        }

        if (leaderboardScrollViewUI != null)
        {
            leaderboardScrollViewUI.Refresh();
        }
    }
}
