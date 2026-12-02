using UnityEngine;

public class CloseButton : MonoBehaviour
{
    public VideoGameCaptureController videoGameCaptureController;
    public OpenCaptureCardSettingsButton openCaptureCardSettingsButton;

    public void clickCloseButton()
    {
        if (videoGameCaptureController != null)
        {
            videoGameCaptureController.openSettingsMenu();
        }

        if (openCaptureCardSettingsButton != null)
        {
            openCaptureCardSettingsButton.CloseIfOpen();
        }
    }
}
