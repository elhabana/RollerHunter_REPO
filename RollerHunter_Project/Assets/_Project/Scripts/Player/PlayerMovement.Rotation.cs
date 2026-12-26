using UnityEngine;

public partial class PlayerMovement
{
    public void OverrideRotationFromAim(Vector3 lookDirection, float duration)
    {
        if (lookDirection.sqrMagnitude < 0.01f)
            return;

        aimLookDirection = lookDirection.normalized;
        aimRotationEndTime = Time.time + duration;
        isAimRotationOverriding = true;
    }

    private void HandleRotation()
    {
        if (isAimRotationOverriding)
        {
            if (Time.time <= aimRotationEndTime)
            {
                Quaternion aimTargetRotation = Quaternion.LookRotation(aimLookDirection);
                Quaternion aimSmoothRotation = Quaternion.Slerp(
                    rb.rotation,
                    aimTargetRotation,
                    rotationSpeed * Time.fixedDeltaTime
                );

                rb.MoveRotation(aimSmoothRotation);
                return;
            }

            isAimRotationOverriding = false;
        }

        Vector3 horizontalVelocity = GetHorizontalVelocity();

        if (horizontalVelocity.sqrMagnitude < 0.01f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(horizontalVelocity.normalized);
        Quaternion smoothRotation = Quaternion.Slerp(
            rb.rotation,
            targetRotation,
            rotationSpeed * Time.fixedDeltaTime
        );

        rb.MoveRotation(smoothRotation);
    }
}
