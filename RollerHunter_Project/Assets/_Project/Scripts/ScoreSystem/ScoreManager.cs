using UnityEngine;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager instance;

    public TextMeshProUGUI scoreText;
    [SerializeField] private bool showScoreDuringGameplay;

    public int enemiesKilled;
    public int wavesCompleted;

    private float survivalTime;
    private int currentScore;
    private bool finalScoreSaved;

    void Awake()
    {
        instance = this;
        EnsureGameplayBinder();
        UpdateScoreTextVisibility();
    }

    void Update()
    {
        if (!finalScoreSaved)
        {
            survivalTime += Time.deltaTime;
        }

        CalculateScore();

        if (scoreText != null)
        {
            UpdateScoreTextVisibility();
            scoreText.text = "Score: " + currentScore;
        }
    }

    void CalculateScore()
    {
        currentScore =
            Mathf.RoundToInt(survivalTime) +
            enemiesKilled * 10 +
            wavesCompleted * 100;
    }

    public void AddKill()
    {
        enemiesKilled++;
    }

    public void AddWave()
    {
        AddWaveCompleted();
    }

    public void AddWaveCompleted()
    {
        wavesCompleted++;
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
        if (scoreText != null)
        {
            scoreText.gameObject.SetActive(false);
        }
    }

    private void UpdateScoreTextVisibility()
    {
        if (scoreText != null)
        {
            scoreText.gameObject.SetActive(showScoreDuringGameplay);
        }
    }

    private void EnsureGameplayBinder()
    {
        if (GetComponent<ScoreGameplayBinder>() == null)
        {
            gameObject.AddComponent<ScoreGameplayBinder>();
        }
    }
}



