using UnityEngine;

public partial class ScoreManager
{
    private void CalculateScore()
    {
        currentScore =
            Mathf.RoundToInt(survivalTime) +
            enemiesKilled * KillScore +
            wavesCompleted * WaveScore;
    }

    public void AddKill()
    {
        enemiesKilled++;
        RefreshScoreForCurrentState(true);
        ShowAddedScore(KillScore);
    }

    public void AddWave()
    {
        AddWaveCompleted();
    }

    public void AddWaveCompleted()
    {
        wavesCompleted++;
        RefreshScoreForCurrentState(true);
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
}
