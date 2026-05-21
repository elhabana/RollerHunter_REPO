using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OptionsPanelControls : MonoBehaviour
{
    private const float DefaultMouseSensitivity = 70f;
    private const float MinMouseSensitivity = 1f;
    private const float MaxMouseSensitivity = 200f;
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
            exitButton.onClick.RemoveListener(CloseOptionsPanel);
        }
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

    private void ResolveReferences()
    {
        if (menuOptions == null)
        {
            menuOptions = GetComponent<MainMenuOptions>() ??
                GetComponentInParent<MainMenuOptions>(true) ??
                Object.FindFirstObjectByType<MainMenuOptions>(FindObjectsInactive.Include);
        }

        if (cameraController == null)
        {
            cameraController = GameplayReferenceCache.GetCameraController();
        }

        Slider[] sliders = GetComponentsInChildren<Slider>(true);

        if (sensitivitySlider == null)
        {
            sensitivitySlider = FindSliderByName(sliders, "sensib") ??
                FindSliderByName(sliders, "brillo") ??
                FindSliderByName(sliders, "sensitivity") ??
                GetSliderByIndex(sliders, 0);
        }

        if (volumeSlider == null || volumeSlider == sensitivitySlider)
        {
            volumeSlider = FindSliderByName(sliders, "volumen") ??
                FindSliderByName(sliders, "volume") ??
                GetFirstDifferentSlider(sliders, sensitivitySlider);
        }

        if (fullscreenToggle == null)
        {
            fullscreenToggle = GetComponentInChildren<Toggle>(true);
        }

        if (exitButton == null)
        {
            exitButton = FindButtonByName("exit") ??
                FindButtonByName("salir") ??
                FindButtonByName("cerrar") ??
                FindButtonByName("back");
        }

        if (muteImage == null)
        {
            LogicaVolumen volumeLogic = GetComponentInChildren<LogicaVolumen>(true);

            if (volumeLogic != null)
            {
                muteImage = volumeLogic.imagenMute;
            }
        }

        volumeLogics = GetComponentsInChildren<LogicaVolumen>(true);

        if (muteImage == null)
        {
            muteImage = FindImageByName("mute") ??
                FindImageByName("mudo") ??
                FindImageByName("silencio") ??
                FindMuteImageNearVolumeSlider();
        }

        muteImages = FindMuteImages();
    }

    private void ConfigureSensitivitySlider()
    {
        if (sensitivitySlider == null)
            return;

        sensitivitySlider.minValue = MinMouseSensitivity;
        sensitivitySlider.maxValue = MaxMouseSensitivity;
        sensitivitySlider.wholeNumbers = false;
        sensitivitySlider.onValueChanged.RemoveListener(SetSensitivity);
        sensitivitySlider.onValueChanged.AddListener(SetSensitivity);

        float currentSensitivity = cameraController != null
            ? cameraController.CurrentMouseSensitivity
            : DefaultMouseSensitivity;

        float savedSensitivity = PlayerPrefs.GetFloat(CameraController.MouseSensitivityPrefsKey, currentSensitivity);
        sensitivitySlider.SetValueWithoutNotify(Mathf.Clamp(savedSensitivity, MinMouseSensitivity, MaxMouseSensitivity));
        SetSensitivity(sensitivitySlider.value);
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

        exitButton.onClick.RemoveListener(CloseOptionsPanel);
        exitButton.onClick.AddListener(CloseOptionsPanel);
    }

    private void SetSensitivity(float value)
    {
        float sensitivity = Mathf.Clamp(value, MinMouseSensitivity, MaxMouseSensitivity);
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

    private void SetVolume(float value)
    {
        float volume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(VolumePrefsKey, volume);
        AudioListener.volume = volume;
        UpdateVolumeLogicMuteImages(volume);
        UpdateMuteImage(volume);
    }

    private void SetFullscreen(bool fullscreen)
    {
        Screen.fullScreen = fullscreen;
    }

    private void CloseOptionsPanel()
    {
        if (menuOptions == null)
        {
            menuOptions = GetComponent<MainMenuOptions>() ??
                GetComponentInParent<MainMenuOptions>(true);
        }

        if (menuOptions != null)
        {
            menuOptions.CloseOptionsMenu();
        }
        else
        {
            gameObject.SetActive(false);
        }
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

            if (lowerName.Contains("brillo") || lowerText.Contains("brillo"))
            {
                label.text = "Sensibilidad";
            }
            else if (lowerName.Contains("volumen") || lowerText.Contains("volumen") || lowerText.Contains("volume"))
            {
                label.text = "Volumen";
            }
            else if (lowerName.Contains("pantalla") || lowerText.Contains("fullscreen") || lowerText.Contains("full screen"))
            {
                label.text = "Pantalla completa";
            }
        }
    }

    private void BringPanelToFront()
    {
        transform.SetAsLastSibling();

        if (optionsCanvas == null)
        {
            optionsCanvas = GetComponent<Canvas>();
        }

        if (optionsCanvas == null)
        {
            optionsCanvas = gameObject.AddComponent<Canvas>();
        }

        Canvas parentCanvas = transform.parent != null
            ? transform.parent.GetComponentInParent<Canvas>()
            : null;

        if (parentCanvas != null)
        {
            optionsCanvas.renderMode = parentCanvas.renderMode;
            optionsCanvas.worldCamera = parentCanvas.worldCamera;
            optionsCanvas.planeDistance = parentCanvas.planeDistance;
            optionsCanvas.sortingLayerID = parentCanvas.sortingLayerID;
        }

        optionsCanvas.overrideSorting = true;
        optionsCanvas.sortingOrder = OptionsSortingOrder;

        if (GetComponent<GraphicRaycaster>() == null)
        {
            gameObject.AddComponent<GraphicRaycaster>();
        }

        if (optionsCanvasGroup == null)
        {
            optionsCanvasGroup = GetComponent<CanvasGroup>();
        }

        if (optionsCanvasGroup == null)
        {
            optionsCanvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        optionsCanvasGroup.alpha = 1f;
        optionsCanvasGroup.interactable = true;
        optionsCanvasGroup.blocksRaycasts = true;
    }

    private void UpdateMuteImage(float volume)
    {
        bool muted = volume <= 0.0001f;

        if (muteImage != null)
        {
            muteImage.enabled = muted;
            muteImage.gameObject.SetActive(muted);
        }

        if (muteImages == null)
            return;

        for (int i = 0; i < muteImages.Length; i++)
        {
            Image image = muteImages[i];

            if (image == null)
                continue;

            image.enabled = muted;
            image.gameObject.SetActive(muted);
        }
    }

    private Slider FindSliderByName(Slider[] sliders, string namePart)
    {
        for (int i = 0; i < sliders.Length; i++)
        {
            Slider slider = sliders[i];

            if (slider != null && slider.name.ToLowerInvariant().Contains(namePart))
            {
                return slider;
            }
        }

        return null;
    }

    private Slider GetSliderByIndex(Slider[] sliders, int index)
    {
        return sliders != null && index >= 0 && index < sliders.Length ? sliders[index] : null;
    }

    private Slider GetFirstDifferentSlider(Slider[] sliders, Slider excludedSlider)
    {
        for (int i = 0; i < sliders.Length; i++)
        {
            if (sliders[i] != null && sliders[i] != excludedSlider)
            {
                return sliders[i];
            }
        }

        return null;
    }

    private Button FindButtonByName(string namePart)
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];

            if (button != null && button.name.ToLowerInvariant().Contains(namePart))
            {
                return button;
            }
        }

        return null;
    }

    private Image FindImageByName(string namePart)
    {
        Image[] images = GetComponentsInChildren<Image>(true);

        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];

            if (image != null && image.name.ToLowerInvariant().Contains(namePart))
            {
                return image;
            }
        }

        return null;
    }

    private Image[] FindMuteImages()
    {
        Image[] images = GetComponentsInChildren<Image>(true);
        System.Collections.Generic.List<Image> matches = new System.Collections.Generic.List<Image>();

        if (muteImage != null)
        {
            matches.Add(muteImage);
        }

        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];

            if (image == null)
                continue;

            string lowerName = image.name.ToLowerInvariant();

            if ((lowerName.Contains("mute") || lowerName.Contains("mudo") || lowerName.Contains("silencio")) &&
                !matches.Contains(image))
            {
                matches.Add(image);
            }
        }

        return matches.ToArray();
    }

    private void UpdateVolumeLogicMuteImages(float volume)
    {
        if (volumeLogics == null)
            return;

        for (int i = 0; i < volumeLogics.Length; i++)
        {
            LogicaVolumen volumeLogic = volumeLogics[i];

            if (volumeLogic == null)
                continue;

            volumeLogic.sliderValue = volume;
            volumeLogic.RevisarSiEstoyMute();

            if (muteImage == null && volumeLogic.imagenMute != null)
            {
                muteImage = volumeLogic.imagenMute;
            }
        }
    }

    private Image FindMuteImageNearVolumeSlider()
    {
        if (volumeSlider == null)
            return null;

        Transform searchRoot = volumeSlider.transform.parent != null
            ? volumeSlider.transform.parent
            : volumeSlider.transform;

        Image[] images = searchRoot.GetComponentsInChildren<Image>(true);

        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];

            if (image == null || image.GetComponentInParent<Slider>(true) == volumeSlider)
                continue;

            return image;
        }

        return null;
    }
}
