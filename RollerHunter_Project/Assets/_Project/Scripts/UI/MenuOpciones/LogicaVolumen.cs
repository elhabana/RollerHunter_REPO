using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class LogicaVolumen : MonoBehaviour
{
    public const string VolumePrefsKey = "volumenAudio";
    public const float DefaultVolume = 0.5f;

    public Slider slider;
    public float sliderValue;
    public Image imagenMute;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        ResolveReferences();
        sliderValue = GetSavedVolume();

        if (slider != null)
        {
            slider.onValueChanged.RemoveListener(ChangeSlider);
            slider.onValueChanged.AddListener(ChangeSlider);
            slider.SetValueWithoutNotify(Mathf.Clamp01(sliderValue));
        }

        AudioListener.volume = sliderValue;
        RevisarSiEstoyMute();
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
        sliderValue = GetSavedVolume();
        AudioListener.volume = sliderValue;
        RevisarSiEstoyMute();
    }

    public static float GetSavedVolume()
    {
        return Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePrefsKey, DefaultVolume));
    }

    public void ChangeSlider(float valor)
    {
        if (!IsChangeFromAssignedSlider())
            return;

        sliderValue = Mathf.Clamp01(valor);
        PlayerPrefs.SetFloat(VolumePrefsKey, sliderValue);
        AudioListener.volume = sliderValue;
        RevisarSiEstoyMute();
    }

    private bool IsChangeFromAssignedSlider()
    {
        if (slider == null || EventSystem.current == null)
            return true;

        GameObject selectedObject = EventSystem.current.currentSelectedGameObject;

        if (selectedObject == null)
            return true;

        Slider selectedSlider = selectedObject.GetComponent<Slider>() ??
            selectedObject.GetComponentInParent<Slider>();

        return selectedSlider == null || selectedSlider == slider;
    }

    public void RevisarSiEstoyMute()
    {
        if (imagenMute == null)
            return;

        bool muted = sliderValue <= 0.0001f;
        imagenMute.enabled = muted;
        imagenMute.gameObject.SetActive(muted);
    }

    private void ResolveReferences()
    {
        if (slider == null)
        {
            slider = GetComponent<Slider>() ??
                GetComponentInChildren<Slider>(true) ??
                GetComponentInParent<Slider>();
        }

        if (imagenMute == null)
        {
            imagenMute = FindImageByName("mute") ??
                FindImageByName("mudo") ??
                FindImageByName("silencio");
        }
    }

    private Image FindImageByName(string namePart)
    {
        Transform root = ResolveSearchRoot();
        Image[] images = root.GetComponentsInChildren<Image>(true);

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

    private Transform ResolveSearchRoot()
    {
        OptionsPanelControls optionsPanel = GetComponentInParent<OptionsPanelControls>(true);

        if (optionsPanel != null)
        {
            return optionsPanel.transform;
        }

        MainMenuOptions menuOptions = GetComponentInParent<MainMenuOptions>(true);

        if (menuOptions != null && menuOptions.optionsMenu != null)
        {
            return menuOptions.optionsMenu.transform;
        }

        return transform.root != null ? transform.root : transform;
    }
}
