using UnityEngine;
using UnityEngine.EventSystems;

public class MenuButtonHoverSound : MonoBehaviour, IPointerEnterHandler
{
    [Header("References")]
    [SerializeField] private AudioSource audioSource;

    [Header("Sound")]
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] [Range(0f, 1f)] private float hoverVolume = 0.8f;

    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (audioSource == null)
            return;

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (audioSource == null || hoverClip == null)
            return;

        audioSource.PlayOneShot(hoverClip, hoverVolume);
    }
}
