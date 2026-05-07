using UnityEngine;

public class EnemyHealthBarUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private Transform barRoot;
    [SerializeField] private Transform fillTransform;
    [SerializeField] private Renderer fillRenderer;

    [Header("Behavior")]
    [SerializeField] private float hideDelay = 1.4f;

    [Header("Colors")]
    [SerializeField] private Color highHealthColor = Color.green;
    [SerializeField] private Color mediumHealthColor = Color.yellow;
    [SerializeField] private Color lowHealthColor = Color.red;

    private Vector3 initialFillScale;
    private Vector3 initialFillLocalPosition;
    private float visibleUntilTime;
    private Camera targetCamera;
    private bool hasTakenDamage;

    private void Awake()
    {
        if (enemyHealth == null)
        {
            enemyHealth = GetComponent<EnemyHealth>();
        }

        if (fillTransform != null)
        {
            initialFillScale = fillTransform.localScale;
            initialFillLocalPosition = fillTransform.localPosition;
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

        barRoot.gameObject.SetActive(isVisible);
    }

    private void ApplyColors()
    {
        if (fillRenderer != null)
        {
            fillRenderer.material.color = highHealthColor;
        }
    }

    private void ApplyFillColor(float healthPercent)
    {
        if (fillRenderer == null)
            return;

        if (healthPercent > 0.5f)
        {
            fillRenderer.material.color = highHealthColor;
        }
        else if (healthPercent > 0.2f)
        {
            fillRenderer.material.color = mediumHealthColor;
        }
        else
        {
            fillRenderer.material.color = lowHealthColor;
        }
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
