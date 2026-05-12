using UnityEngine;

public class MainMenuOptions : MonoBehaviour
{
    public GameObject optionsMenu;
    public GameObject mainMenu;

    public void OpenOptionsMenu()
    {
        optionsMenu.SetActive(true);
        mainMenu.SetActive(false);
    }

    public void OpenMainMenu()
    {
        optionsMenu.SetActive(false);
        mainMenu.SetActive(true);
    }


}
