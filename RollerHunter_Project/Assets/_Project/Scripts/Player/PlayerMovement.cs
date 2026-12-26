using System;
using UnityEngine;

public partial class PlayerMovement : MonoBehaviour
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

    private Vector3 GetHorizontalVelocity()
    {
        return new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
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
