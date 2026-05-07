using UnityEngine;

public class MainMenuMusicPlayer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private AudioSource audioSource;

    [Header("Music")]
    [SerializeField] private AudioClip musicClip;
    [SerializeField] [Range(0f, 1f)] private float musicVolume = 0.6f;
    [SerializeField] private bool loop = true;
    [SerializeField] private bool playOnStart = true;

    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (audioSource == null)
            return;

        audioSource.playOnAwake = false;
        audioSource.loop = loop;
        audioSource.spatialBlend = 0f;
        audioSource.volume = musicVolume;
    }

    private void Start()
    {
        if (playOnStart)
        {
            PlayMusic();
        }
    }

    public void PlayMusic()
    {
        if (audioSource == null || musicClip == null)
            return;

        if (audioSource.clip != musicClip)
        {
            audioSource.clip = musicClip;
        }

        audioSource.loop = loop;
        audioSource.volume = musicVolume;

        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    public void StopMusic()
    {
        if (audioSource == null)
            return;

        audioSource.Stop();
    }
}
