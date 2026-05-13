using System;
using System.IO;
using System.Linq;
using UnityEngine;

public static class LeaderboardStorage
{
    private const string FileName = "leaderboard_scores.json";
    private const int MaxEntries = 10;

    public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    public static ScoreData Load()
    {
        if (!File.Exists(FilePath))
            return new ScoreData();

        try
        {
            string json = File.ReadAllText(FilePath);

            if (string.IsNullOrWhiteSpace(json))
                return new ScoreData();

            ScoreData data = JsonUtility.FromJson<ScoreData>(json) ?? new ScoreData();
            Normalize(data);
            return data;
        }
        catch (Exception exception)
        {
            Debug.LogWarning("No se pudo cargar la tabla de puntuaciones: " + exception.Message);
            return new ScoreData();
        }
    }

    public static void AddScore(ScoreEntry entry)
    {
        if (entry == null)
            return;

        ScoreData data = Load();
        data.scores.Add(entry);
        Save(data);
    }

    public static void Save(ScoreData data)
    {
        if (data == null)
        {
            data = new ScoreData();
        }

        Normalize(data);

        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(FilePath, json);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("No se pudo guardar la tabla de puntuaciones: " + exception.Message);
        }
    }

    private static void Normalize(ScoreData data)
    {
        if (data.scores == null)
        {
            data.scores = new System.Collections.Generic.List<ScoreEntry>();
        }

        data.scores = data.scores
            .Where(score => score != null)
            .OrderByDescending(score => score.score)
            .ThenByDescending(score => score.wave)
            .ThenByDescending(score => score.kills)
            .Take(MaxEntries)
            .ToList();
    }
}
