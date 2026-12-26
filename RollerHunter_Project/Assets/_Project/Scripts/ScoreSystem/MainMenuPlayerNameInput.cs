using TMPro;
using UnityEngine;

public class MainMenuPlayerNameInput : MonoBehaviour
{
    [SerializeField] private TMP_InputField nameInput;

    private void Awake()
    {
        ResolveInput();

        if (nameInput != null)
        {
            nameInput.characterLimit = PlayerProfileStore.MaxPlayerNameLength;
            nameInput.text = string.Empty;
            nameInput.onEndEdit.AddListener(SaveName);
        }
    }

    private void OnDestroy()
    {
        if (nameInput != null)
        {
            nameInput.onEndEdit.RemoveListener(SaveName);
        }
    }

    public void SaveCurrentName()
    {
        SaveName(nameInput != null ? nameInput.text : string.Empty);
    }

    private void SaveName(string playerName)
    {
        PlayerProfileStore.SavePlayerName(playerName);
    }

    private void ResolveInput()
    {
        if (nameInput != null)
            return;

        nameInput = GetComponent<TMP_InputField>() ??
            GetComponentInChildren<TMP_InputField>(true) ??
            FindFirstObjectByType<TMP_InputField>(FindObjectsInactive.Include);

        if (nameInput != null)
        {
            nameInput.characterLimit = PlayerProfileStore.MaxPlayerNameLength;
        }
    }
}
