using UnityEngine;

public class EnemyHealthBarUI : MonoBehaviour, IPooledObjectLifecycle
{
    private static readonly int BaseColorShaderProperty = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorShaderProperty = Shader.PropertyToID("_Color");

    [Header("References")]
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private Transform barRoot;
    [SerializeField] private Transform fillTransform;
    [SerializeField] private Renderer fillRenderer;
    [SerializeField] private CameraController targetCameraController;
    [SerializeField] private Camera targetCamera;

    [Header("Behavior")]
    [SerializeField] private float hideDelay = 1.4f;

    [Header("Colors")]
    [SerializeField] private Color highHealthColor = Color.green;
    [SerializeField] private Color mediumHealthColor = Color.yellow;
    [SerializeField] private Color lowHealthColor = Color.red;

    private Vector3 initialFillScale;
    private Vector3 initialFillLocalPosition;
    private float visibleUntilTime;
    private bool hasTakenDamage;
    private bool isBarVisible;
    private MaterialPropertyBlock fillPropertyBlock;
    private float nextCameraRefreshTime;

    private void Awake()
    {
        if (enemyHealth == null)
        {
            enemyHealth = GetComponent<EnemyHealth>() ??
                GetComponentInParent<EnemyHealth>() ??
                GetComponentInChildren<EnemyHealth>(true);
        }

        if (fillTransform != null)
        {
            initialFillScale = fillTransform.localScale;
            initialFillLocalPosition = fillTransform.localPosition;
        }

        if (fillRenderer != null)
        {
            fillPropertyBlock = new MaterialPropertyBlock();
        }

        ApplyColors();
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

        SetBarVisible(false);
    }

    private void LateUpdate()
    {
        if (barRoot == null)
            return;

        if (!isBarVisible)
            return;

        RefreshTargetCamera();

        if (targetCamera != null)
        {
            barRoot.forward = targetCamera.transform.forward;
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

    public void OnSpawnedFromPool()
    {
        visibleUntilTime = 0f;
        hasTakenDamage = false;
        nextCameraRefreshTime = 0f;

        if (enemyHealth != null)
        {
            UpdateHealthBar(enemyHealth.CurrentHealth, enemyHealth.MaxHealth);
        }

        SetBarVisible(false);
    }

    public void OnReleasedToPool()
    {
        visibleUntilTime = 0f;
        hasTakenDamage = false;
        SetBarVisible(false);
    }

    private void UpdateHealthBar(float currentHealth, float maxHealth)
    {
        if (fillTransform == null || maxHealth <= 0f)
            return;

        hasTakenDamage = currentHealth < maxHealth;

        float healthPercent = Mathf.Clamp01(currentHealth / maxHealth);
        float fillWidth = Mathf.Max(initialFillScale.x * healthPercent, 0.001f);
        float leftEdgeX = initialFillLocalPosition.x - (initialFillScale.x * 0.5f);

        Vector3 newScale = initialFillScale;
        newScale.x = fillWidth;
        fillTransform.localScale = newScale;

        Vector3 newLocalPosition = initialFillLocalPosition;
        newLocalPosition.x = leftEdgeX + (fillWidth * 0.5f);
        fillTransform.localPosition = newLocalPosition;

        ApplyFillColor(healthPercent);

        if (!hasTakenDamage)
        {
            SetBarVisible(false);
        }
    }

    private void ShowBar()
    {
        if (enemyHealth == null || enemyHealth.IsDead || !hasTakenDamage)
            return;

        visibleUntilTime = Time.time + hideDelay;
        SetBarVisible(true);
    }

    private void SetBarVisible(bool isVisible)
    {
        if (barRoot == null)
            return;

        isBarVisible = isVisible;
        barRoot.gameObject.SetActive(isVisible);
    }

    private void ApplyColors()
    {
        ApplyColor(highHealthColor);
    }

    private void ApplyFillColor(float healthPercent)
    {
        if (healthPercent > 0.5f)
        {
            ApplyColor(highHealthColor);
        }
        else if (healthPercent > 0.2f)
        {
            ApplyColor(mediumHealthColor);
        }
        else
        {
            ApplyColor(lowHealthColor);
        }
    }

    private void RefreshTargetCamera()
    {
        if (targetCamera != null && targetCamera.isActiveAndEnabled)
            return;

        if (Time.unscaledTime < nextCameraRefreshTime)
            return;

        nextCameraRefreshTime = Time.unscaledTime + 0.5f;

        if (targetCameraController == null)
        {
            targetCameraController = GetComponent<CameraController>() ??
                GetComponentInParent<CameraController>() ??
                GameplayReferenceCache.GetCameraController();
        }

        if (targetCameraController != null)
        {
            Camera playerCamera = targetCameraController.GetComponentInChildren<Camera>(true);

            if (playerCamera != null && playerCamera.isActiveAndEnabled)
            {
                targetCamera = playerCamera;
                return;
            }
        }

        Camera cachedCamera = GameplayReferenceCache.GetActiveCamera();
        if (cachedCamera != null && cachedCamera.isActiveAndEnabled)
        {
            targetCamera = cachedCamera;
        }
    }

    private void ApplyColor(Color color)
    {
        if (fillRenderer == null)
            return;

        if (fillPropertyBlock == null)
        {
            fillPropertyBlock = new MaterialPropertyBlock();
        }

        fillRenderer.GetPropertyBlock(fillPropertyBlock);
        fillPropertyBlock.SetColor(BaseColorShaderProperty, color);
        fillPropertyBlock.SetColor(ColorShaderProperty, color);
        fillRenderer.SetPropertyBlock(fillPropertyBlock);
    }
}
