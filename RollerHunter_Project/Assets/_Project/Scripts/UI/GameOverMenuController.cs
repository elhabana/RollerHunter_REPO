using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class GameOverMenuController : MonoBehaviour
{
    private const string DefaultGameplayCameraName = "MainCamera";
    private const string DefaultDeadCameraName = "DeadCam";

    public static bool IsGameOverVisible { get; private set; }

    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerDeathCameraSwitch playerDeathCameraSwitch;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private PlayerDash playerDash;
    [SerializeField] private WeaponShooter weaponShooter;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private ScoreManager scoreManager;
    [SerializeField] private LeaderboardScrollViewUI leaderboardScrollViewUI;
    [SerializeField] private UILoading loadingPanel;

    [Header("Scenes")]
    [SerializeField] private string gameplaySceneName = "Gameplay";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Loading")]
    [SerializeField] private string loadingMessage = "Loading";
    [SerializeField] [Range(0.1f, 0.9f)] private float sceneLoadProgressShare = 0.65f;

    [Header("Behavior")]
    [SerializeField] private bool pauseGameOnPlayerDeath = false;
    [SerializeField] private bool pauseGameOnExternalGameOver = false;
    [SerializeField] private bool destroyPlayerOnGameOver = true;

    private bool hasShownGameOver;
    private bool isSubscribedToPlayerDeath;
    private bool isLoadingScene;

}
