using UnityEngine;

public partial class GameOverMenuController
{
    private void DisablePlayerGameplay()
    {
        if (playerMovement != null)
        {
            Rigidbody playerRigidbody = playerMovement.GetComponent<Rigidbody>();

            if (playerRigidbody != null)
            {
                playerRigidbody.linearVelocity = Vector3.zero;
                playerRigidbody.angularVelocity = Vector3.zero;
            }

            playerMovement.enabled = false;
        }

        if (playerCombat != null)
        {
            playerCombat.enabled = false;
        }

        if (playerDash != null)
        {
            playerDash.enabled = false;
        }

        if (weaponShooter != null)
        {
            weaponShooter.SetAiming(false);
            weaponShooter.enabled = false;
        }

        if (cameraController != null)
        {
            cameraController.enabled = false;
        }
    }

    private void DestroyPlayerAfterCameraSwitch()
    {
        ResolvePlayerReferences();

        if (playerHealth == null)
            return;

        bool shouldDestroyPlayer = destroyPlayerOnGameOver || playerHealth.DestroyOnDeath;

        if (!shouldDestroyPlayer)
            return;

        playerHealth.DestroyPlayerObject();
    }
}
