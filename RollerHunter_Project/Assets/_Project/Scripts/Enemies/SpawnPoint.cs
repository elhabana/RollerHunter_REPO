using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;

    public AudioSource AudioSource => audioSource;

    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }
}
