using System.Linq;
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
        LoadScores();
        ShowFinalScore();
        ShowLeaderboard();
    }

    void ShowFinalScore()
    {
        int finalScore = PlayerPrefs.GetInt("FinalScore", 0);
        int finalWave = PlayerPrefs.GetInt("FinalWaves", 0);
        int finalKills = PlayerPrefs.GetInt("FinalKills", 0);
        int finalTime = PlayerPrefs.GetInt("FinalTime", 0);
        int finalZoneHealth = PlayerPrefs.GetInt("FinalZoneHealth", 0);

        finalScoreText.text =
            "Score: " + finalScore +
            "\nWave: " + finalWave +
            "\nKills: " + finalKills +
            "\nTime: " + finalTime + "s" +
            "\nZone Health: " + finalZoneHealth;
    }

    public void SaveCurrentScore()
    {
        string playerName = nameInput.text;

        if (playerName == "")
        {
            playerName = "Player";
        }

        ScoreEntry newScore = new ScoreEntry();

        newScore.playerName = playerName;
        newScore.score = PlayerPrefs.GetInt("FinalScore", 0);
        newScore.wave = PlayerPrefs.GetInt("FinalWaves", 0);
        newScore.kills = PlayerPrefs.GetInt("FinalKills", 0);
        newScore.time = PlayerPrefs.GetInt("FinalTime", 0);
        newScore.zoneHealth = PlayerPrefs.GetInt("FinalZoneHealth", 0);

        scoreData.scores.Add(newScore);

        scoreData.scores = scoreData.scores
            .OrderByDescending(x => x.score)
            .Take(10)
            .ToList();

        SaveScores();
        ShowLeaderboard();
    }

    void ShowLeaderboard()
    {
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
                " | " + entry.time + "s" +
                " | Zone HP " + entry.zoneHealth +
                "\n";
        }
    }

    void SaveScores()
    {
        string json = JsonUtility.ToJson(scoreData);
        PlayerPrefs.SetString("Leaderboard", json);
        PlayerPrefs.Save();
    }

    void LoadScores()
    {
        string json = PlayerPrefs.GetString("Leaderboard", "");

        if (json == "")
        {
            scoreData = new ScoreData();
        }
        else
        {
            scoreData = JsonUtility.FromJson<ScoreData>(json);
        }
    }
}
