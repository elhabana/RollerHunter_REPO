using UnityEngine;

public static class PlayerProfileStore
{
    private const string DefaultPlayerName = "Player";
    public const int MaxPlayerNameLength = 10;

    private static string currentPlayerName = DefaultPlayerName;

    public static string LoadPlayerName()
    {
        return SanitizePlayerName(currentPlayerName);
    }

    public static void SavePlayerName(string playerName)
    {
        currentPlayerName = SanitizePlayerName(playerName);
    }

    public static string SanitizePlayerName(string playerName)
    {
        if (string.IsNullOrWhiteSpace(playerName))
            return DefaultPlayerName;

        string cleanName = playerName.Trim();
        return cleanName.Length <= MaxPlayerNameLength ? cleanName : cleanName.Substring(0, MaxPlayerNameLength);
    }
}
