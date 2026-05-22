using UnityEngine;

public partial class CameraController
{
    private void UpdateAimZoom()
    {
        if (controlledCamera == null)
            return;

        float targetFieldOfView = isAimZoomActive ? aimFieldOfView : ResolveSpeedFieldOfView();
        float activeZoomSpeed = isAimZoomActive ? aimZoomSpeed : Mathf.Max(0.01f, speedFovSmoothSpeed);

        controlledCamera.fieldOfView = Mathf.Lerp(
            controlledCamera.fieldOfView,
            targetFieldOfView,
            activeZoomSpeed * Time.deltaTime
        );
    }

    private float ResolveSpeedFieldOfView()
    {
        if (playerMovement == null && target != null)
        {
            playerMovement = target.GetComponentInParent<PlayerMovement>();
        }

        if (!enableSpeedFieldOfView || playerMovement == null || speedFovBonus <= 0f)
            return defaultFieldOfView;

        float maxSpeed = Mathf.Max(speedFovStartSpeed + 0.01f, speedFovMaxSpeed);
        float speedRatio = Mathf.InverseLerp(speedFovStartSpeed, maxSpeed, playerMovement.CurrentPlanarSpeed);
        return defaultFieldOfView + speedFovBonus * speedRatio;
    }

    private void ApplyConfigIfAssigned()
    {
        if (cameraConfig == null)
            return;

        followSpeed = cameraConfig.followSpeed;
        snapFollowDuringAutoAim = cameraConfig.snapFollowDuringAutoAim;
        autoAimFollowSpeedMultiplier = cameraConfig.autoAimFollowSpeedMultiplier;
        mouseSensitivity = GetSavedMouseSensitivity(cameraConfig.mouseSensitivity);
        minPitch = cameraConfig.minPitch;
        maxPitch = cameraConfig.maxPitch;
        autoAimRotationSpeed = cameraConfig.autoAimRotationSpeed;
        defaultDistance = cameraConfig.defaultDistance;
        minDistance = cameraConfig.minDistance;
        collisionRadius = cameraConfig.collisionRadius;
        collisionOffset = cameraConfig.collisionOffset;
        distanceSmoothSpeed = cameraConfig.distanceSmoothSpeed;
        collisionRetractionSpeed = cameraConfig.collisionRetractionSpeed;
        useNearClipCollisionCheck = cameraConfig.useNearClipCollisionCheck;
        nearClipCollisionPadding = cameraConfig.nearClipCollisionPadding;
        overlapResolutionSteps = cameraConfig.overlapResolutionSteps;
        aimFieldOfView = cameraConfig.aimFieldOfView;
        aimZoomSpeed = cameraConfig.aimZoomSpeed;
        enableSpeedFieldOfView = cameraConfig.enableSpeedFieldOfView;
        speedFovStartSpeed = cameraConfig.speedFovStartSpeed;
        speedFovMaxSpeed = cameraConfig.speedFovMaxSpeed;
        speedFovBonus = cameraConfig.speedFovBonus;
        speedFovSmoothSpeed = cameraConfig.speedFovSmoothSpeed;
    }
}
