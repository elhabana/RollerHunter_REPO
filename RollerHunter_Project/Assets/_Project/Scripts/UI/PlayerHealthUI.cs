using UnityEngine;
using UnityEngine.UI;

public class PlayerHealthUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private GameObject fillObject;
    [SerializeField] private Image damageFeedbackImage;
    [SerializeField] private GameObject healthVisibilityRoot;
    [SerializeField] private bool hideWhileLoading = true;

    [Header("Colors")]
    [SerializeField] private Color highHealthColor = Color.green;
    [SerializeField] private Color mediumHealthColor = Color.yellow;
    [SerializeField] private Color lowHealthColor = Color.red;

    [Header("Damage Feedback")]
    [SerializeField] [Range(0f, 1f)] private float minDamageAlpha = 0.18f;
    [SerializeField] [Range(0f, 1f)] private float maxDamageAlpha = 0.7f;
    [SerializeField] private float damageFadeOutSpeed = 2.5f;

    private Image fillImage;
    private CanvasGroup healthCanvasGroup;
    private GameObject healthCanvasGroupTarget;
    private UILoading currentLoadingPanel;
    private float currentDamageAlpha;
    private float targetDamageAlpha;
    private bool? lastLoadingVisibilityState;

    private void Awake()
    {
        if (playerHealth == null)
        {
            playerHealth = GetComponentInParent<PlayerHealth>() ??
                GetComponentInChildren<PlayerHealth>(true);
        }

        if (healthSlider == null)
        {
            healthSlider = GetComponentInChildren<Slider>(true);
        }

        if (fillObject == null && healthSlider != null && healthSlider.fillRect != null)
        {
            fillObject = healthSlider.fillRect.gameObject;
        }

        if (fillObject != null)
        {
            fillImage = fillObject.GetComponent<Image>();
        }

        EnsureHealthCanvasGroup();

        if (damageFeedbackImage == null)
        {
            damageFeedbackImage = FindDamageFeedbackImage(transform.root);
        }

        SetDamageFeedbackAlpha(0f);
        UpdateLoadingVisibility();
    }

    private void OnEnable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged += UpdateHealthUI;
            playerHealth.OnDamaged += ShowDamageFeedback;
        }

        UpdateLoadingVisibility();
    }

    private void Start()
    {
        if (playerHealth != null)
        {
            UpdateHealthUI(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        }
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged -= UpdateHealthUI;
            playerHealth.OnDamaged -= ShowDamageFeedback;
        }
    }

    private void Update()
    {
        if (damageFeedbackImage == null)
        {
            UpdateLoadingVisibility();
            return;
        }

        targetDamageAlpha = Mathf.MoveTowards(targetDamageAlpha, 0f, damageFadeOutSpeed * Time.deltaTime);
        currentDamageAlpha = Mathf.MoveTowards(currentDamageAlpha, targetDamageAlpha, damageFadeOutSpeed * Time.deltaTime);
        SetDamageFeedbackAlpha(currentDamageAlpha);
        UpdateLoadingVisibility();
    }

    private void UpdateHealthUI(float currentHealth, float maxHealth)
    {
        if (healthSlider == null)
            return;

        healthSlider.maxValue = maxHealth;
        healthSlider.value = currentHealth;

        if (fillObject != null)
        {
            fillObject.SetActive(currentHealth > 0f);
        }

        if (fillImage != null && maxHealth > 0f)
        {
            float healthPercent = currentHealth / maxHealth;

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
    }

    private void ShowDamageFeedback(PlayerHealth.DamageFeedbackData damageData)
    {
        if (damageFeedbackImage == null || playerHealth == null || playerHealth.MaxHealth <= 0f)
            return;

        float missingHealthPercent = 1f - Mathf.Clamp01(playerHealth.CurrentHealth / playerHealth.MaxHealth);
        float peakAlpha = Mathf.Lerp(minDamageAlpha, maxDamageAlpha, missingHealthPercent);

        targetDamageAlpha = Mathf.Max(targetDamageAlpha, peakAlpha);
        currentDamageAlpha = Mathf.Max(currentDamageAlpha, peakAlpha);
        SetDamageFeedbackAlpha(currentDamageAlpha);
    }

    private void SetDamageFeedbackAlpha(float alpha)
    {
        if (damageFeedbackImage == null)
            return;

        Color color = damageFeedbackImage.color;
        color.a = Mathf.Clamp01(alpha);
        damageFeedbackImage.color = color;
    }

    private Image FindDamageFeedbackImage(Transform root)
    {
        if (root == null)
            return null;

        Image[] images = root.GetComponentsInChildren<Image>(true);

        for (int i = 0; i < images.Length; i++)
        {
            if (images[i] != null && images[i].name == "DamageFeedBack")
            {
                return images[i];
            }
        }

        return null;
    }

    private void EnsureHealthCanvasGroup()
    {
        GameObject targetObject = GetVisibilityRoot();

        if (targetObject == null)
            return;

        if (healthCanvasGroup != null && healthCanvasGroupTarget == targetObject)
            return;

        healthCanvasGroup = targetObject.GetComponent<CanvasGroup>();

        if (healthCanvasGroup == null)
        {
            healthCanvasGroup = targetObject.AddComponent<CanvasGroup>();
        }

        healthCanvasGroupTarget = targetObject;
    }

    public GameObject GetVisibilityRoot()
    {
        if (healthVisibilityRoot != null)
            return healthVisibilityRoot;

        if (healthSlider != null)
        {
            Canvas canvas = healthSlider.GetComponentInParent<Canvas>(true);

            if (canvas != null)
            {
                Transform current = healthSlider.transform;
                Transform topLevelUiRoot = current;

                while (current.parent != null && current.parent != canvas.transform)
                {
                    current = current.parent;
                    topLevelUiRoot = current;
                }

                if (topLevelUiRoot != null)
                    return topLevelUiRoot.gameObject;
            }

            return healthSlider.gameObject;
        }

        return transform is RectTransform ? gameObject : null;
    }

    private void UpdateLoadingVisibility()
    {
        if (!hideWhileLoading)
            return;

        EnsureHealthCanvasGroup();

        if (healthCanvasGroup == null)
            return;

        bool shouldShow = !IsLoadingScreenVisible();

        if (lastLoadingVisibilityState == shouldShow)
            return;

        healthCanvasGroup.alpha = shouldShow ? 1f : 0f;
        healthCanvasGroup.interactable = shouldShow;
        healthCanvasGroup.blocksRaycasts = shouldShow;
        lastLoadingVisibilityState = shouldShow;
    }

    private bool IsLoadingScreenVisible()
    {
        return UILoading.IsAnyVisible;
    }
}
