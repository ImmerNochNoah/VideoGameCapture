using System;
using System.IO;
using UnityEngine;

public class ScreenshotManager : MonoBehaviour
{
    public VideoGameCaptureController vgc;
    public string screenshotFolderPath;

    public void checkIfScreenshotFolderExists()
    {
        string baseDir = (vgc != null && !string.IsNullOrEmpty(vgc.applicationPath))
            ? vgc.applicationPath
            : Application.persistentDataPath;

        screenshotFolderPath = Path.Combine(baseDir, "Screenshots");

        try
        {
            if (!Directory.Exists(screenshotFolderPath))
            {
                Directory.CreateDirectory(screenshotFolderPath);
                Debug.Log("[VGC Screenshot] Created screenshot folder: " + screenshotFolderPath);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[VGC Screenshot] Could not create screenshot folder '{screenshotFolderPath}': {ex.Message}");
            screenshotFolderPath = Application.persistentDataPath;
        }
    }

    public void takeScreenshot()
    {
        if (string.IsNullOrEmpty(screenshotFolderPath))
        {
            checkIfScreenshotFolderExists();
        }

        string screenshotName = "vgc-" + DateTime.Now.ToString("MM-dd-HH-mm-ss-yyyy") + ".png";
        string newScreenshotPath = Path.Combine(screenshotFolderPath, screenshotName);
        Debug.Log("[VGC Screenshot] Saving screenshot: " + newScreenshotPath);

        ScreenCapture.CaptureScreenshot(newScreenshotPath, 1);

        if (vgc != null && vgc.audioPureFMOD != null)
        {
            vgc.audioPureFMOD.PlaySoundEffektByName("SCREENSHOT");
        }
    }
}
