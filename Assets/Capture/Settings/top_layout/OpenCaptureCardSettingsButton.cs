using UnityEngine;

public class OpenCaptureCardSettingsButton : MonoBehaviour
{
    public ScreenAnimation screenAnimation;
    public GameObject captureCardSettings;

    public void clickButton()
    {
        if (captureCardSettings == null || screenAnimation == null) return;

        bool show = !captureCardSettings.activeSelf;
        screenAnimation.show(show);
    }

    public bool CloseIfOpen()
    {
        if (captureCardSettings == null || !captureCardSettings.activeSelf)
        {
            return false;
        }

        if (screenAnimation != null)
        {
            screenAnimation.show(false);
        }
        else
        {
            captureCardSettings.SetActive(false);
        }
        return true;
    }
}
