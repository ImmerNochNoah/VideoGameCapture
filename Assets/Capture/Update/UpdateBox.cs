using TMPro;
using UnityEngine;

public class UpdateBox : MonoBehaviour
{
    public GitHubUpdateChecker gitHubUpdateChecker;
    public TMP_Text versionText;

    public void OnEnable()
    {
        if (gitHubUpdateChecker != null && versionText != null)
        {
            versionText.text = $"{gitHubUpdateChecker.getCurrentVersion()} to {gitHubUpdateChecker.latestVersion}";
        }
        Cursor.visible = true;
    }

    public void onButtonClickClose()
    {
        closeUpdateWindow();
    }

    public void downloadFromGitHub()
    {
        Application.OpenURL("https://github.com/ImmerNochNoah/VideoGameCapture/releases");
    }

    public void downloadFromItchIo()
    {
        Application.OpenURL("https://immernochnoah.itch.io/videogamecapture/devlog");
    }

    public void onButtonClickNeverCheckForUpdates()
    {
        if (gitHubUpdateChecker != null &&
            gitHubUpdateChecker.videoGameCaptureController != null &&
            gitHubUpdateChecker.videoGameCaptureController.saveSystem != null)
        {
            SaveSystem save = gitHubUpdateChecker.videoGameCaptureController.saveSystem;
            vgcSettings vgcSettings = save.getSetting();
            vgcSettings.checkForUpdates = false;
            save.setSetting(vgcSettings);
            save.saveSettingsToJson();
        }

        closeUpdateWindow();
        Debug.Log("[VGC Update] User disabled automatic update checks.");
    }

    public void closeUpdateWindow()
    {
        if (gitHubUpdateChecker != null && gitHubUpdateChecker.updateBox != null)
        {
            gitHubUpdateChecker.updateBox.SetActive(false);
        }
    }
}
