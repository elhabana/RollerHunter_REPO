using UnityEngine;

public class PlayerJumpFeedback : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private AudioSource audioSource;

    [Header("Audio")]
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] [Range(0f, 1f)] private float jumpVolume = 0.8f;

    private void Awake()
    {
        if (playerMovement == null)
        {
            playerMovement = GetComponent<PlayerMovement>();
        }

        ConfigureAudioSource();
        PreloadJumpClip();
    }

    private void OnEnable()
    {
        if (playerMovement != null)
        {
            playerMovement.Jumped += HandleJumped;
        }
    }

    private void OnDisable()
    {
        if (playerMovement != null)
        {
            playerMovement.Jumped -= HandleJumped;
        }
    }

    private void OnValidate()
    {
        jumpVolume = Mathf.Clamp01(jumpVolume);
    }

    private void HandleJumped()
    {
        if (jumpClip == null || jumpVolume <= 0f)
            return;

        ConfigureAudioSource();

        if (audioSource != null)
        {
            audioSource.PlayOneShot(jumpClip, jumpVolume);
        }
    }

    private void ConfigureAudioSource()
    {
        if (jumpClip == null)
            return;

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 1f;
        audioSource.enabled = true;
    }

    private void PreloadJumpClip()
    {
        if (jumpClip == null || jumpClip.loadType == AudioClipLoadType.Streaming)
            return;

        if (jumpClip.loadState == AudioDataLoadState.Unloaded)
        {
            jumpClip.LoadAudioData();
        }
    }
}
