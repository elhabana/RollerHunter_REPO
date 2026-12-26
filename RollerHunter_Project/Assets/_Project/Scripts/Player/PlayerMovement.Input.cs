using UnityEngine;

public partial class PlayerMovement
{
    private void ReadInput()
    {
        if (UILoading.IsAnyVisible)
        {
            moveInput = Vector2.zero;
            return;
        }

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        moveInput = new Vector2(horizontal, vertical).normalized;

        if (Input.GetKeyDown(KeyCode.Space))
            jumpPressed = true;
    }
}
