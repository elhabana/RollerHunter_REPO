using UnityEngine;
using TMPro;

public class LeaderboardManager : MonoBehaviour
{
    public TMP_InputField nameInput;
    public TextMeshProUGUI finalScoreText;
    public TextMeshProUGUI leaderboardText;

    private ScoreData scoreData;

    void Start()
    {
        scoreData = LeaderboardStorage.Load();
        ShowFinalScore();
        ShowLeaderboard();
    }

    void ShowFinalScore()
    {
        int finalScore = PlayerPrefs.GetInt("FinalScore", 0);
        int finalWave = PlayerPrefs.GetInt("FinalWaves", 0);
        int finalKills = PlayerPrefs.GetInt("FinalKills", 0);

        if (finalScoreText == null)
            return;

        finalScoreText.text =
            "Score: " + finalScore +
            "\nWave: " + finalWave +
            "\nKills: " + finalKills;
    }

    public void SaveCurrentScore()
    {
        string playerName = nameInput != null ? nameInput.text : PlayerProfileStore.LoadPlayerName();

        ScoreEntry newScore = new ScoreEntry();

        newScore.playerName = PlayerProfileStore.SanitizePlayerName(playerName);
        newScore.score = PlayerPrefs.GetInt("FinalScore", 0);
        newScore.wave = PlayerPrefs.GetInt("FinalWaves", 0);
        newScore.kills = PlayerPrefs.GetInt("FinalKills", 0);

        scoreData.scores.Add(newScore);

        LeaderboardStorage.Save(scoreData);
        scoreData = LeaderboardStorage.Load();
        ShowLeaderboard();
    }

    void ShowLeaderboard()
    {
        if (leaderboardText == null)
            return;

        leaderboardText.text = "RANKING\n\n";

        for (int i = 0; i < scoreData.scores.Count; i++)
        {
            ScoreEntry entry = scoreData.scores[i];

            leaderboardText.text +=
                (i + 1) + ". " +
                entry.playerName +
                " - " + entry.score + " pts" +
                " | Wave " + entry.wave +
                " | Kills " + entry.kills +
                "\n";
        }
    }
}
