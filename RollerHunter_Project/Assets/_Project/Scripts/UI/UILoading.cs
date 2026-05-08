using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UILoading : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TMP_Text loadingText;
    [SerializeField] private Slider progressSlider;

    [Header("Content")]
    [SerializeField] private string message = "Cargando...";
    [SerializeField] private bool showOnAwake = true;
    [SerializeField] private float minimumVisibleDuration = 1f;

    public bool IsVisible => panelRoot != null && panelRoot.activeSelf;
    public float MinimumVisibleDuration => Mathf.Max(0f, minimumVisibleDuration);
    public float CurrentProgress => progressSlider != null ? progressSlider.value : 0f;

    private float shownAtTime;

    private void Awake()
    {
        TryAutoBind();

        if (showOnAwake)
        {
            Show();
        }
        else
        {
            Hide();
        }
    }

    public void Show()
    {
        Show(message);
    }

    public void Show(string customMessage)
    {
        TryAutoBind();
        shownAtTime = Time.unscaledTime;

        if (loadingText != null)
        {
            loadingText.text = string.IsNullOrWhiteSpace(customMessage) ? message : customMessage;
        }

        SetProgress(0f);

        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
        }
    }

    public void Hide()
    {
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    public void SetProgress(float progress)
    {
        if (progressSlider != null)
        {
            progressSlider.value = Mathf.Clamp01(progress);
        }
    }

    public float GetRemainingVisibleTime()
    {
        return Mathf.Max(0f, MinimumVisibleDuration - (Time.unscaledTime - shownAtTime));
    }

    private void TryAutoBind()
    {
        if (panelRoot == null)
        {
            Transform panelTransform = transform.Find("LoadingPanel");

            if (panelTransform != null)
            {
                panelRoot = panelTransform.gameObject;
            }
        }

        if (loadingText == null && panelRoot != null)
        {
            loadingText = panelRoot.GetComponentInChildren<TMP_Text>(true);
        }

        if (progressSlider == null && panelRoot != null)
        {
            progressSlider = panelRoot.GetComponentInChildren<Slider>(true);
        }
    }
}
