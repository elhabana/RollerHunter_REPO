using TMPro;
using UnityEngine;

public class UIWave : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject root;
    [SerializeField] private GameObject panelWaveTuto;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text timerText;

    private CanvasGroup canvasGroup;
    private int lastDisplayedSeconds = int.MinValue;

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
            waveText.text = "Ronda " + waveNumber;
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
            return;
        }

        root.SetActive(visible);
    }

    private void SetTutorialVisible(bool visible)
    {
        if (panelWaveTuto == null)
            return;

        panelWaveTuto.SetActive(visible);
    }
}
