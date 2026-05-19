using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UpgradeManager : MonoBehaviour
{
    private struct UpgradeOption
    {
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
        ResolveReferences();
        EnsureMenu();
        SetUpgradeUiVisible(false);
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

    private void ConfigureOptions()
    {
        List<UpgradeOption> pool = BuildUpgradePool();

        int targetCount = Mathf.Min(optionButtons.Count, Mathf.Max(1, optionSlotsToShow));

        for (int i = 0; i < targetCount; i++)
        {
            Button button = optionButtons[i];
            TextMeshProUGUI titleLabel = i < optionTitleLabels.Count ? optionTitleLabels[i] : null;
            TextMeshProUGUI valueLabel = i < optionValueLabels.Count ? optionValueLabels[i] : null;
            TextMeshProUGUI buttonLabel = i < optionButtonLabels.Count ? optionButtonLabels[i] : null;

            if (button == null)
                continue;

            UpgradeOption option = pool.Count > 0
                ? TakeRandomOption(pool)
                : BuildFallbackOption();

            if (titleLabel != null)
            {
                titleLabel.text = option.Title;
            }

            if (valueLabel != null)
            {
                valueLabel.text = option.Description;
            }
            else if (titleLabel != null)
            {
                titleLabel.text = option.Title + "\n" + option.Description;
            }

            button.onClick.RemoveAllListeners();
            UpgradeOption selectedOption = option;
            button.onClick.AddListener(() => SelectUpgrade(selectedOption));
            button.interactable = true;

            if (buttonLabel != null)
            {
                buttonLabel.text = upgradeButtonText;
                buttonLabel.raycastTarget = false;
            }

            if (i < optionRoots.Count && optionRoots[i] != null)
            {
                optionRoots[i].SetActive(true);
            }
            else
            {
                button.gameObject.SetActive(true);
            }
        }

        for (int i = targetCount; i < optionButtons.Count; i++)
        {
            if (i < optionRoots.Count && optionRoots[i] != null)
            {
                optionRoots[i].SetActive(false);
            }
            else if (optionButtons[i] != null)
            {
                optionButtons[i].gameObject.SetActive(false);
            }
        }
    }

    private List<UpgradeOption> BuildUpgradePool()
    {
        List<UpgradeOption> pool = new List<UpgradeOption>(6);

        if (weaponShooter != null)
        {
            pool.Add(new UpgradeOption
            {
                Title = "Municion pesada",
                Description = "+12% dano",
                Apply = () => weaponShooter.ApplyDamageMultiplier(1.12f)
            });
            pool.Add(new UpgradeOption
            {
                Title = "Gatillo rapido",
                Description = "+10% cadencia",
                Apply = () => weaponShooter.ApplyFireRateMultiplier(0.9f)
            });
            pool.Add(new UpgradeOption
            {
                Title = "Enfoque",
                Description = "+8% autoapuntado y +4% dano",
                Apply = () =>
                {
                    weaponShooter.ApplyAutoAimRangeMultiplier(1.08f);
                    weaponShooter.ApplyDamageMultiplier(1.04f);
                }
            });
        }

        if (playerMovement != null)
        {
            pool.Add(new UpgradeOption
            {
                Title = "Patines ligeros",
                Description = "+8% velocidad",
                Apply = () => playerMovement.ApplyMoveSpeedMultiplier(1.08f)
            });
        }

        if (playerDash != null)
        {
            pool.Add(new UpgradeOption
            {
                Title = "Dash explosivo",
                Description = "+12% impulso, -10% recarga",
                Apply = () => playerDash.ApplyDashUpgrade(1.12f, 0.9f, 1.05f)
            });
        }

        if (playerHealth != null)
        {
            pool.Add(new UpgradeOption
            {
                Title = "Blindaje",
                Description = "+15 vida maxima y cura",
                Apply = () => playerHealth.ApplyMaxHealthBonus(15f, true)
            });
        }

        return pool;
    }

    private UpgradeOption TakeRandomOption(List<UpgradeOption> pool)
    {
        int index = UnityEngine.Random.Range(0, pool.Count);
        UpgradeOption option = pool[index];
        pool.RemoveAt(index);
        return option;
    }

    private UpgradeOption BuildFallbackOption()
    {
        return new UpgradeOption
        {
            Title = "Ajuste tactico",
            Description = "Los enemigos escalan suavemente",
            Apply = () => { }
        };
    }

    private void SelectUpgrade(UpgradeOption option)
    {
        if (selectionMade)
            return;

        option.Apply?.Invoke();
        ApplyEnemyScaling();
        selectionMade = true;
    }

    private void ApplyEnemyScaling()
    {
        if (enemyDifficultyScaler == null)
        {
            enemyDifficultyScaler = EnemyDifficultyScaler.Instance;
        }

        if (enemyDifficultyScaler == null)
        {
            enemyDifficultyScaler = gameObject.AddComponent<EnemyDifficultyScaler>();
        }

        enemyDifficultyScaler.ApplyUpgradeScaling();
    }

    private IEnumerator ShowUpgradeUi()
    {
        previousCursorVisible = Cursor.visible;
        previousCursorLockMode = Cursor.lockState;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (pauseGameplay)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        if (upgradesCameraObject != null)
        {
            previousCameraActive = upgradesCameraObject.activeSelf;
        }

        HideGameplayUiForUpgrades();
        SetUpgradeUiVisible(true);
        SetOptionButtonsInteractable(false);
        SetFadeOverlayVisible(false);
        SetUpgradeMenuAlpha(0f);
        yield return FadeUpgradeMenu(0f, 1f, Mathf.Max(cameraFadeInDuration, minimumUpgradeFadeInDuration));
        SetOptionButtonsInteractable(true);
    }

    private IEnumerator WaitBeforeUpgradeUi()
    {
        if (delayBeforeUpgradeUi <= 0f)
            yield break;

        float elapsed = 0f;

        while (elapsed < delayBeforeUpgradeUi)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private IEnumerator HideUpgradeUi()
    {
        SetOptionButtonsInteractable(false);
        yield return FadeUpgradeMenu(1f, 0f, cameraFadeOutDuration);
        SetUpgradeUiVisible(false);
        RestoreGameplayUiAfterUpgrades();
        SetFadeOverlayVisible(false);
        SetFadeOverlayAlpha(0f);
        SetUpgradeMenuAlpha(1f);

        if (pauseGameplay)
        {
            Time.timeScale = previousTimeScale;
        }

        Cursor.visible = previousCursorVisible;
        Cursor.lockState = previousCursorLockMode;
    }

    private void SetUpgradeUiVisible(bool visible)
    {
        if (upgradesCameraObject != null)
        {
            upgradesCameraObject.SetActive(visible ? true : previousCameraActive);
        }

        if (upgradesMenuRoot != null)
        {
            upgradesMenuRoot.SetActive(visible);
        }
    }

    private IEnumerator FadeUpgradeMenu(float fromAlpha, float toAlpha, float duration)
    {
        EnsureUpgradeMenuCanvasGroup();

        if (upgradesMenuCanvasGroup == null)
            yield break;

        SetUpgradeMenuAlpha(fromAlpha);

        if (duration <= 0f)
        {
            SetUpgradeMenuAlpha(toAlpha);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);
            SetUpgradeMenuAlpha(Mathf.Lerp(fromAlpha, toAlpha, t));
            yield return null;
        }

        SetUpgradeMenuAlpha(toAlpha);
    }

    private void EnsureUpgradeMenuCanvasGroup()
    {
        if (upgradesMenuRoot == null)
            return;

        if (upgradesMenuCanvasGroup != null && upgradesMenuCanvasGroup.gameObject == upgradesMenuRoot)
            return;

        upgradesMenuCanvasGroup = upgradesMenuRoot.GetComponent<CanvasGroup>();

        if (upgradesMenuCanvasGroup == null)
        {
            upgradesMenuCanvasGroup = upgradesMenuRoot.AddComponent<CanvasGroup>();
        }
    }

    private void SetUpgradeMenuAlpha(float alpha)
    {
        EnsureUpgradeMenuCanvasGroup();

        if (upgradesMenuCanvasGroup == null)
            return;

        upgradesMenuCanvasGroup.alpha = Mathf.Clamp01(alpha);
    }

    private IEnumerator FadeCameraOverlay(float fromAlpha, float toAlpha, float duration)
    {
        EnsureFadeOverlay();

        if (fadeOverlayCanvasGroup == null)
            yield break;

        SetFadeOverlayVisible(true);
        SetFadeOverlayAlpha(fromAlpha);

        if (duration <= 0f)
        {
            SetFadeOverlayAlpha(toAlpha);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);
            SetFadeOverlayAlpha(Mathf.Lerp(fromAlpha, toAlpha, t));
            yield return null;
        }

        SetFadeOverlayAlpha(toAlpha);
    }

    private void EnsureFadeOverlay()
    {
        if (upgradesMenuRoot == null)
            return;

        if (fadeOverlayObject != null)
        {
            UpdateFadeOverlayVisuals();
            return;
        }

        Canvas canvas = upgradesMenuRoot.GetComponentInParent<Canvas>(true);
        Transform overlayParent = canvas != null ? canvas.transform : upgradesMenuRoot.transform;

        fadeOverlayObject = new GameObject("UpgradeCameraFade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        fadeOverlayObject.transform.SetParent(overlayParent, false);

        RectTransform overlayRect = fadeOverlayObject.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        overlayRect.pivot = new Vector2(0.5f, 0.5f);

        fadeOverlayImage = fadeOverlayObject.GetComponent<Image>();
        fadeOverlayCanvasGroup = fadeOverlayObject.GetComponent<CanvasGroup>();
        fadeOverlayCanvasGroup.blocksRaycasts = false;
        fadeOverlayCanvasGroup.interactable = false;
        UpdateFadeOverlayVisuals();
        SetFadeOverlayAlpha(0f);
        SetFadeOverlayVisible(false);
    }

    private void UpdateFadeOverlayVisuals()
    {
        if (fadeOverlayImage != null)
        {
            fadeOverlayImage.color = cameraFadeColor;
            fadeOverlayImage.raycastTarget = false;
        }
    }

    private void SetFadeOverlayVisible(bool visible)
    {
        if (fadeOverlayObject == null)
            return;

        fadeOverlayObject.SetActive(visible);

        if (visible)
        {
            fadeOverlayObject.transform.SetAsLastSibling();
        }
    }

    private void SetFadeOverlayAlpha(float alpha)
    {
        if (fadeOverlayCanvasGroup != null)
        {
            fadeOverlayCanvasGroup.alpha = Mathf.Clamp01(alpha);
        }
    }

    private void SetOptionButtonsInteractable(bool interactable)
    {
        for (int i = 0; i < optionButtons.Count; i++)
        {
            if (optionButtons[i] != null)
            {
                optionButtons[i].interactable = interactable;
            }
        }
    }

    private void ResolveReferences()
    {
        if (playerMovement == null)
        {
            playerMovement = GameplayReferenceCache.FindFirst<PlayerMovement>();
        }

        if (playerDash == null)
        {
            playerDash = GameplayReferenceCache.FindFirst<PlayerDash>();
        }

        if (weaponShooter == null)
        {
            weaponShooter = GameplayReferenceCache.FindFirst<WeaponShooter>();
        }

        if (playerHealth == null)
        {
            playerHealth = GameplayReferenceCache.GetPlayerHealth();
        }

        if (enemyDifficultyScaler == null)
        {
            enemyDifficultyScaler = EnemyDifficultyScaler.Instance ?? GameplayReferenceCache.FindFirst<EnemyDifficultyScaler>();
        }

        if (enemyDifficultyScaler == null)
        {
            enemyDifficultyScaler = gameObject.AddComponent<EnemyDifficultyScaler>();
        }

        if (upgradesCameraObject == null)
        {
            upgradesCameraObject = GameplayReferenceCache.FindSceneObjectByName("UpgradesCam");
        }

        if (upgradesMenuRoot == null)
        {
            upgradesMenuRoot = GameplayReferenceCache.FindChildObjectByName(upgradesCameraObject, "UpgradesMenu") ??
                GameplayReferenceCache.FindChildObjectByName(upgradesCameraObject, "Upgrades") ??
                GameplayReferenceCache.FindSceneObjectByName("UpgradesMenu") ??
                GameplayReferenceCache.FindSceneObjectByName("Upgrades") ??
                GameplayReferenceCache.FindSceneObjectByName("UpgradesCanvas");
        }
    }

    private void HideGameplayUiForUpgrades()
    {
        List<GameObject> rootsToHide = CollectGameplayUiRootsToHide();

        hiddenGameplayUiRoots = rootsToHide.ToArray();
        hiddenGameplayUiPreviousActiveStates = new bool[hiddenGameplayUiRoots.Length];

        for (int i = 0; i < hiddenGameplayUiRoots.Length; i++)
        {
            GameObject rootToHide = hiddenGameplayUiRoots[i];

            if (rootToHide == null)
                continue;

            hiddenGameplayUiPreviousActiveStates[i] = rootToHide.activeSelf;
            rootToHide.SetActive(false);
        }
    }

    private void RestoreGameplayUiAfterUpgrades()
    {
        if (hiddenGameplayUiRoots == null || hiddenGameplayUiPreviousActiveStates == null)
            return;

        int count = Mathf.Min(hiddenGameplayUiRoots.Length, hiddenGameplayUiPreviousActiveStates.Length);

        for (int i = 0; i < count; i++)
        {
            GameObject rootToRestore = hiddenGameplayUiRoots[i];

            if (rootToRestore != null)
            {
                rootToRestore.SetActive(hiddenGameplayUiPreviousActiveStates[i]);
            }
        }

        hiddenGameplayUiRoots = null;
        hiddenGameplayUiPreviousActiveStates = null;
    }

    private List<GameObject> CollectGameplayUiRootsToHide()
    {
        List<GameObject> rootsToHide = new List<GameObject>();

        if (gameplayUiRootsToHideDuringUpgrades != null)
        {
            for (int i = 0; i < gameplayUiRootsToHideDuringUpgrades.Length; i++)
            {
                AddGameplayUiRootToHide(rootsToHide, gameplayUiRootsToHideDuringUpgrades[i]);
            }
        }

        UIBuildingObjective buildingObjective = GameplayReferenceCache.FindFirst<UIBuildingObjective>();

        if (buildingObjective != null)
        {
            AddGameplayUiRootToHide(rootsToHide, buildingObjective.RootObject);
        }

        return rootsToHide;
    }

    private void AddGameplayUiRootToHide(List<GameObject> rootsToHide, GameObject candidate)
    {
        if (rootsToHide == null || candidate == null || rootsToHide.Contains(candidate))
            return;

        if (candidate == upgradesCameraObject || candidate == upgradesMenuRoot)
            return;

        Transform candidateTransform = candidate.transform;

        if (transform.IsChildOf(candidateTransform))
            return;

        if (upgradesCameraObject != null && candidateTransform.IsChildOf(upgradesCameraObject.transform))
            return;

        if (upgradesMenuRoot != null && candidateTransform.IsChildOf(upgradesMenuRoot.transform))
            return;

        if (upgradesCameraObject != null && upgradesCameraObject.transform.IsChildOf(candidateTransform))
            return;

        if (upgradesMenuRoot != null && upgradesMenuRoot.transform.IsChildOf(candidateTransform))
            return;

        rootsToHide.Add(candidate);
    }

    private void EnsureMenu()
    {
        EnsureEventSystem();

        if (upgradesMenuRoot == null)
        {
            upgradesMenuRoot = CreateFallbackMenu();
        }

        optionButtons.Clear();
        optionTitleLabels.Clear();
        optionValueLabels.Clear();
        optionButtonLabels.Clear();
        optionRoots.Clear();

        CollectExistingUpgradePanels();

        while (optionButtons.Count < Mathf.Max(1, optionSlotsToShow))
        {
            CreateOptionPanel(upgradesMenuRoot.transform, optionButtons.Count);
        }

        ConfigureButtonNavigation();
        EnsureCanvasCanReceiveInput();
    }

    private void CollectExistingUpgradePanels()
    {
        if (upgradesMenuRoot == null)
            return;

        List<Transform> panelCandidates = new List<Transform>(Mathf.Max(1, optionSlotsToShow));
        CollectDirectUpgradePanelCandidates(upgradesMenuRoot.transform, panelCandidates);

        if (panelCandidates.Count == 0)
        {
            Transform nestedOptionsRoot = FindChildByName(upgradesMenuRoot.transform, "Upgrades");

            if (nestedOptionsRoot != null && nestedOptionsRoot != upgradesMenuRoot.transform)
            {
                CollectDirectUpgradePanelCandidates(nestedOptionsRoot, panelCandidates);
            }
        }

        panelCandidates.Sort(CompareUpgradePanels);

        int targetCount = Mathf.Max(1, optionSlotsToShow);

        for (int i = 0; i < panelCandidates.Count && optionButtons.Count < targetCount; i++)
        {
            RegisterOptionPanel(panelCandidates[i], optionButtons.Count);
        }

        if (optionButtons.Count >= targetCount)
            return;

        Button[] buttons = upgradesMenuRoot.GetComponentsInChildren<Button>(true);

        for (int i = 0; i < buttons.Length && optionButtons.Count < targetCount; i++)
        {
            Button button = buttons[i];

            if (button == null || optionButtons.Contains(button) || IsUtilityButton(button))
                continue;

            RegisterExistingOptionButton(button);
        }
    }

    private void CollectDirectUpgradePanelCandidates(Transform root, List<Transform> panelCandidates)
    {
        if (root == null || panelCandidates == null)
            return;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);

            if (IsUpgradePanelCandidate(child))
            {
                panelCandidates.Add(child);
            }
        }
    }

    private bool IsUpgradePanelCandidate(Transform candidate)
    {
        if (candidate == null)
            return false;

        string normalizedName = candidate.name.Trim().ToLowerInvariant();

        if (normalizedName.StartsWith("upgrades") ||
            normalizedName.Contains("background") ||
            normalizedName.Contains("fade") ||
            normalizedName.Contains("text"))
            return false;

        return normalizedName.StartsWith("upgrade") ||
            normalizedName.Contains("upgradeoption");
    }

    private int CompareUpgradePanels(Transform left, Transform right)
    {
        int leftIndex = ExtractFirstNumber(left != null ? left.name : string.Empty);
        int rightIndex = ExtractFirstNumber(right != null ? right.name : string.Empty);

        if (leftIndex != rightIndex)
        {
            if (leftIndex < 0)
                return 1;

            if (rightIndex < 0)
                return -1;

            return leftIndex.CompareTo(rightIndex);
        }

        RectTransform leftRect = left as RectTransform;
        RectTransform rightRect = right as RectTransform;

        if (leftRect != null && rightRect != null)
        {
            return leftRect.anchoredPosition.x.CompareTo(rightRect.anchoredPosition.x);
        }

        return string.Compare(left != null ? left.name : string.Empty, right != null ? right.name : string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    private int ExtractFirstNumber(string value)
    {
        if (string.IsNullOrEmpty(value))
            return -1;

        int result = -1;

        for (int i = 0; i < value.Length; i++)
        {
            if (!char.IsDigit(value[i]))
                continue;

            result = 0;

            while (i < value.Length && char.IsDigit(value[i]))
            {
                result = result * 10 + (value[i] - '0');
                i++;
            }

            return result;
        }

        return result;
    }

    private Transform FindChildByName(Transform root, string childName)
    {
        if (root == null || string.IsNullOrWhiteSpace(childName))
            return null;

        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name.Equals(childName, StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }
        }

        return null;
    }

    private void RegisterOptionPanel(Transform panel, int index)
    {
        if (panel == null)
            return;

        Button button = FindUpgradeButton(panel);

        if (button == null)
        {
            button = CreateUpgradeButton(panel, index);
        }

        Image panelImage = panel.GetComponent<Image>();

        if (panelImage != null && button.transform != panel)
        {
            panelImage.raycastTarget = false;
        }

        ResolvePanelLabels(panel, button, out TextMeshProUGUI titleLabel, out TextMeshProUGUI valueLabel, out TextMeshProUGUI buttonLabel);

        if (titleLabel == null)
        {
            titleLabel = CreateText("UpgradeName", panel, string.Empty, 30f, TextAlignmentOptions.Center);
            ConfigureTextRect(titleLabel, new Vector2(0f, 130f), new Vector2(320f, 110f));
        }

        if (valueLabel == null)
        {
            valueLabel = CreateText("UpgradeValue", panel, string.Empty, 28f, TextAlignmentOptions.Center);
            ConfigureTextRect(valueLabel, new Vector2(0f, 30f), new Vector2(320f, 120f));
        }

        if (buttonLabel == null)
        {
            buttonLabel = CreateText("UpgradeButtonText", button.transform, upgradeButtonText, 24f, TextAlignmentOptions.Center);
            ConfigureStretch(buttonLabel.rectTransform, new Vector2(12f, 6f), new Vector2(-12f, -6f));
        }

        ConfigureUpgradeButton(button, buttonLabel);
        titleLabel.raycastTarget = false;
        valueLabel.raycastTarget = false;
        buttonLabel.raycastTarget = false;

        optionButtons.Add(button);
        optionTitleLabels.Add(titleLabel);
        optionValueLabels.Add(valueLabel);
        optionButtonLabels.Add(buttonLabel);
        optionRoots.Add(panel.gameObject);
    }

    private Button FindUpgradeButton(Transform panel)
    {
        Button[] buttons = panel.GetComponentsInChildren<Button>(true);

        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] != null && !IsUtilityButton(buttons[i]))
            {
                return buttons[i];
            }
        }

        return null;
    }

    private bool IsUtilityButton(Button button)
    {
        if (button == null)
            return true;

        string normalizedName = button.name.Trim().ToLowerInvariant();
        return normalizedName.Contains("exit") ||
            normalizedName.Contains("salir") ||
            normalizedName.Contains("back") ||
            normalizedName.Contains("menu") ||
            normalizedName.Contains("cancel");
    }

    private void RegisterExistingOptionButton(Button button)
    {
        Transform root = button.transform.parent != null ? button.transform.parent : button.transform;
        ResolvePanelLabels(root, button, out TextMeshProUGUI titleLabel, out TextMeshProUGUI valueLabel, out TextMeshProUGUI buttonLabel);

        if (titleLabel == null)
        {
            titleLabel = button.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (buttonLabel == null && titleLabel != null && titleLabel.transform.IsChildOf(button.transform))
        {
            buttonLabel = titleLabel;
            titleLabel = null;
        }

        if (titleLabel == null)
        {
            titleLabel = CreateText("UpgradeName", root, string.Empty, 30f, TextAlignmentOptions.Center);
            ConfigureTextRect(titleLabel, new Vector2(0f, 80f), new Vector2(320f, 90f));
        }

        if (valueLabel == null)
        {
            valueLabel = CreateText("UpgradeValue", root, string.Empty, 26f, TextAlignmentOptions.Center);
            ConfigureTextRect(valueLabel, new Vector2(0f, 0f), new Vector2(320f, 100f));
        }

        if (buttonLabel == null)
        {
            buttonLabel = CreateText("UpgradeButtonText", button.transform, upgradeButtonText, 24f, TextAlignmentOptions.Center);
            ConfigureStretch(buttonLabel.rectTransform, new Vector2(12f, 6f), new Vector2(-12f, -6f));
        }

        ConfigureUpgradeButton(button, buttonLabel);
        titleLabel.raycastTarget = false;
        valueLabel.raycastTarget = false;
        buttonLabel.raycastTarget = false;

        optionButtons.Add(button);
        optionTitleLabels.Add(titleLabel);
        optionValueLabels.Add(valueLabel);
        optionButtonLabels.Add(buttonLabel);
        optionRoots.Add(root.gameObject);
    }

    private void ResolvePanelLabels(
        Transform root,
        Button button,
        out TextMeshProUGUI titleLabel,
        out TextMeshProUGUI valueLabel,
        out TextMeshProUGUI buttonLabel)
    {
        titleLabel = null;
        valueLabel = null;
        buttonLabel = null;

        if (root == null)
            return;

        TextMeshProUGUI[] labels = root.GetComponentsInChildren<TextMeshProUGUI>(true);

        for (int i = 0; i < labels.Length; i++)
        {
            TextMeshProUGUI label = labels[i];

            if (label == null)
                continue;

            bool isInsideButton = button != null && label.transform.IsChildOf(button.transform);
            string normalizedName = label.name.Trim().ToLowerInvariant();
            string normalizedText = label.text != null ? label.text.Trim().ToLowerInvariant() : string.Empty;

            if (isInsideButton)
            {
                if (buttonLabel == null)
                {
                    buttonLabel = label;
                }

                label.raycastTarget = false;
                continue;
            }

            if (titleLabel == null && ContainsAny(normalizedName, "name", "nombre", "title", "titulo", "upgrade_name"))
            {
                titleLabel = label;
            }
            else if (valueLabel == null && (ContainsAny(normalizedName, "percent", "porcent", "value", "valor", "amount") || normalizedText.Contains("%")))
            {
                valueLabel = label;
            }

            label.raycastTarget = false;
        }

        for (int i = 0; i < labels.Length; i++)
        {
            TextMeshProUGUI label = labels[i];

            if (label == null || label == buttonLabel || (button != null && label.transform.IsChildOf(button.transform)))
                continue;

            if (titleLabel == null)
            {
                titleLabel = label;
                continue;
            }

            if (valueLabel == null && label != titleLabel)
            {
                valueLabel = label;
                return;
            }
        }
    }

    private bool ContainsAny(string value, params string[] tokens)
    {
        if (string.IsNullOrEmpty(value) || tokens == null)
            return false;

        for (int i = 0; i < tokens.Length; i++)
        {
            if (!string.IsNullOrEmpty(tokens[i]) && value.Contains(tokens[i]))
            {
                return true;
            }
        }

        return false;
    }

    private void ConfigureButtonNavigation()
    {
        int count = optionButtons.Count;

        if (count == 0)
            return;

        for (int i = 0; i < count; i++)
        {
            Button button = optionButtons[i];

            if (button == null)
                continue;

            Navigation navigation = button.navigation;
            navigation.mode = count > 1 ? Navigation.Mode.Explicit : Navigation.Mode.None;

            if (count > 1)
            {
                navigation.selectOnLeft = optionButtons[(i + count - 1) % count];
                navigation.selectOnRight = optionButtons[(i + 1) % count];
                navigation.selectOnUp = optionButtons[(i + count - 1) % count];
                navigation.selectOnDown = optionButtons[(i + 1) % count];
            }

            button.navigation = navigation;
        }
    }

    private void EnsureCanvasCanReceiveInput()
    {
        if (upgradesMenuRoot == null)
            return;

        Canvas canvas = upgradesMenuRoot.GetComponentInParent<Canvas>(true);

        if (canvas == null)
            return;

        if (canvas.transform.localScale.sqrMagnitude < 0.001f)
        {
            canvas.transform.localScale = Vector3.one;
        }

        if (canvas.renderMode != RenderMode.ScreenSpaceOverlay && canvas.worldCamera == null && upgradesCameraObject != null)
        {
            canvas.worldCamera = upgradesCameraObject.GetComponent<Camera>();
        }

        if (canvas.GetComponent<GraphicRaycaster>() == null)
        {
            canvas.gameObject.AddComponent<GraphicRaycaster>();
        }
    }

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) != null)
            return;

        GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(eventSystemObject);
    }

    private GameObject CreateFallbackMenu()
    {
        GameObject canvasObject = new GameObject("UpgradesCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject("UpgradesMenu", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        panel.transform.SetParent(canvasObject.transform, false);

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(760f, 460f);

        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0.04f, 0.04f, 0.05f, 0.92f);

        VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(36, 36, 36, 36);
        layout.spacing = 18f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        TextMeshProUGUI title = CreateText("Title", panel.transform, "MEJORA", 42f, TextAlignmentOptions.Center);
        LayoutElement titleLayout = title.gameObject.AddComponent<LayoutElement>();
        titleLayout.preferredHeight = 70f;

        return panel;
    }

    private void CreateOptionPanel(Transform parent, int index)
    {
        GameObject panelObject = new GameObject("Upgrade" + (index + 1) + "_Runtime", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        panelObject.transform.SetParent(parent, false);

        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(390f, 580f);
        panelRect.anchoredPosition = new Vector2((index - 1) * 395f, 0f);

        Image image = panelObject.GetComponent<Image>();
        image.color = new Color(0.13f, 0.14f, 0.16f, 0.9f);

        LayoutElement layout = panelObject.GetComponent<LayoutElement>();
        layout.preferredWidth = 390f;
        layout.preferredHeight = 580f;

        RegisterOptionPanel(panelObject.transform, index);
    }

    private Button CreateUpgradeButton(Transform parent, int index)
    {
        GameObject buttonObject = new GameObject("UpgradeButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(240f, 64f);
        buttonRect.anchoredPosition = new Vector2(0f, -205f);

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.9f, 0.12f, 0.18f, 1f);

        Button button = buttonObject.GetComponent<Button>();
        ConfigureUpgradeButton(button, null);
        return button;
    }

    private void ConfigureUpgradeButton(Button button, TextMeshProUGUI buttonLabel)
    {
        if (button == null)
            return;

        Image image = button.targetGraphic as Image;

        if (image == null)
        {
            image = button.GetComponent<Image>();
        }

        if (image == null)
        {
            image = button.gameObject.AddComponent<Image>();
            image.color = new Color(0.9f, 0.12f, 0.18f, 1f);
        }

        if (image.color.a <= 0.01f)
        {
            image.color = new Color(0.9f, 0.12f, 0.18f, 1f);
        }

        image.raycastTarget = true;
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.interactable = true;

        Color normalColor = image.color;
        ColorBlock colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = Color.Lerp(normalColor, Color.white, 0.18f);
        colors.pressedColor = Color.Lerp(normalColor, Color.black, 0.2f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(normalColor.r, normalColor.g, normalColor.b, 0.45f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        if (buttonLabel != null)
        {
            buttonLabel.text = upgradeButtonText;
            buttonLabel.raycastTarget = false;
        }
    }

    private void ConfigureTextRect(TextMeshProUGUI text, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        if (text == null)
            return;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
    }

    private void ConfigureStretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        if (rect == null)
            return;

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    private TextMeshProUGUI CreateText(string objectName, Transform parent, string value, float fontSize, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;

        return text;
    }
}
