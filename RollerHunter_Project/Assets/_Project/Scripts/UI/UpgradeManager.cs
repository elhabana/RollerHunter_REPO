using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class UpgradeManager : MonoBehaviour
{
    public static bool IsUpgradeMenuOpen { get; private set; }

    private enum UpgradeCategory
    {
        Damage,
        Health,
        Speed
    }

    private struct UpgradeOption
    {
        public UpgradeCategory Category;
        public string Title;
        public string Description;
        public Action Apply;
    }

    [Header("References")]
    [SerializeField] private GameObject upgradesCameraObject;
    [SerializeField] private GameObject upgradesMenuRoot;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerDash playerDash;
    [SerializeField] private WeaponShooter weaponShooter;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private EnemyDifficultyScaler enemyDifficultyScaler;

    [Header("Pause")]
    [SerializeField] private bool pauseGameplay = true;

    [Header("Upgrade UI")]
    [SerializeField] [Min(1)] private int optionSlotsToShow = 3;
    [SerializeField] private string upgradeButtonText = "UPGRADE";
    [SerializeField] private GameObject[] gameplayUiRootsToHideDuringUpgrades;

    [Header("Upgrade Timing")]
    [SerializeField] [Min(0f)] private float delayBeforeUpgradeUi = 2.5f;
    [SerializeField] [Min(0f)] private float minimumUpgradeFadeInDuration = 0.6f;

    [Header("Camera Fade")]
    [SerializeField] private float cameraFadeInDuration = 0.35f;
    [SerializeField] private float cameraFadeOutDuration = 0.25f;
    [SerializeField] private Color cameraFadeColor = Color.black;

    private readonly List<Button> optionButtons = new List<Button>(3);
    private readonly List<TextMeshProUGUI> optionTitleLabels = new List<TextMeshProUGUI>(3);
    private readonly List<TextMeshProUGUI> optionValueLabels = new List<TextMeshProUGUI>(3);
    private readonly List<TextMeshProUGUI> optionButtonLabels = new List<TextMeshProUGUI>(3);
    private readonly List<GameObject> optionRoots = new List<GameObject>(3);
    private UpgradeMenuView upgradeMenuView;
    private bool selectionMade;
    private bool previousCameraActive;
    private float previousTimeScale = 1f;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLockMode;
    private GameObject fadeOverlayObject;
    private CanvasGroup fadeOverlayCanvasGroup;
    private Image fadeOverlayImage;
    private CanvasGroup upgradesMenuCanvasGroup;
    private GameObject[] hiddenGameplayUiRoots;
    private bool[] hiddenGameplayUiPreviousActiveStates;

    private void Awake()
    {
        IsUpgradeMenuOpen = false;
        ResolveReferences();
        EnsureMenu();
        SetUpgradeUiVisible(false);
    }

    private void OnDisable()
    {
        IsUpgradeMenuOpen = false;
    }

    public IEnumerator ShowUpgradeSelection()
    {
        ResolveReferences();
        EnsureMenu();

        if (optionButtons.Count == 0)
        {
            ApplyEnemyScaling();
            yield break;
        }

        selectionMade = false;
        ConfigureOptions();
        yield return WaitBeforeUpgradeUi();
        yield return ShowUpgradeUi();

        while (!selectionMade)
        {
            yield return null;
        }

        yield return HideUpgradeUi();
    }

}
