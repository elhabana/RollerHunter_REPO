using UnityEngine;

public partial class GameOverMenuController
{
    private void EnsureDeathCameraSwitchReference()
    {
        if (playerDeathCameraSwitch != null)
            return;

        if (playerHealth != null)
        {
            playerDeathCameraSwitch = playerHealth.GetComponent<PlayerDeathCameraSwitch>() ??
                playerHealth.GetComponentInParent<PlayerDeathCameraSwitch>() ??
                playerHealth.GetComponentInChildren<PlayerDeathCameraSwitch>(true);
        }

        if (playerDeathCameraSwitch != null)
            return;

        playerDeathCameraSwitch = GameplayReferenceCache.FindFirst<PlayerDeathCameraSwitch>();
    }

    private void ResolvePlayerReferences()
    {
        if (playerHealth == null)
        {
            playerHealth = GetComponent<PlayerHealth>() ??
                GetComponentInParent<PlayerHealth>() ??
                GetComponentInChildren<PlayerHealth>(true);
        }

        if (playerHealth == null)
        {
            Transform root = transform.root;

            if (root != null)
            {
                playerHealth = root.GetComponentInChildren<PlayerHealth>(true);
            }
        }

        if (playerHealth == null)
        {
            playerHealth = GameplayReferenceCache.GetPlayerHealth();
        }

        if (playerHealth == null)
            return;

        if (playerMovement == null)
        {
            playerMovement = playerHealth.GetComponent<PlayerMovement>() ??
                playerHealth.GetComponentInParent<PlayerMovement>() ??
                playerHealth.GetComponentInChildren<PlayerMovement>(true);
        }

        if (playerCombat == null)
        {
            playerCombat = playerHealth.GetComponent<PlayerCombat>() ??
                playerHealth.GetComponentInParent<PlayerCombat>() ??
                playerHealth.GetComponentInChildren<PlayerCombat>(true);
        }

        if (playerDash == null)
        {
            playerDash = playerHealth.GetComponent<PlayerDash>() ??
                playerHealth.GetComponentInParent<PlayerDash>() ??
                playerHealth.GetComponentInChildren<PlayerDash>(true);
        }

        if (weaponShooter == null)
        {
            weaponShooter = playerHealth.GetComponent<WeaponShooter>() ??
                playerHealth.GetComponentInParent<WeaponShooter>() ??
                playerHealth.GetComponentInChildren<WeaponShooter>(true);
        }

        if (cameraController == null)
        {
            cameraController = playerHealth.GetComponent<CameraController>() ??
                playerHealth.GetComponentInParent<CameraController>() ??
                playerHealth.GetComponentInChildren<CameraController>(true);
        }

        if (scoreManager == null)
        {
            scoreManager = GameplayReferenceCache.GetScoreManager() ??
                playerHealth.GetComponent<ScoreManager>() ??
                playerHealth.GetComponentInParent<ScoreManager>() ??
                playerHealth.GetComponentInChildren<ScoreManager>(true) ??
                GameplayReferenceCache.FindFirst<ScoreManager>();
        }
    }

    private void SubscribeToPlayerDeath()
    {
        if (isSubscribedToPlayerDeath || playerHealth == null)
            return;

        playerHealth.OnDied += ShowGameOverFromPlayerDeath;
        isSubscribedToPlayerDeath = true;
    }

    private void UnsubscribeFromPlayerDeath()
    {
        if (!isSubscribedToPlayerDeath || playerHealth == null)
            return;

        playerHealth.OnDied -= ShowGameOverFromPlayerDeath;
        isSubscribedToPlayerDeath = false;
    }

    private void ForceDeadCameraFallback()
    {
        GameObject deadCameraObject = playerDeathCameraSwitch != null
            ? playerDeathCameraSwitch.DeadCamera
            : null;

        if (deadCameraObject == null)
        {
            deadCameraObject = GameplayReferenceCache.FindSceneObjectByName(DefaultDeadCameraName);
        }

        Camera[] sceneCameras = playerHealth != null && playerHealth.transform.root != null
            ? playerHealth.transform.root.GetComponentsInChildren<Camera>(true)
            : FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int i = 0; i < sceneCameras.Length; i++)
        {
            Camera cameraComponent = sceneCameras[i];

            if (cameraComponent == null)
                continue;

            GameObject cameraObject = cameraComponent.gameObject;
            bool isDeadCamera = deadCameraObject != null &&
                (cameraObject == deadCameraObject || cameraObject.transform.IsChildOf(deadCameraObject.transform));

            AudioListener audioListener = cameraObject.GetComponentInChildren<AudioListener>(true);

            if (audioListener != null)
            {
                audioListener.enabled = isDeadCamera;
            }

            cameraObject.SetActive(isDeadCamera);
        }

        if (deadCameraObject == null)
        {
            GameObject gameplayCameraObject = playerDeathCameraSwitch != null
                ? playerDeathCameraSwitch.GameplayCamera
                : null;

            if (gameplayCameraObject == null)
            {
                gameplayCameraObject = GameplayReferenceCache.FindSceneObjectByName(DefaultGameplayCameraName);
            }

            if (gameplayCameraObject != null)
            {
                gameplayCameraObject.SetActive(false);
            }
        }
    }
}
