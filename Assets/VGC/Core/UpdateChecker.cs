using System;
using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace VGC
{
    /// <summary>
    /// Checks GitHub for a newer release in the background. Version tags are parsed leniently
    /// ("v0.1.0", "Linux v0.0.10", "0.2-beta" all work) and failures are silent.
    /// </summary>
    public sealed class UpdateChecker : MonoBehaviour
    {
        [Serializable]
        class GitHubRelease
        {
            public string tag_name;
            public string html_url;
        }

        static readonly Regex VersionPattern = new Regex(@"(\d+)\.(\d+)(?:\.(\d+))?", RegexOptions.Compiled);

        public string LatestVersion { get; private set; }
        public string ReleaseUrl { get; private set; }
        public bool IsChecking { get; private set; }

        /// <summary>Raised when a newer version than the running one is found.</summary>
        public event Action UpdateAvailable;
        /// <summary>Raised after a manual check that found nothing new (or failed).</summary>
        public event Action<string> ManualCheckFinished;

        VgcApp _app;

        public void Init(VgcApp app)
        {
            _app = app;
            if (app.Settings.Data.checkForUpdates)
                StartCoroutine(Check(false, 3f));
        }

        public void CheckNow()
        {
            if (!IsChecking) StartCoroutine(Check(true, 0f));
        }

        public void SkipLatest()
        {
            _app.Settings.Data.skippedVersion = LatestVersion ?? "";
            _app.Settings.MarkDirty();
        }

        IEnumerator Check(bool manual, float delay)
        {
            IsChecking = true;
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);

            string url = $"https://api.github.com/repos/{VgcApp.RepoOwner}/{VgcApp.RepoName}/releases/latest";
            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = 10;
                req.SetRequestHeader("User-Agent", "VideoGameCapture-UpdateCheck");
                req.SetRequestHeader("Accept", "application/vnd.github+json");
                yield return req.SendWebRequest();
                IsChecking = false;

                if (req.result != UnityWebRequest.Result.Success)
                {
                    if (manual) ManualCheckFinished?.Invoke("Couldn't reach GitHub. Try again later.");
                    yield break;
                }

                GitHubRelease release = null;
                try { release = JsonUtility.FromJson<GitHubRelease>(req.downloadHandler.text); }
                catch { /* malformed response */ }

                if (release == null || !TryParse(release.tag_name, out var latest) || !TryParse(Application.version, out var current))
                {
                    if (manual) ManualCheckFinished?.Invoke("Couldn't read the latest release info.");
                    yield break;
                }

                LatestVersion = latest.ToString();
                ReleaseUrl = string.IsNullOrEmpty(release.html_url) ? VgcApp.GitHubUrl + "/releases" : release.html_url;

                bool newer = latest > current;
                bool skipped = !manual && _app.Settings.Data.skippedVersion == LatestVersion;
                if (newer && !skipped) UpdateAvailable?.Invoke();
                else if (manual) ManualCheckFinished?.Invoke(newer ? "" : $"You're up to date (v{current}).");
            }
        }

        public static bool TryParse(string text, out Version version)
        {
            version = null;
            if (string.IsNullOrEmpty(text)) return false;
            var m = VersionPattern.Match(text);
            if (!m.Success) return false;
            int major = int.Parse(m.Groups[1].Value);
            int minor = int.Parse(m.Groups[2].Value);
            int patch = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0;
            version = new Version(major, minor, patch);
            return true;
        }
    }
}
