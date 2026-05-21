using System;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private WeaponShooter weaponShooter;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 14f;
    [SerializeField] private float pathSpeedMultiplier = 1.2f;
    [SerializeField] private float acceleration = 24f;
    [SerializeField] private float deceleration = 12f;
    [SerializeField] private float directionResponsiveness = 10f;
    [SerializeField] private float rotationSpeed = 14f;
    [SerializeField] private float brakingDeceleration = 20f;
    [SerializeField] private float highSpeedTurnResponsiveness = 3f;
    [SerializeField] private float reverseTurnMultiplier = 0.45f;
    [SerializeField] [Range(-1f, 1f)] private float turnSpeedLossStartAlignment = 0.35f;
    [SerializeField] [Range(0f, 1f)] private float sharpTurnSpeedRetention = 0.7f;
    [SerializeField] [Range(0f, 1f)] private float reverseTurnSpeedRetention = 0.2f;
    [SerializeField] private float turnSpeedLossDeceleration = 28f;
    [SerializeField] private float airControlPercent = 0.55f;

    [Header("Aiming Movement")]
    [SerializeField] [Range(0f, 1f)] private float aimingSpeedMultiplier = 0.7f;
    [SerializeField] [Min(0f)] private float aimingAcceleration = 60f;
    [SerializeField] [Min(0f)] private float aimingDeceleration = 70f;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 7f;
    [SerializeField] private float groundCheckDistance = 1.2f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private string pathTag = "Caminos";

    private Rigidbody rb;
    private Vector2 moveInput;
    private Vector3 moveDirection;
    private bool jumpPressed;
    private bool isGrounded;
    private bool isOnPath;
    private bool hasCheckedGround;
    private bool hasWarnedMissingPathTag;

    private bool isAimRotationOverriding;
    private Vector3 aimLookDirection;
    private float aimRotationEndTime;

    public bool IsGrounded => isGrounded;
    public bool IsOnPath => isOnPath;
    public bool HasMoveInput => moveInput.sqrMagnitude > 0.01f;
    public bool IsAimingMovementActive => weaponShooter != null && weaponShooter.IsAiming && isGrounded;
    public float CurrentPlanarSpeed => GetHorizontalVelocity().magnitude;
    public Vector3 CurrentPlanarVelocity => GetHorizontalVelocity();
    public event Action Jumped;
    public event Action Landed;

    private void Awake()
    {
        NormalizePathTag();
        NormalizeAimingMovementSettings();

        if (weaponShooter == null)
        {
            weaponShooter = GetComponentInChildren<WeaponShooter>(true);
        }

        rb = GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }

    private void OnValidate()
    {
        NormalizePathTag();
        NormalizeAimingMovementSettings();
    }

    private void Update()
    {
        ReadInput();
    }

    private void FixedUpdate()
    {
        CheckGround();
        HandleMovement();
        HandleRotation();
        HandleJump();
    }

    public void OverrideRotationFromAim(Vector3 lookDirection, float duration)
    {
        if (lookDirection.sqrMagnitude < 0.01f)
            return;

        aimLookDirection = lookDirection.normalized;
        aimRotationEndTime = Time.time + duration;
        isAimRotationOverriding = true;
    }

    private void ReadInput()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        moveInput = new Vector2(horizontal, vertical).normalized;

        if (Input.GetKeyDown(KeyCode.Space))
            jumpPressed = true;
    }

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

            newHorizontalVelocity = steeredDirection * nextSpeed;
        }

        rb.linearVelocity = new Vector3(
            newHorizontalVelocity.x,
            rb.linearVelocity.y,
            newHorizontalVelocity.z
        );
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

    public void ApplyPlanarImpulse(Vector3 impulse)
    {
        if (impulse.sqrMagnitude < 0.0001f)
            return;

        Vector3 planarImpulse = new Vector3(impulse.x, 0f, impulse.z);
        rb.AddForce(planarImpulse, ForceMode.Impulse);
    }

    public void ApplyMoveSpeedMultiplier(float multiplier)
    {
        if (multiplier <= 0f)
            return;

        moveSpeed *= multiplier;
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

        Vector3 lookDirection = horizontalVelocity.normalized;

        Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
        Quaternion smoothRotation = Quaternion.Slerp(
            rb.rotation,
            targetRotation,
            rotationSpeed * Time.fixedDeltaTime
        );

        rb.MoveRotation(smoothRotation);
    }

    private void HandleJump()
    {
        if (!jumpPressed)
            return;

        if (!isGrounded)
        {
            jumpPressed = false;
            return;
        }

        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;
        rb.linearVelocity = velocity;

        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        Jumped?.Invoke();

        jumpPressed = false;
    }

    private void CheckGround()
    {
        bool wasGrounded = isGrounded;

        if (Physics.Raycast(
            transform.position,
            Vector3.down,
            out RaycastHit hit,
            groundCheckDistance,
            groundLayer))
        {
            isGrounded = true;
            isOnPath = HasPathTag(hit.collider);

            if (hasCheckedGround && !wasGrounded)
            {
                Landed?.Invoke();
            }

            hasCheckedGround = true;
            return;
        }

        isGrounded = false;
        isOnPath = false;
        hasCheckedGround = true;
    }

    private Vector3 GetHorizontalVelocity()
    {
        return new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
    }

    private bool HasPathTag(Collider hitCollider)
    {
        if (hitCollider == null || string.IsNullOrWhiteSpace(pathTag))
            return false;

        string colliderTag = hitCollider.tag;
        bool hasPathSurface = colliderTag == pathTag;

        if (!hasPathSurface && !hasWarnedMissingPathTag && pathTag != "Caminos" && colliderTag == "Caminos")
        {
            Debug.LogWarning(
                "El componente PlayerMovement tenia guardado el tag '" + pathTag +
                "'. Se ha detectado la superficie con tag 'Caminos'. Revisa el Inspector si quieres dejarlo actualizado."
            );
            hasWarnedMissingPathTag = true;
        }

        return hasPathSurface;
    }

    private void NormalizePathTag()
    {
        if (string.IsNullOrWhiteSpace(pathTag) || pathTag == "camino" || pathTag == "caminos")
        {
            pathTag = "Caminos";
        }
    }

    private void NormalizeAimingMovementSettings()
    {
        aimingSpeedMultiplier = Mathf.Clamp01(aimingSpeedMultiplier);
        aimingAcceleration = Mathf.Max(0f, aimingAcceleration);
        aimingDeceleration = Mathf.Max(0f, aimingDeceleration);
    }
}
