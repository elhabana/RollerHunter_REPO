using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class OptionsPanelControls : MonoBehaviour
{
    private const string GameplaySceneName = "Gameplay";
    private const string MainMenuSceneName = "MainMenu";
    private const string VolumePrefsKey = "volumenAudio";
    private const float DefaultVolume = 0.5f;
    private const int OptionsSortingOrder = 10000;

    [SerializeField] private MainMenuOptions menuOptions;
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Button exitButton;
    [SerializeField] private Image muteImage;

    private CameraController cameraController;
    private Canvas optionsCanvas;
    private CanvasGroup optionsCanvasGroup;
    private Image[] muteImages;
    private LogicaVolumen[] volumeLogics;
    private LogicaBrillo[] sensitivityLogics;

    public void Initialize(MainMenuOptions owner)
    {
        menuOptions = owner;
        ConfigureControls();
    }

    private void Awake()
    {
        ConfigureControls();
    }

    private void OnEnable()
    {
        ConfigureControls();
    }

    private void OnDisable()
    {
        RemoveControlListeners();
    }

    private void ConfigureControls()
    {
        ResolveReferences();
        BringPanelToFront();
        ConfigureSensitivitySlider();
        ConfigureVolumeSlider();
        ConfigureFullscreenToggle();
        ConfigureExitButton();
        UpdateLabels();
    }

    private void RemoveControlListeners()
    {
        if (sensitivitySlider != null)
        {
            sensitivitySlider.onValueChanged.RemoveListener(SetSensitivity);
        }

        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.RemoveListener(SetVolume);
        }

        if (fullscreenToggle != null)
        {
            fullscreenToggle.onValueChanged.RemoveListener(SetFullscreen);
        }

        if (exitButton != null)
        {
            exitButton.onClick.RemoveListener(HandleExitButtonPressed);
            exitButton.onClick.RemoveListener(CloseOptionsPanel);
        }
    }

    private void ConfigureSensitivitySlider()
    {
        if (sensitivitySlider == null)
            return;

        sensitivitySlider.minValue = 0f;
        sensitivitySlider.maxValue = 1f;
        sensitivitySlider.wholeNumbers = false;
        sensitivitySlider.onValueChanged.RemoveListener(SetSensitivity);
        sensitivitySlider.onValueChanged.AddListener(SetSensitivity);

        float currentSensitivity = cameraController != null
            ? cameraController.CurrentMouseSensitivity
            : CameraController.DefaultMouseSensitivity;

        float savedSliderValue = CameraController.GetSavedMouseSensitivitySliderValue(currentSensitivity);
        sensitivitySlider.SetValueWithoutNotify(savedSliderValue);
        ApplySensitivityToCamera(savedSliderValue);
    }

    private void ConfigureVolumeSlider()
    {
        if (volumeSlider == null)
            return;

        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 1f;
        volumeSlider.wholeNumbers = false;
        volumeSlider.onValueChanged.RemoveListener(SetVolume);
        volumeSlider.onValueChanged.AddListener(SetVolume);

        float savedVolume = PlayerPrefs.GetFloat(VolumePrefsKey, DefaultVolume);
        volumeSlider.SetValueWithoutNotify(Mathf.Clamp01(savedVolume));
        SetVolume(volumeSlider.value);
    }

    private void ConfigureFullscreenToggle()
    {
        if (fullscreenToggle == null)
            return;

        fullscreenToggle.onValueChanged.RemoveListener(SetFullscreen);
        fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
    }

    private void ConfigureExitButton()
    {
        if (exitButton == null)
            return;

        exitButton.onClick.RemoveListener(HandleExitButtonPressed);
        exitButton.onClick.RemoveListener(CloseOptionsPanel);
        exitButton.onClick.AddListener(HandleExitButtonPressed);
    }

    private void SetSensitivity(float value)
    {
        float sliderValue = Mathf.Clamp01(value);
        CameraController.SaveMouseSensitivitySliderValue(sliderValue);
        ApplySensitivityToCamera(sliderValue);
    }

    private void ApplySensitivityToCamera(float sliderValue)
    {
        if (cameraController == null)
        {
            cameraController = GameplayReferenceCache.GetCameraController();
        }

        if (cameraController != null)
        {
            cameraController.SetMouseSensitivityFromSlider(sliderValue);
        }
    }

    private void SetVolume(float value)
    {
        float volume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(VolumePrefsKey, volume);
        AudioListener.volume = volume;
        UpdateVolumeLogicMuteImages(volume);
        UpdateMuteImages(volume);
    }

    private void SetFullscreen(bool fullscreen)
    {
        Screen.fullScreen = fullscreen;
    }

    private void UpdateLabels()
    {
        TMP_Text[] labels = GetComponentsInChildren<TMP_Text>(true);

        for (int i = 0; i < labels.Length; i++)
        {
            TMP_Text label = labels[i];

            if (label == null)
                continue;

            string lowerName = label.name.ToLowerInvariant();
            string lowerText = label.text.ToLowerInvariant();

            if (lowerName.Contains("brillo") || lowerText.Contains("brillo") || lowerText.Contains("sensibilidad"))
            {
                label.text = "Sensitivity";
            }
            else if (lowerName.Contains("volumen") || lowerText.Contains("volumen") || lowerText.Contains("volume"))
            {
                label.text = "Volume";
            }
            else if (lowerName.Contains("pantalla") || lowerText.Contains("pantalla") || lowerText.Contains("fullscreen") || lowerText.Contains("full screen"))
            {
                label.text = "Full Screen";
            }
        }
    }
}
