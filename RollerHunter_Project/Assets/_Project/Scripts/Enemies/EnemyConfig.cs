using UnityEngine;

[CreateAssetMenu(fileName = "EnemyConfig", menuName = "Roller Hunter/Configs/Enemy Config")]
public class EnemyConfig : ScriptableObject
{
    [Header("Health")]
    public float maxHealth = 30f;

    [Header("Chase")]
    public float updateRate = 0.05f;
    public float stopDistance = 1.5f;
    public float navMeshRecoveryRadius = 1.5f;

    [Header("Rotation")]
    public float rotationSpeed = 8f;
    public float destinationRefreshDistance = 0.35f;

    [Header("Open Space Preference")]
    public bool preferOpenSpaces = true;
    public float openSpaceSearchRadius = 5f;
    public float openSpaceMinClearance = 2.25f;
    public int openSpaceCandidateSamples = 12;
    public int openSpaceProbeCount = 8;
    public float openSpaceRepathInterval = 0.25f;

    [Header("Hit Recoil")]
    public float hitRecoilDistance = 2f;
    public float hitRetreatDuration = 0.6f;

    private void OnValidate()
    {
        updateRate = Mathf.Max(0.01f, updateRate);
        stopDistance = Mathf.Max(0f, stopDistance);
        navMeshRecoveryRadius = Mathf.Max(0.1f, navMeshRecoveryRadius);
        destinationRefreshDistance = Mathf.Max(0.01f, destinationRefreshDistance);
        openSpaceSearchRadius = Mathf.Max(0f, openSpaceSearchRadius);
        openSpaceMinClearance = Mathf.Max(0.1f, openSpaceMinClearance);
        openSpaceCandidateSamples = Mathf.Clamp(openSpaceCandidateSamples, 1, 32);
        openSpaceProbeCount = Mathf.Clamp(openSpaceProbeCount, 4, 16);
        openSpaceRepathInterval = Mathf.Max(0f, openSpaceRepathInterval);
    }
}
