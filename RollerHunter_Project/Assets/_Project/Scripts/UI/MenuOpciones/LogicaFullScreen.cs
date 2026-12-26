using UnityEngine;
using UnityEngine.UI;

public class LogicaFullScreen : MonoBehaviour
{
    public Toggle toggle;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        ResolveReferences();

        if (toggle != null)
        {
            toggle.onValueChanged.RemoveListener(ActivarPantallaCompleta);
            toggle.onValueChanged.AddListener(ActivarPantallaCompleta);
            toggle.SetIsOnWithoutNotify(Screen.fullScreen);
        }
    }

    private void OnDisable()
    {
        if (toggle != null)
        {
            toggle.onValueChanged.RemoveListener(ActivarPantallaCompleta);
        }
    }

    private void Start()
    {
        if (toggle != null)
        {
            toggle.SetIsOnWithoutNotify(Screen.fullScreen);
        }
    }

    public void ActivarPantallaCompleta(bool pantallaCompleta)
    {
        Screen.fullScreen = pantallaCompleta;
    }

    private void ResolveReferences()
    {
        if (toggle == null)
        {
            toggle = GetComponent<Toggle>() ??
                GetComponentInChildren<Toggle>(true) ??
                GetComponentInParent<Toggle>();
        }
    }
}
