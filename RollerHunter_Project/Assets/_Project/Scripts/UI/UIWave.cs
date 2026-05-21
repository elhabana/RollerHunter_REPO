using TMPro;
using System;
using UnityEngine;

public class UIWave : MonoBehaviour
{
    private static int visibleWavePanelCount;

    public static event Action<bool> WaveVisibilityChanged;
    public static bool IsAnyWaveVisible => visibleWavePanelCount > 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        visibleWavePanelCount = 0;
        WaveVisibilityChanged = null;
    }

    [Header("References")]
    [SerializeField] private GameObject root;
    [SerializeField] private GameObject panelWaveTuto;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text timerText;

    private CanvasGroup canvasGroup;
    private int lastDisplayedSeconds = int.MinValue;
    private bool isVisible;

    private void Awake()
    {
        if (root == null)
        {
            root = gameObject;
        }

        if (root != null)
        {
            canvasGroup = root.GetComponent<CanvasGroup>();

            if (canvasGroup == null)
            {
                canvasGroup = root.AddComponent<CanvasGroup>();
            }

            if (!root.activeSelf)
            {
                root.SetActive(true);
            }
        }

        SetVisible(false);
        SetTutorialVisible(false);
    }

    public void ShowWave(int waveNumber)
    {
        lastDisplayedSeconds = int.MinValue;

        SetVisible(true);

        if (waveText != null)
        {
            waveText.text = "Round " + waveNumber;
        }

        SetTutorialVisible(waveNumber == 1);
    }

    public void SetTimer(float timeLeft)
    {
        int secondsLeft = Mathf.CeilToInt(timeLeft);

        if (secondsLeft == lastDisplayedSeconds)
            return;

        lastDisplayedSeconds = secondsLeft;

        if (timerText != null)
        {
            timerText.text = secondsLeft.ToString();
        }
    }

    public void HideWaveUI()
    {
        lastDisplayedSeconds = int.MinValue;
        SetVisible(false);
        SetTutorialVisible(false);
    }

    private void SetVisible(bool visible)
    {
        if (root == null)
            return;

        if (!root.activeSelf)
        {
            root.SetActive(true);
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
        }
        else
        {
            root.SetActive(visible);
        }

        UpdateVisibleState(visible);
    }

    private void SetTutorialVisible(bool visible)
    {
        if (panelWaveTuto == null)
            return;

        panelWaveTuto.SetActive(visible);
    }

    private void UpdateVisibleState(bool visible)
    {
        if (isVisible == visible)
            return;

        isVisible = visible;
        visibleWavePanelCount = Mathf.Max(0, visibleWavePanelCount + (visible ? 1 : -1));
        WaveVisibilityChanged?.Invoke(IsAnyWaveVisible);
    }

    private void OnDestroy()
    {
        ReleaseVisibleState();
    }

    private void OnDisable()
    {
        ReleaseVisibleState();
    }

    private void ReleaseVisibleState()
    {
        if (!isVisible)
            return;

        isVisible = false;
        visibleWavePanelCount = Mathf.Max(0, visibleWavePanelCount - 1);
        WaveVisibilityChanged?.Invoke(IsAnyWaveVisible);
    }
}
