using UnityEngine;

public partial class CameraController
{
    private void RotateCamera()
    {
        if (!isMouseCaptured && !isAutoAimControlling)
            return;

        if (isAutoAimControlling)
        {
            RotateTowardsAutoAimPoint();
            return;
        }

        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        yaw += mouseX * mouseSensitivity * Time.deltaTime;
        pitch -= mouseY * mouseSensitivity * Time.deltaTime;

        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void RotateTowardsAutoAimPoint()
    {
        Quaternion desiredRigRotation = SolveAutoAimRigRotation();
        Vector3 desiredEulerAngles = desiredRigRotation.eulerAngles;

        float targetYaw = desiredEulerAngles.y;
        float targetPitch = NormalizeAngle(desiredEulerAngles.x);
        targetPitch = Mathf.Clamp(targetPitch, minPitch, maxPitch);

        yaw = Mathf.LerpAngle(yaw, targetYaw, autoAimRotationSpeed * Time.deltaTime);
        pitch = Mathf.Lerp(pitch, targetPitch, autoAimRotationSpeed * Time.deltaTime);

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private Quaternion SolveAutoAimRigRotation()
    {
        if (cameraTransform == null || cameraTransform.parent != transform)
        {
            Vector3 direction = autoAimWorldPoint - transform.position;

            if (direction.sqrMagnitude < 0.001f)
                return transform.rotation;

            return Quaternion.LookRotation(direction.normalized);
        }

        Quaternion localCameraRotation = cameraTransform.localRotation;
        Vector3 localCameraPosition = cameraTransform.localPosition;
        Quaternion candidateRigRotation = transform.rotation;

        // The camera is orbiting around the rig pivot, so we iterate a few times
        // to solve both its final world position and the required forward vector.
        for (int i = 0; i < 3; i++)
        {
            Vector3 candidateCameraPosition = transform.position + (candidateRigRotation * localCameraPosition);
            Vector3 direction = autoAimWorldPoint - candidateCameraPosition;

            if (direction.sqrMagnitude < 0.001f)
                return candidateRigRotation;

            Quaternion desiredCameraRotation = Quaternion.LookRotation(direction.normalized);
            candidateRigRotation = desiredCameraRotation * Quaternion.Inverse(localCameraRotation);
        }

        return candidateRigRotation;
    }

    private float NormalizeAngle(float angle)
    {
        if (angle > 180f)
            angle -= 360f;

        return angle;
    }

    private void FollowTarget()
    {
        if (target == null)
            return;

        if (isAutoAimControlling && snapFollowDuringAutoAim)
        {
            transform.position = target.position;
            return;
        }

        float activeFollowSpeed = isAutoAimControlling
            ? followSpeed * autoAimFollowSpeedMultiplier
            : followSpeed;

        transform.position = Vector3.Lerp(
            transform.position,
            target.position,
            activeFollowSpeed * Time.deltaTime
        );
    }
}
