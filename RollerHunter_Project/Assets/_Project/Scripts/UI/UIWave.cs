using TMPro;
using UnityEngine;

public class UIWave : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text timerText;

    private int lastDisplayedSeconds = int.MinValue;

    private void Start()
    {
        if (root != null)
        {
            root.SetActive(false);
        }
    }

    public void ShowWave(int waveNumber)
    {
        lastDisplayedSeconds = int.MinValue;

        if (root != null)
        {
            root.SetActive(true);
        }

        if (waveText != null)
        {
            waveText.text = "Ronda " + waveNumber;
        }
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

        if (root != null)
        {
            root.SetActive(false);
        }
    }
}
