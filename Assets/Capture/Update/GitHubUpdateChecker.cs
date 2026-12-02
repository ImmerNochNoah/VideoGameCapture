using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class GitHubRelease
{
    public string tag_name;
}

public class GitHubUpdateChecker : MonoBehaviour
{
    public VideoGameCaptureController videoGameCaptureController;

    private readonly string currentVersion = "0.0.15";
    public string githubUser = "ImmerNochNoah";
    public string repoName = "VideoGameCapture";

    public string latestVersion;
    public GameObject updateBox;

    public IEnumerator CheckForUpdates()
    {
        yield return new WaitForSecondsRealtime(1f);

        if (videoGameCaptureController == null ||
            videoGameCaptureController.saveSystem == null ||
            !videoGameCaptureController.saveSystem.getSetting().checkForUpdates)
        {
            Debug.Log("[VGC Update] Automatic update check is disabled.");
            yield break;
        }

        string url = $"https://api.github.com/repos/{githubUser}/{repoName}/releases/latest";
        using (UnityWebRequest webRequest = UnityWebRequest.Get(url))
        {
            webRequest.timeout = 10;
            webRequest.SetRequestHeader("User-Agent", "Unity-Update-Checker");

            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                GitHubRelease latestRelease = JsonUtility.FromJson<GitHubRelease>(webRequest.downloadHandler.text);
                if (latestRelease != null && !string.IsNullOrEmpty(latestRelease.tag_name))
                {
                    latestVersion = SanitizeVersionString(latestRelease.tag_name);

                    if (IsNewer(latestVersion, currentVersion))
                    {
                        Debug.Log($"[VGC Update] Update available! Current: {currentVersion}, Latest: {latestVersion}");
                        showUpdateBox(true);
                    }
                    else
                    {
                        Debug.Log($"[VGC Update] Up to date ({currentVersion}).");
                    }
                }
            }
            else
            {
                Debug.LogWarning("[VGC Update] Could not check for updates: " + webRequest.error);
            }
        }
    }

    private static string SanitizeVersionString(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "0.0.0";
        string cleaned = raw.Trim().TrimStart('v', 'V');
        int dashIndex = cleaned.IndexOf('-');
        if (dashIndex > 0)
        {
            cleaned = cleaned.Substring(0, dashIndex);
        }
        return cleaned;
    }

    public string getCurrentVersion()
    {
        return currentVersion;
    }

    public void showUpdateBox(bool show)
    {
        if (updateBox != null)
        {
            updateBox.SetActive(show);
        }
    }

    private static bool IsNewer(string latest, string current)
    {
        if (Version.TryParse(SanitizeVersionString(latest), out Version vLatest) &&
            Version.TryParse(SanitizeVersionString(current), out Version vCurrent))
        {
            return vLatest > vCurrent;
        }
        return false;
    }
}
