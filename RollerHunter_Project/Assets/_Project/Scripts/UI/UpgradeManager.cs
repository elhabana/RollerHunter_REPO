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

    private readonly List<Button> optionButtons = new List<Button>(3);
    private readonly List<TextMeshProUGUI> optionTitleLabels = new List<TextMeshProUGUI>(3);
    private readonly List<TextMeshProUGUI> optionValueLabels = new List<TextMeshProUGUI>(3);
    private readonly List<GameObject> optionRoots = new List<GameObject>(3);
    private bool selectionMade;
    private bool previousCameraActive;
    private float previousTimeScale = 1f;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLockMode;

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
        ShowUpgradeUi();

        while (!selectionMade)
        {
            yield return null;
        }

        HideUpgradeUi();
    }

    private void ConfigureOptions()
    {
        List<UpgradeOption> pool = BuildUpgradePool();

        for (int i = 0; i < optionButtons.Count; i++)
        {
            Button button = optionButtons[i];
            TextMeshProUGUI titleLabel = i < optionTitleLabels.Count ? optionTitleLabels[i] : null;
            TextMeshProUGUI valueLabel = i < optionValueLabels.Count ? optionValueLabels[i] : null;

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
            button.onClick.AddListener(() => SelectUpgrade(option));

            if (i < optionRoots.Count && optionRoots[i] != null)
            {
                optionRoots[i].SetActive(true);
            }
            else
            {
                button.gameObject.SetActive(true);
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

    private void ShowUpgradeUi()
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

        SetUpgradeUiVisible(true);
    }

    private void HideUpgradeUi()
    {
        SetUpgradeUiVisible(false);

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

    private void ResolveReferences()
    {
        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);
        }

        if (playerDash == null)
        {
            playerDash = FindFirstObjectByType<PlayerDash>(FindObjectsInactive.Include);
        }

        if (weaponShooter == null)
        {
            weaponShooter = FindFirstObjectByType<WeaponShooter>(FindObjectsInactive.Include);
        }

        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>(FindObjectsInactive.Include);
        }

        if (enemyDifficultyScaler == null)
        {
            enemyDifficultyScaler = EnemyDifficultyScaler.Instance ?? FindFirstObjectByType<EnemyDifficultyScaler>(FindObjectsInactive.Include);
        }

        if (enemyDifficultyScaler == null)
        {
            enemyDifficultyScaler = gameObject.AddComponent<EnemyDifficultyScaler>();
        }

        if (upgradesCameraObject == null)
        {
            upgradesCameraObject = FindSceneObjectByName("UpgradesCam");
        }

        if (upgradesMenuRoot == null)
        {
            upgradesMenuRoot = FindChildObjectByName(upgradesCameraObject, "Upgrades") ??
                FindSceneObjectByName("Upgrades") ??
                FindSceneObjectByName("UpgradesMenu");
        }
    }

    private GameObject FindSceneObjectByName(string objectName)
    {
        Transform[] transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int i = 0; i < transforms.Length; i++)
        {
            Transform candidate = transforms[i];

            if (candidate != null && candidate.name == objectName)
            {
                return candidate.gameObject;
            }
        }

        return null;
    }

    private GameObject FindChildObjectByName(GameObject root, string objectName)
    {
        if (root == null)
            return null;

        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < transforms.Length; i++)
        {
            Transform candidate = transforms[i];

            if (candidate != null && candidate.name == objectName)
            {
                return candidate.gameObject;
            }
        }

        return null;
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
        optionRoots.Clear();

        CollectExistingUpgradePanels();

        while (optionButtons.Count < 3)
        {
            CreateOptionButton(upgradesMenuRoot.transform, optionButtons.Count);
        }
    }

    private void CollectExistingUpgradePanels()
    {
        if (upgradesMenuRoot == null)
            return;

        for (int i = 0; i < upgradesMenuRoot.transform.childCount && optionButtons.Count < 3; i++)
        {
            Transform panel = upgradesMenuRoot.transform.GetChild(i);
            Button button = panel.GetComponentInChildren<Button>(true);

            if (button == null)
                continue;

            optionButtons.Add(button);
            AddPanelLabels(panel, button);
            optionRoots.Add(panel.gameObject);
        }

        if (optionButtons.Count > 0)
            return;

        Button[] buttons = upgradesMenuRoot.GetComponentsInChildren<Button>(true);

        for (int i = 0; i < buttons.Length && optionButtons.Count < 3; i++)
        {
            optionButtons.Add(buttons[i]);
            AddPanelLabels(buttons[i].transform, buttons[i]);
            optionRoots.Add(buttons[i].transform.parent != null ? buttons[i].transform.parent.gameObject : buttons[i].gameObject);
        }
    }

    private void AddPanelLabels(Transform root, Button button)
    {
        TextMeshProUGUI titleLabel = null;
        TextMeshProUGUI valueLabel = null;

        if (root != null)
        {
            TextMeshProUGUI[] labels = root.GetComponentsInChildren<TextMeshProUGUI>(true);

            for (int i = 0; i < labels.Length; i++)
            {
                TextMeshProUGUI label = labels[i];

                if (label == null || (button != null && label.transform.IsChildOf(button.transform)))
                    continue;

                if (titleLabel == null)
                {
                    titleLabel = label;
                    continue;
                }

                valueLabel = label;
                break;
            }
        }

        if (titleLabel == null && button != null)
        {
            titleLabel = button.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        optionTitleLabels.Add(titleLabel);
        optionValueLabels.Add(valueLabel);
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

    private void CreateOptionButton(Transform parent, int index)
    {
        GameObject buttonObject = new GameObject("UpgradeOption" + (index + 1), typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        buttonObject.transform.SetParent(parent, false);

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.13f, 0.14f, 0.16f, 0.95f);

        Button button = buttonObject.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = image.color;
        colors.highlightedColor = new Color(0.22f, 0.24f, 0.27f, 1f);
        colors.pressedColor = new Color(0.32f, 0.34f, 0.38f, 1f);
        button.colors = colors;

        LayoutElement layout = buttonObject.GetComponent<LayoutElement>();
        layout.preferredHeight = 105f;

        TextMeshProUGUI label = CreateText("Label", buttonObject.transform, string.Empty, 26f, TextAlignmentOptions.Center);
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(18f, 12f);
        labelRect.offsetMax = new Vector2(-18f, -12f);

        optionButtons.Add(button);
        optionTitleLabels.Add(label);
        optionValueLabels.Add(null);
        optionRoots.Add(buttonObject);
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
