using TMPro;
using UnityEngine;

public class UIWave : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text timerText;

    private void Start()
    {
        if (root != null)
        {
            root.SetActive(false);
        }
    }

    public void ShowWave(int waveNumber)
    {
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
        if (timerText != null)
        {
            timerText.text = Mathf.CeilToInt(timeLeft).ToString();
        }
    }

    public void HideWaveUI()
    {
        if (root != null)
        {
            root.SetActive(false);
        }
    }
}
