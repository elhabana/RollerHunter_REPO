using UnityEngine;

public partial class CameraController
{
    private void UpdateMouseCapture()
    {
        if (MainMenuOptions.WasEscapeHandledThisFrame)
            return;

        if (!isMouseCaptured || Cursor.lockState != CursorLockMode.Locked || Cursor.visible)
        {
            CaptureMouse();
        }
    }

    private void CaptureMouse()
    {
        isMouseCaptured = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void CaptureMouseForGameplay()
    {
        CaptureMouse();
    }

    private void HideMouse()
    {
        isMouseCaptured = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
    }

    private bool IsLoadingScreenVisible()
    {
        return UILoading.IsAnyVisible;
    }
}
