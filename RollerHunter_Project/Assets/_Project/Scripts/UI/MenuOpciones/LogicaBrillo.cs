using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LogicaBrillo : MonoBehaviour
{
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
        ApplyValueToCamera(sliderValue);
    }

    public void ChangeSlider(float valor)
    {
        sliderValue = valor;
        SaveAndApplyValue(sliderValue);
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

        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;

        float currentSensitivity = cameraController != null
            ? cameraController.CurrentMouseSensitivity
            : CameraController.DefaultMouseSensitivity;

        sliderValue = CameraController.GetSavedMouseSensitivitySliderValue(currentSensitivity);
        slider.SetValueWithoutNotify(sliderValue);
        ApplyValueToCamera(sliderValue);
    }

    private void SaveAndApplyValue(float value)
    {
        sliderValue = Mathf.Clamp01(value);
        CameraController.SaveMouseSensitivitySliderValue(sliderValue);
        ApplyValueToCamera(sliderValue);
    }

    private void ApplyValueToCamera(float sliderSensitivity)
    {
        if (cameraController == null)
        {
            cameraController = GameplayReferenceCache.GetCameraController();
        }

        if (cameraController != null)
        {
            cameraController.SetMouseSensitivityFromSlider(sliderSensitivity);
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

            if (label != null && (label.name.Contains("Brillo") || label.text.Contains("Sensibilidad")))
            {
                label.text = "Sensitivity";
                return;
            }
        }
    }
}
