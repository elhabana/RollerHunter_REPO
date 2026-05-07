using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthBarUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyHealth enemyHealth;

    [Header("Layout")]
    [SerializeField] private Vector3 worldOffset = new Vector3(0f, 2f, 0f);
    [SerializeField] private Vector2 barSize = new Vector2(1.4f, 0.18f);
    [SerializeField] private float hideDelay = 1.4f;

    [Header("Colors")]
    [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.75f);
    [SerializeField] private Color highHealthColor = Color.green;
    [SerializeField] private Color mediumHealthColor = Color.yellow;
    [SerializeField] private Color lowHealthColor = Color.red;

    private Transform barRoot;
    private Image fillImage;
    private RectTransform fillRect;
    private float visibleUntilTime;
    private Camera targetCamera;

    private void Awake()
    {
        if (enemyHealth == null)
        {
            enemyHealth = GetComponent<EnemyHealth>();
        }

        BuildRuntimeBar();
        SetBarVisible(false);
    }

    private void OnEnable()
    {
        if (enemyHealth == null)
            return;

        enemyHealth.OnHealthChanged += UpdateHealthBar;
        enemyHealth.OnDamaged += ShowBar;
    }

    private void Start()
    {
        if (enemyHealth != null)
        {
            UpdateHealthBar(enemyHealth.CurrentHealth, enemyHealth.MaxHealth);
        }
    }

    private void LateUpdate()
    {
        if (barRoot == null)
            return;

        barRoot.position = transform.position + worldOffset;

        RefreshTargetCamera();

        if (targetCamera != null)
        {
            barRoot.rotation = Quaternion.LookRotation(barRoot.position - targetCamera.transform.position);
        }

        if (barRoot.gameObject.activeSelf &&
            Time.time >= visibleUntilTime &&
            enemyHealth != null &&
            !enemyHealth.IsDead)
        {
            SetBarVisible(false);
        }
    }

    private void OnDisable()
    {
        if (enemyHealth == null)
            return;

        enemyHealth.OnHealthChanged -= UpdateHealthBar;
        enemyHealth.OnDamaged -= ShowBar;
    }

    private void BuildRuntimeBar()
    {
        GameObject rootObject = new GameObject("RuntimeEnemyHealthBar");
        rootObject.layer = gameObject.layer;
        rootObject.transform.SetParent(transform, false);
        rootObject.transform.localPosition = worldOffset;
        barRoot = rootObject.transform;

        Canvas canvas = rootObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = rootObject.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;

        rootObject.AddComponent<GraphicRaycaster>();

        RectTransform rootRect = rootObject.GetComponent<RectTransform>();
        rootRect.sizeDelta = barSize;

        GameObject backgroundObject = new GameObject("Background");
        backgroundObject.transform.SetParent(rootObject.transform, false);
        Image backgroundImage = backgroundObject.AddComponent<Image>();
        backgroundImage.color = backgroundColor;

        RectTransform backgroundRect = backgroundObject.GetComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        GameObject fillObject = new GameObject("Fill");
        fillObject.transform.SetParent(backgroundObject.transform, false);
        fillImage = fillObject.AddComponent<Image>();
        fillImage.color = highHealthColor;
        fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(1f, 1f);
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.offsetMin = new Vector2(0.03f, 0.03f);
        fillRect.offsetMax = new Vector2(-0.03f, -0.03f);
    }

    private void UpdateHealthBar(float currentHealth, float maxHealth)
    {
        if (fillImage == null || fillRect == null || maxHealth <= 0f)
            return;

        float healthPercent = Mathf.Clamp01(currentHealth / maxHealth);
        fillRect.anchorMax = new Vector2(healthPercent, 1f);

        if (healthPercent > 0.5f)
        {
            fillImage.color = highHealthColor;
        }
        else if (healthPercent > 0.2f)
        {
            fillImage.color = mediumHealthColor;
        }
        else
        {
            fillImage.color = lowHealthColor;
        }
    }

    private void ShowBar()
    {
        if (enemyHealth == null || enemyHealth.IsDead)
            return;

        visibleUntilTime = Time.time + hideDelay;
        SetBarVisible(true);
    }

    private void SetBarVisible(bool isVisible)
    {
        if (barRoot == null)
            return;

        barRoot.gameObject.SetActive(isVisible);
    }

    private void RefreshTargetCamera()
    {
        if (targetCamera != null && targetCamera.isActiveAndEnabled)
            return;

        CameraController playerCameraController = FindFirstObjectByType<CameraController>();

        if (playerCameraController != null)
        {
            Camera playerCamera = playerCameraController.GetComponentInChildren<Camera>(true);

            if (playerCamera != null && playerCamera.isActiveAndEnabled)
            {
                targetCamera = playerCamera;
                return;
            }
        }

        targetCamera = Camera.main;

        if (targetCamera != null)
            return;

        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null && cameras[i].isActiveAndEnabled)
            {
                targetCamera = cameras[i];
                return;
            }
        }
    }
}
