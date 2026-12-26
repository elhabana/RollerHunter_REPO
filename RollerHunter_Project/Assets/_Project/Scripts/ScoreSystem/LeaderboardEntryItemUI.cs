using TMPro;
using UnityEngine;

public class LeaderboardEntryItemUI : MonoBehaviour
{
    private const string RankChildName = "position";
    private const string PlayerNameChildName = "name";
    private const string ScoreChildName = "points";
    private const string KillsChildName = "kills";
    private const string WaveChildName = "waves";

    [SerializeField] private TextMeshProUGUI rankText;
    [SerializeField] private TextMeshProUGUI playerNameText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI killsText;
    [SerializeField] private TextMeshProUGUI waveText;

    private void Awake()
    {
        ResolveTextReferences();
    }

    private void OnValidate()
    {
        ResolveTextReferences();
    }

    public void Configure(int rank, ScoreEntry entry)
    {
        if (entry == null)
            return;

        ResolveTextReferences();

        SetText(rankText, "#" + rank);
        SetText(playerNameText, PlayerProfileStore.SanitizePlayerName(entry.playerName));
        SetText(scoreText, entry.score.ToString());
        SetText(killsText, entry.kills.ToString());
        SetText(waveText, entry.wave.ToString());
    }

    public void AssignGeneratedFields(TextMeshProUGUI rank, TextMeshProUGUI playerName, TextMeshProUGUI score, TextMeshProUGUI kills, TextMeshProUGUI wave)
    {
        rankText = rank;
        playerNameText = playerName;
        scoreText = score;
        killsText = kills;
        waveText = wave;
    }

    private void SetText(TextMeshProUGUI text, string value)
    {
        if (text != null)
        {
            text.text = value;
        }
    }

    private void ResolveTextReferences()
    {
        rankText = rankText != null ? rankText : FindChildText(RankChildName);
        playerNameText = playerNameText != null ? playerNameText : FindChildText(PlayerNameChildName);
        scoreText = scoreText != null ? scoreText : FindChildText(ScoreChildName);
        killsText = killsText != null ? killsText : FindChildText(KillsChildName);
        waveText = waveText != null ? waveText : FindChildText(WaveChildName);
    }

    private TextMeshProUGUI FindChildText(string childName)
    {
        Transform child = FindChildRecursive(transform, childName);
        return child != null ? child.GetComponent<TextMeshProUGUI>() : null;
    }

    private Transform FindChildRecursive(Transform root, string childName)
    {
        if (root == null)
            return null;

        if (root.name == childName)
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindChildRecursive(root.GetChild(i), childName);

            if (found != null)
                return found;
        }

        return null;
    }
}
