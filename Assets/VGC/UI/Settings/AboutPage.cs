using UnityEngine;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// Version, the update check, links and the settings folder.
    ///
    /// The update check is the only network request VideoGameCapture makes, and it is the
    /// user's to start or switch off: nothing here contacts GitHub on its own.
    /// </summary>
    public sealed class AboutPage : SettingsPage
    {
        Label _updateInfo;

        protected override void Build(VisualElement p)
        {
            Group(p, "VIDEOGAMECAPTURE", true);
            Hint(p, $"Version {Application.version} · Unity {Application.unityVersion} · {SystemInfo.graphicsDeviceType}");

            Group(p, "UPDATES");
            var auto = new VgcToggle("Check for updates on start") { value = S.checkForUpdates };
            auto.RegisterValueChangedCallback(e =>
            {
                S.checkForUpdates = e.newValue;
                Save();
            });
            p.Add(auto);

            TextButton(Row(p), "Check now", () =>
            {
                SetHint(_updateInfo, "Checking…", "");
                App.Updates.CheckNow();
            });
            _updateInfo = Hint(p, "");

            Group(p, "LINKS");
            var links = Row(p);
            TextButton(links, "GitHub", () => Application.OpenURL(VgcApp.GitHubUrl));
            TextButton(links, "itch.io", () => Application.OpenURL(VgcApp.ItchUrl));

            Group(p, "FILES");
            TextButton(Row(p), "Open settings folder", () => VgcApp.OpenFolder(App.Settings.Folder));

            Hint(p, "Free software under GPLv3. Audio by FMOD Studio (Firelight Technologies).");
        }

        /// <summary>Reports the result of a check the user started.</summary>
        public void SetUpdateMessage(string message) =>
            SetHint(_updateInfo, message, string.IsNullOrEmpty(message) ? "" : "ok");
    }
}
