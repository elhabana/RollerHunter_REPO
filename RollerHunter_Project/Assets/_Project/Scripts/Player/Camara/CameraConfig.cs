using UnityEngine;

[CreateAssetMenu(fileName = "CameraConfig", menuName = "Roller Hunter/Configs/Camera Config")]
public class CameraConfig : ScriptableObject
{
    private const float MinMouseSensitivity = 1f;
    private const float MaxMouseSensitivity = 200f;

    [Header("Follow")]
    public float followSpeed = 10f;
    public bool snapFollowDuringAutoAim = true;
    public float autoAimFollowSpeedMultiplier = 3f;

    [Header("Rotation")]
    [Range(MinMouseSensitivity, MaxMouseSensitivity)] public float mouseSensitivity = 70f;
    public float minPitch = -20f;
    public float maxPitch = 60f;
    public float autoAimRotationSpeed = 10f;

    [Header("Camera Distance")]
    public float defaultDistance = 6f;
    public float minDistance = 1.5f;
    public float collisionRadius = 0.3f;
    public float collisionOffset = 0.2f;
    public float distanceSmoothSpeed = 10f;
    public float collisionRetractionSpeed = 30f;
    public bool useNearClipCollisionCheck = true;
    public float nearClipCollisionPadding = 0.05f;
    public int overlapResolutionSteps = 6;

    [Header("Aim Zoom")]
    public float aimFieldOfView = 52f;
    public float aimZoomSpeed = 10f;

    [Header("Speed FOV")]
    public bool enableSpeedFieldOfView = true;
    public float speedFovStartSpeed = 10f;
    public float speedFovMaxSpeed = 24f;
    public float speedFovBonus = 8f;
    public float speedFovSmoothSpeed = 6f;

    [Header("Dash FOV")]
    public float dashFovBonus = 10f;
    public float dashFovHoldDuration = 0.18f;
    public float dashFovInSpeed = 35f;
    public float dashFovOutSpeed = 12f;

    private void OnValidate()
    {
        mouseSensitivity = Mathf.Clamp(mouseSensitivity, MinMouseSensitivity, MaxMouseSensitivity);
        dashFovBonus = Mathf.Max(0f, dashFovBonus);
        dashFovHoldDuration = Mathf.Max(0f, dashFovHoldDuration);
        dashFovInSpeed = Mathf.Max(0.01f, dashFovInSpeed);
        dashFovOutSpeed = Mathf.Max(0.01f, dashFovOutSpeed);
    }
}
