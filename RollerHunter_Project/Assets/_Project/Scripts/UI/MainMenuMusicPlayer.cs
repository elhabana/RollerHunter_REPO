using UnityEngine;

public class MainMenuMusicPlayer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private AudioSource audioSource;

    [Header("Music")]
    [SerializeField] private AudioClip musicClip;
    [SerializeField] [Range(0f, 1f)] private float musicVolume = 0.6f;
    [SerializeField] private bool loop = true;
    [SerializeField] private bool gameplayMusicLoop = true;
    [SerializeField] private bool playOnStart = true;
    [SerializeField] private float fadeDuration = 1f;

    private Coroutine fadeCoroutine;
    private float currentTargetVolume;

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
        audioSource.volume = 0f;
        currentTargetVolume = musicVolume;
    }

    private void Start()
    {
        if (playOnStart)
        {
            FadeToConfiguredClip();
        }
    }

    public void PlayMusic()
    {
        PlayClip(musicClip, musicVolume, false, loop);
    }

    public void FadeToConfiguredClip()
    {
        PlayClip(musicClip, musicVolume, true, loop);
    }

    public void FadeToClip(AudioClip newClip)
    {
        FadeToClip(newClip, musicVolume);
    }

    public void FadeToClip(AudioClip newClip, float targetVolume)
    {
        PlayClip(newClip, Mathf.Clamp01(targetVolume), true, loop);
    }

    public void FadeToGameplayClip(AudioClip newClip, float targetVolume)
    {
        PlayClip(newClip, Mathf.Clamp01(targetVolume), true, gameplayMusicLoop);
    }

    public void StopMusic()
    {
        if (audioSource == null)
            return;

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        audioSource.Stop();
        audioSource.clip = null;
        audioSource.volume = 0f;
    }

    private void PlayClip(AudioClip clipToPlay, float targetVolume, bool useFade, bool shouldLoop)
    {
        if (audioSource == null || clipToPlay == null)
            return;

        currentTargetVolume = Mathf.Clamp01(targetVolume);

        if (audioSource.clip == clipToPlay && audioSource.isPlaying)
        {
            audioSource.loop = shouldLoop;

            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
            }

            if (useFade && fadeDuration > 0f && !Mathf.Approximately(audioSource.volume, currentTargetVolume))
            {
                fadeCoroutine = StartCoroutine(FadeVolumeOnlyCoroutine(currentTargetVolume));
            }
            else
            {
                audioSource.volume = currentTargetVolume;
                fadeCoroutine = null;
            }

            return;
        }

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }

        if (!useFade || fadeDuration <= 0f)
        {
            audioSource.Stop();
            audioSource.clip = clipToPlay;
            audioSource.loop = shouldLoop;
            audioSource.volume = currentTargetVolume;
            audioSource.Play();
            fadeCoroutine = null;
            return;
        }

        fadeCoroutine = StartCoroutine(FadeToClipCoroutine(clipToPlay, shouldLoop));
    }

    private System.Collections.IEnumerator FadeToClipCoroutine(AudioClip nextClip, bool shouldLoop)
    {
        if (audioSource.isPlaying && audioSource.volume > 0f)
        {
            yield return FadeVolume(audioSource.volume, 0f);
        }

        audioSource.Stop();
        audioSource.clip = nextClip;
        audioSource.loop = shouldLoop;
        audioSource.volume = 0f;
        audioSource.Play();

        yield return FadeVolume(0f, currentTargetVolume);
        fadeCoroutine = null;
    }

    private System.Collections.IEnumerator FadeVolumeOnlyCoroutine(float targetVolume)
    {
        yield return FadeVolume(audioSource.volume, targetVolume);
        fadeCoroutine = null;
    }

    private System.Collections.IEnumerator FadeVolume(float from, float to)
    {
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            audioSource.volume = Mathf.Lerp(from, to, t);
            yield return null;
        }

        audioSource.volume = to;
    }
}
