using UnityEngine;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager instance;

    public TextMeshProUGUI scoreText;

    public int enemiesKilled;
    public int wavesCompleted;
    public int remainingZoneHealth;

    private float survivalTime;
    private int currentScore;

    void Awake()
    {
        instance = this;
    }

    void Update()
    {
        survivalTime += Time.deltaTime;
        CalculateScore();

        if (scoreText != null)
        {
            scoreText.text = "Score: " + currentScore;
        }
    }

    void CalculateScore()
    {
        currentScore =
            Mathf.RoundToInt(survivalTime * 10) +
            enemiesKilled * 100 +
            wavesCompleted * 1000 +
            remainingZoneHealth * 50;
    }

    public void AddKill()
    {
        enemiesKilled++;
    }

    public void AddWave()
    {
        wavesCompleted++;
    }

    public void SetRemainingZoneHealth(int health)
    {
        remainingZoneHealth = health;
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

    public void SaveFinalScore()
    {
        PlayerPrefs.SetInt("FinalScore", GetFinalScore());
        PlayerPrefs.SetInt("FinalTime", GetSurvivalTime());
        PlayerPrefs.SetInt("FinalKills", enemiesKilled);
        PlayerPrefs.SetInt("FinalWaves", wavesCompleted);
        PlayerPrefs.SetInt("FinalZoneHealth", remainingZoneHealth);
        PlayerPrefs.Save();
    }
}



