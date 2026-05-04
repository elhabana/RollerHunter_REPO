using UnityEngine;

public class PlayerDeathCameraSwitch : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private GameObject gameplayCamera;
    [SerializeField] private GameObject deadCamera;

    private void Start()
    {
        if (deadCamera != null)
        {
            deadCamera.SetActive(false);
        }

        if (gameplayCamera != null)
        {
            gameplayCamera.SetActive(true);
        }
    }

    private void OnEnable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDied += SwitchToDeadCamera;
        }
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDied -= SwitchToDeadCamera;
        }
    }

    private void SwitchToDeadCamera()
    {
        if (gameplayCamera != null)
        {
            gameplayCamera.SetActive(false);
        }

        if (deadCamera != null)
        {
            deadCamera.SetActive(true);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("Cambio a DeadCam");
    }
}
