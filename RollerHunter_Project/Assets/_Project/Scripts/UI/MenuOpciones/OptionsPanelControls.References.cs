using UnityEngine;
using UnityEngine.UI;

public partial class OptionsPanelControls
{
    private const string VolumeSliderObjectName = "SliderVolumen";
    private const string SensitivitySliderObjectName = "Slider_Sens";

    private void ResolveReferences()
    {
        ResolveOwner();
        ResolveCamera();
        ResolveControlReferences();
        ConfigureLegacySliderLogicReferences();
        ResolveMuteReferences();
    }

    private void ResolveOwner()
    {
        if (menuOptions != null)
            return;

        menuOptions = GetComponent<MainMenuOptions>() ??
            GetComponentInParent<MainMenuOptions>(true) ??
            Object.FindFirstObjectByType<MainMenuOptions>(FindObjectsInactive.Include);
    }

    private void ResolveCamera()
    {
        if (cameraController == null)
        {
            cameraController = GameplayReferenceCache.GetCameraController();
        }
    }

    private void ResolveControlReferences()
    {
        Slider[] sliders = GetComponentsInChildren<Slider>(true);
        Slider namedSensitivitySlider = FindSliderByExactName(sliders, SensitivitySliderObjectName);
        Slider namedVolumeSlider = FindSliderByExactName(sliders, VolumeSliderObjectName);

        if (namedSensitivitySlider != null)
        {
            sensitivitySlider = namedSensitivitySlider;
        }
        else if (sensitivitySlider == null || sensitivitySlider == namedVolumeSlider)
        {
            sensitivitySlider = FindSliderByName(sliders, "sensib") ??
                FindSliderByName(sliders, "sensitivity") ??
                FindSliderByName(sliders, "brillo") ??
                GetSliderByIndex(sliders, 0);
        }

        if (namedVolumeSlider != null)
        {
            volumeSlider = namedVolumeSlider;
        }
        else if (volumeSlider == null || volumeSlider == sensitivitySlider)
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
    }

    private void ConfigureLegacySliderLogicReferences()
    {
        Slider[] sliders = GetComponentsInChildren<Slider>(true);
        volumeLogics = GetComponentsInChildren<LogicaVolumen>(true);
        sensitivityLogics = GetComponentsInChildren<LogicaBrillo>(true);

        RemoveLegacySliderListeners(sliders);

        for (int i = 0; i < volumeLogics.Length; i++)
        {
            LogicaVolumen volumeLogic = volumeLogics[i];

            if (volumeLogic == null)
                continue;

            volumeLogic.slider = volumeSlider;

            if (volumeSlider != null)
            {
                volumeSlider.onValueChanged.RemoveListener(volumeLogic.ChangeSlider);
                volumeSlider.onValueChanged.AddListener(volumeLogic.ChangeSlider);
            }
        }

        for (int i = 0; i < sensitivityLogics.Length; i++)
        {
            LogicaBrillo sensitivityLogic = sensitivityLogics[i];

            if (sensitivityLogic == null)
                continue;

            sensitivityLogic.slider = sensitivitySlider;

            if (sensitivitySlider != null)
            {
                sensitivitySlider.onValueChanged.RemoveListener(sensitivityLogic.ChangeSlider);
                sensitivitySlider.onValueChanged.AddListener(sensitivityLogic.ChangeSlider);
            }
        }
    }

    private void RemoveLegacySliderListeners(Slider[] sliders)
    {
        if (sliders == null)
            return;

        for (int sliderIndex = 0; sliderIndex < sliders.Length; sliderIndex++)
        {
            Slider slider = sliders[sliderIndex];

            if (slider == null)
                continue;

            if (volumeLogics != null)
            {
                for (int logicIndex = 0; logicIndex < volumeLogics.Length; logicIndex++)
                {
                    LogicaVolumen volumeLogic = volumeLogics[logicIndex];

                    if (volumeLogic != null)
                    {
                        slider.onValueChanged.RemoveListener(volumeLogic.ChangeSlider);
                    }
                }
            }

            if (sensitivityLogics == null)
                continue;

            for (int logicIndex = 0; logicIndex < sensitivityLogics.Length; logicIndex++)
            {
                LogicaBrillo sensitivityLogic = sensitivityLogics[logicIndex];

                if (sensitivityLogic != null)
                {
                    slider.onValueChanged.RemoveListener(sensitivityLogic.ChangeSlider);
                }
            }
        }
    }

    private Slider FindSliderByExactName(Slider[] sliders, string sliderName)
    {
        if (sliders == null || string.IsNullOrWhiteSpace(sliderName))
            return null;

        for (int i = 0; i < sliders.Length; i++)
        {
            Slider slider = sliders[i];

            if (slider != null && slider.name == sliderName)
            {
                return slider;
            }
        }

        return null;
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
}
