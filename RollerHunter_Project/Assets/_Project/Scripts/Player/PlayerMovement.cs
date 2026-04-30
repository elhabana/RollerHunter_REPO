using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float acceleration = 12f;
    [SerializeField] private float deceleration = 10f;
    [SerializeField] private float rotationSpeed = 120f;
    [SerializeField] private float maxSpeed = 10f;

    private Rigidbody rb;

    private float moveInput;
    private float turnInput;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        ReadInput();
    }

    private void FixedUpdate()
    {
        HandleRotation();
        HandleMovement();
        LimitSpeed();
    }

    private void ReadInput()
    {
        moveInput = Input.GetAxisRaw("Vertical");
        turnInput = Input.GetAxisRaw("Horizontal");
    }

    private void HandleRotation()
    {
        float turnAmount = turnInput * rotationSpeed * Time.fixedDeltaTime;
        Quaternion turnRotation = Quaternion.Euler(0f, turnAmount, 0f);

        rb.MoveRotation(rb.rotation * turnRotation);
    }

    private void HandleMovement()
    {
        Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        Vector3 targetVelocity = transform.forward * moveInput * moveSpeed;

        float control = Mathf.Abs(moveInput) > 0.01f ? acceleration : deceleration;

        Vector3 newVelocity = Vector3.Lerp(horizontalVelocity, targetVelocity, control * Time.fixedDeltaTime);

        rb.linearVelocity = new Vector3(newVelocity.x, rb.linearVelocity.y, newVelocity.z);
    }

    private void LimitSpeed()
    {
        Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        if (horizontalVelocity.magnitude <= maxSpeed)
            return;

        Vector3 limitedVelocity = horizontalVelocity.normalized * maxSpeed;
        rb.linearVelocity = new Vector3(limitedVelocity.x, rb.linearVelocity.y, rb.linearVelocity.z);
    }
}
