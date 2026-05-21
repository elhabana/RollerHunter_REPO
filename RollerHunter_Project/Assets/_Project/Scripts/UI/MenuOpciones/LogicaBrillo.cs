using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LogicaBrillo : MonoBehaviour
{
    private const float DefaultMouseSensitivity = 70f;
    private const float MinMouseSensitivity = 1f;
    private const float MaxMouseSensitivity = 200f;

    public Slider slider;
    public float sliderValue;
    public Image panelBrillo;

    private CameraController cameraController;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        ResolveReferences();
        ConfigureSliderListener();
        ConfigureInitialValue();
        UpdateLabel();
    }

    private void OnDisable()
    {
        if (slider != null)
        {
            slider.onValueChanged.RemoveListener(ChangeSlider);
        }
    }

    private void Start()
    {
        ApplyValue(sliderValue);
    }

    public void ChangeSlider(float valor)
    {
        sliderValue = valor;
        ApplyValue(sliderValue);
    }

    private void ResolveReferences()
    {
        if (slider == null)
        {
            slider = GetComponent<Slider>() ??
                GetComponentInChildren<Slider>(true) ??
                GetComponentInParent<Slider>();
        }

        if (cameraController == null)
        {
            cameraController = GameplayReferenceCache.GetCameraController();
        }
    }

    private void ConfigureSliderListener()
    {
        if (slider == null)
            return;

        slider.onValueChanged.RemoveListener(ChangeSlider);
        slider.onValueChanged.AddListener(ChangeSlider);
    }

    private void ConfigureInitialValue()
    {
        if (slider == null)
            return;

        slider.minValue = MinMouseSensitivity;
        slider.maxValue = MaxMouseSensitivity;
        slider.wholeNumbers = false;

        float currentSensitivity = cameraController != null
            ? cameraController.CurrentMouseSensitivity
            : DefaultMouseSensitivity;

        sliderValue = PlayerPrefs.GetFloat(CameraController.MouseSensitivityPrefsKey, currentSensitivity);
        slider.SetValueWithoutNotify(Mathf.Clamp(sliderValue, MinMouseSensitivity, MaxMouseSensitivity));
    }

    private void ApplyValue(float value)
    {
        float sensitivity = Mathf.Clamp(value, MinMouseSensitivity, MaxMouseSensitivity);
        sliderValue = sensitivity;
        PlayerPrefs.SetFloat(CameraController.MouseSensitivityPrefsKey, sensitivity);

        if (cameraController == null)
        {
            cameraController = GameplayReferenceCache.GetCameraController();
        }

        if (cameraController != null)
        {
            cameraController.SetMouseSensitivity(sensitivity);
        }
    }

    private void UpdateLabel()
    {
        TMP_Text[] labels = GetComponentsInParent<Transform>(true)[0]
            .root
            .GetComponentsInChildren<TMP_Text>(true);

        for (int i = 0; i < labels.Length; i++)
        {
            TMP_Text label = labels[i];

            if (label != null && label.name.Contains("Brillo"))
            {
                label.text = "Sensibilidad";
                return;
            }
        }
    }
}
