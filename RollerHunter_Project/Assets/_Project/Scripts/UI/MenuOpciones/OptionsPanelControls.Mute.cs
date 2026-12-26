using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class OptionsPanelControls
{
    private void ResolveMuteReferences()
    {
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

    private void UpdateMuteImages(float volume)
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

    private Image[] FindMuteImages()
    {
        Image[] images = GetComponentsInChildren<Image>(true);
        List<Image> matches = new List<Image>();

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
