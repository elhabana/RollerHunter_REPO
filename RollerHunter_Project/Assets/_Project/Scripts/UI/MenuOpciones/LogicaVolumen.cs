using UnityEngine;
using UnityEngine.UI;

public class LogicaVolumen : MonoBehaviour
{
    private const string VolumePrefsKey = "volumenAudio";
    private const float DefaultVolume = 0.5f;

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

        if (slider != null)
        {
            slider.onValueChanged.RemoveListener(ChangeSlider);
            slider.onValueChanged.AddListener(ChangeSlider);
            sliderValue = PlayerPrefs.GetFloat(VolumePrefsKey, DefaultVolume);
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
        sliderValue = PlayerPrefs.GetFloat(VolumePrefsKey, DefaultVolume);
        AudioListener.volume = sliderValue;
        RevisarSiEstoyMute();
    }

    public void ChangeSlider(float valor)
    {
        sliderValue = Mathf.Clamp01(valor);
        PlayerPrefs.SetFloat(VolumePrefsKey, sliderValue);
        AudioListener.volume = sliderValue;
        RevisarSiEstoyMute();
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
