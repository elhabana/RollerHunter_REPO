using UnityEngine;
using UnityEngine.UI;

public partial class OptionsPanelControls
{
    private void ResolveReferences()
    {
        ResolveOwner();
        ResolveCamera();
        ResolveControlReferences();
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
