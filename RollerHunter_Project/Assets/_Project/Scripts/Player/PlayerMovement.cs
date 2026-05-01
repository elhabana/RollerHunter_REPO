using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Speed")]
    [SerializeField] private float maxForwardSpeed = 10f;
    [SerializeField] private float acceleration = 8f;
    [SerializeField] private float deceleration = 3f;

    [Header("Turning")]
    [SerializeField] private float rotationSpeed = 140f;
    [SerializeField] private float highSpeedTurnMultiplier = 0.6f;

    [Header("Skate Feel")]
    [SerializeField] private float directionResponsiveness = 4f;
    [SerializeField] private float reverseSpeedMultiplier = 0.5f;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 7f;
    [SerializeField] private float groundCheckDistance = 1.2f;
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody rb;
    private float moveInput;
    private float turnInput;
    private bool jumpPressed;
    private bool isGrounded;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        moveInput = Input.GetAxisRaw("Vertical");
        turnInput = Input.GetAxisRaw("Horizontal");

        if (Input.GetKeyDown(KeyCode.Space))
            jumpPressed = true;
    }

    private void FixedUpdate()
    {
        CheckGround();
        HandleRotation();
        HandleMovement();
        HandleJump();
    }

    private void HandleRotation()
    {
        float currentSpeed = GetHorizontalVelocity().magnitude;
        float speedRatio = Mathf.Clamp01(currentSpeed / maxForwardSpeed);

        float turnFactor = Mathf.Lerp(1f, highSpeedTurnMultiplier, speedRatio);
        float turnAmount = turnInput * rotationSpeed * turnFactor * Time.fixedDeltaTime;

        Quaternion turnRotation = Quaternion.Euler(0f, turnAmount, 0f);
        rb.MoveRotation(rb.rotation * turnRotation);
    }

    private void HandleMovement()
    {
        Vector3 currentHorizontalVelocity = GetHorizontalVelocity();

        float targetSpeed = moveInput > 0f
            ? moveInput * maxForwardSpeed
            : moveInput * maxForwardSpeed * reverseSpeedMultiplier;

        Vector3 targetVelocity = transform.forward * targetSpeed;

        float speedControl = Mathf.Abs(moveInput) > 0.01f ? acceleration : deceleration;

        Vector3 newHorizontalVelocity = Vector3.Lerp(
            currentHorizontalVelocity,
            targetVelocity,
            directionResponsiveness * speedControl * Time.fixedDeltaTime
        );

        rb.linearVelocity = new Vector3(
            newHorizontalVelocity.x,
            rb.linearVelocity.y,
            newHorizontalVelocity.z
        );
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
