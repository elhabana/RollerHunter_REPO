using UnityEngine;

[CreateAssetMenu(menuName = "RollerHunter/Leaderboard Prefab Library")]
public class LeaderboardPrefabLibrary : ScriptableObject
{
    [SerializeField] private LeaderboardEntryItemUI entryPrefab;

    public LeaderboardEntryItemUI EntryPrefab => entryPrefab;
}
