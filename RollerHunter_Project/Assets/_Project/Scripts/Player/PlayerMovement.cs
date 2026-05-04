using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTransform;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 10f;
    [SerializeField] private float acceleration = 8f;
    [SerializeField] private float deceleration = 3f;
    [SerializeField] private float directionResponsiveness = 4f;
    [SerializeField] private float rotationSpeed = 10f;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 7f;
    [SerializeField] private float groundCheckDistance = 1.2f;
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody rb;
    private Vector2 moveInput;
    private Vector3 moveDirection;
    private bool jumpPressed;
    private bool isGrounded;

    private bool isAimRotationOverriding;
    private Vector3 aimLookDirection;
    private float aimRotationEndTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }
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
        Vector3 currentHorizontalVelocity = GetHorizontalVelocity();

        Vector3 cameraForward = cameraTransform.forward;
        Vector3 cameraRight = cameraTransform.right;

        cameraForward.y = 0f;
        cameraRight.y = 0f;

        cameraForward.Normalize();
        cameraRight.Normalize();

        moveDirection = (cameraForward * moveInput.y + cameraRight * moveInput.x).normalized;

        Vector3 targetVelocity = moveDirection * moveSpeed;

        float control = moveInput.sqrMagnitude > 0.01f ? acceleration : deceleration;

        Vector3 newHorizontalVelocity = Vector3.Lerp(
            currentHorizontalVelocity,
            targetVelocity,
            directionResponsiveness * control * Time.fixedDeltaTime
        );

        rb.linearVelocity = new Vector3(
            newHorizontalVelocity.x,
            rb.linearVelocity.y,
            newHorizontalVelocity.z
        );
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

        jumpPressed = false;
    }

    private void CheckGround()
    {
        isGrounded = Physics.Raycast(
            transform.position,
            Vector3.down,
            groundCheckDistance,
            groundLayer
        );
    }

    private Vector3 GetHorizontalVelocity()
    {
        return new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
    }
}
