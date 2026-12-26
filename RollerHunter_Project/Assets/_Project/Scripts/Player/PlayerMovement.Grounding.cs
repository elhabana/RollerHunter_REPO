using UnityEngine;

public partial class PlayerMovement
{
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
}
