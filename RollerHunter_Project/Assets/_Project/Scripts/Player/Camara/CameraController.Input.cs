using UnityEngine;

public partial class CameraController
{
    private void UpdateMouseCapture()
    {
        if (!isMouseCaptured && Input.GetMouseButtonDown(0))
        {
            CaptureMouse();
            return;
        }

        if (isMouseCaptured && Input.GetKeyDown(KeyCode.Escape))
        {
            ReleaseMouseCapture();
        }
    }

    private void CaptureMouse()
    {
        isMouseCaptured = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void ReleaseMouseCapture()
    {
        isMouseCaptured = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void HideMouse()
    {
        isMouseCaptured = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
    }

    private bool IsLoadingScreenVisible()
    {
        if (currentLoadingPanel == null)
        {
            currentLoadingPanel = UILoading.ResolveActiveInstance();
        }

        return currentLoadingPanel != null && currentLoadingPanel.IsVisible;
    }
}
