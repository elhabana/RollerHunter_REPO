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

    [Header("Roaming")]
    public bool roamWhenIdle = true;
    public float roamRadius = 12f;
    public float roamArrivalDistance = 1f;
    public Vector2 roamPauseRange = new Vector2(0.5f, 1.5f);

    [Header("Support")]
    public float supportHoldDistance = 2f;
    public float supportPointTolerance = 1.2f;
    public float supportOrbitRadius = 2.5f;
    public float supportRepathInterval = 0.75f;
    public float supportPlayerFlankDistance = 4f;
    public float supportPlayerFlankRefreshInterval = 0.5f;

    [Header("Alert")]
    public float alertChaseDuration = 6f;

    [Header("Hit Recoil")]
    public float hitRecoilDistance = 2f;
    public float hitRetreatDuration = 0.6f;
}
