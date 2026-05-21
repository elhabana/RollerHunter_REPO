using UnityEngine;

public partial class PlayerMovement
{
    private void HandleMovement()
    {
        Vector3 cameraForward = cameraTransform.forward;
        Vector3 cameraRight = cameraTransform.right;

        cameraForward.y = 0f;
        cameraRight.y = 0f;

        cameraForward.Normalize();
        cameraRight.Normalize();

        moveDirection = (cameraForward * moveInput.y + cameraRight * moveInput.x).normalized;
        Vector3 currentHorizontalVelocity = GetHorizontalVelocity();
        float controlFactor = isGrounded ? 1f : airControlPercent;
        float currentMoveSpeed = isOnPath ? moveSpeed * pathSpeedMultiplier : moveSpeed;
        Vector3 newHorizontalVelocity;

        if (IsAimingMovementActive)
        {
            newHorizontalVelocity = ResolveAimingHorizontalVelocity(
                currentHorizontalVelocity,
                currentMoveSpeed,
                controlFactor
            );
        }
        else if (moveDirection.sqrMagnitude < 0.001f)
        {
            newHorizontalVelocity = Vector3.MoveTowards(
                currentHorizontalVelocity,
                Vector3.zero,
                deceleration * controlFactor * Time.fixedDeltaTime
            );
        }
        else
        {
            newHorizontalVelocity = ResolveSkatingHorizontalVelocity(
                currentHorizontalVelocity,
                currentMoveSpeed,
                controlFactor
            );
        }

        rb.linearVelocity = new Vector3(
            newHorizontalVelocity.x,
            rb.linearVelocity.y,
            newHorizontalVelocity.z
        );
    }

    private Vector3 ResolveSkatingHorizontalVelocity(
        Vector3 currentHorizontalVelocity,
        float currentMoveSpeed,
        float controlFactor)
    {
        float currentSpeed = currentHorizontalVelocity.magnitude;
        float speedRatio = currentMoveSpeed > 0.01f ? Mathf.Clamp01(currentSpeed / currentMoveSpeed) : 0f;
        float steeringResponsiveness = Mathf.Lerp(
            directionResponsiveness,
            highSpeedTurnResponsiveness,
            speedRatio
        );

        Vector3 currentDirection = currentSpeed > 0.01f
            ? currentHorizontalVelocity / currentSpeed
            : moveDirection;

        float alignment = Vector3.Dot(currentDirection, moveDirection);
        float reverseFactor = alignment < 0f ? reverseTurnMultiplier : 1f;

        Vector3 steeredDirection = Vector3.Slerp(
            currentDirection,
            moveDirection,
            steeringResponsiveness * reverseFactor * controlFactor * Time.fixedDeltaTime
        ).normalized;

        float targetSpeed = currentMoveSpeed * moveInput.magnitude;
        float speedStep = acceleration * controlFactor * Time.fixedDeltaTime;
        float nextSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, speedStep);

        nextSpeed = ApplyTurnSpeedPenalty(nextSpeed, currentSpeed, targetSpeed, alignment, controlFactor);
        return steeredDirection * nextSpeed;
    }

    private float ApplyTurnSpeedPenalty(
        float nextSpeed,
        float currentSpeed,
        float targetSpeed,
        float alignment,
        float controlFactor)
    {
        if (currentSpeed > 0.01f && alignment < turnSpeedLossStartAlignment)
        {
            float turnPenaltyT = Mathf.InverseLerp(turnSpeedLossStartAlignment, -1f, alignment);
            float retainedSpeed = Mathf.Lerp(sharpTurnSpeedRetention, reverseTurnSpeedRetention, turnPenaltyT);
            float penalizedTargetSpeed = targetSpeed * retainedSpeed;
            float turnBrakeStep = turnSpeedLossDeceleration * controlFactor * Time.fixedDeltaTime;

            nextSpeed = Mathf.MoveTowards(nextSpeed, penalizedTargetSpeed, turnBrakeStep);
        }

        if (alignment < -0.15f && currentSpeed > targetSpeed)
        {
            nextSpeed = Mathf.MoveTowards(
                nextSpeed,
                targetSpeed * 0.25f,
                brakingDeceleration * controlFactor * Time.fixedDeltaTime
            );
        }

        return nextSpeed;
    }

    private Vector3 ResolveAimingHorizontalVelocity(
        Vector3 currentHorizontalVelocity,
        float currentMoveSpeed,
        float controlFactor)
    {
        float aimingMoveSpeed = currentMoveSpeed * aimingSpeedMultiplier;

        if (moveDirection.sqrMagnitude < 0.001f)
        {
            return Vector3.MoveTowards(
                currentHorizontalVelocity,
                Vector3.zero,
                aimingDeceleration * controlFactor * Time.fixedDeltaTime
            );
        }

        Vector3 targetVelocity = moveDirection * aimingMoveSpeed * moveInput.magnitude;

        return Vector3.MoveTowards(
            currentHorizontalVelocity,
            targetVelocity,
            aimingAcceleration * controlFactor * Time.fixedDeltaTime
        );
    }
}
