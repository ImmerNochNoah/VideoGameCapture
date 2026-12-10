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
            var about = Group(p, "VIDEOGAMECAPTURE");
            Setting(about, "Version").Add(Value(Application.version));
            Setting(about, "Built with").Add(Value("Unity " + Application.unityVersion));
            Setting(about, "Graphics").Add(Value(SystemInfo.graphicsDeviceType.ToString()));

            var updates = Group(p, "UPDATES");
            var auto = new VgcToggle(null) { value = S.checkForUpdates };
            auto.RegisterValueChangedCallback(e =>
            {
                S.checkForUpdates = e.newValue;
                Save();
            });
            Setting(updates, "Check for updates on start",
                "Asks GitHub for the latest release. The only network request this app makes.").Add(auto);

            var check = new Button(() =>
            {
                SetHint(_updateInfo, "Checking…", "");
                App.Updates.CheckNow();
            })
            { text = "Check now" };
            check.AddToClassList("btn");
            Setting(updates, "Check manually").Add(check);
            _updateInfo = Hint(p, "");

            var links = Group(p, "LINKS");
            Setting(links, "Source and releases").Add(Link("GitHub", VgcApp.GitHubUrl));
            Setting(links, "Store page").Add(Link("itch.io", VgcApp.ItchUrl));

            var files = Group(p, "FILES");
            var settings = new Button(() => VgcApp.OpenFolder(App.Settings.Folder)) { text = "Open folder" };
            settings.AddToClassList("btn");
            Setting(files, "Settings and log", "Delete settings.json here to see the first-run screen again.").Add(settings);

            Hint(p, "Free software under GPLv3. Audio by FMOD Studio (Firelight Technologies).");
        }

        /// <summary>A row that reports rather than sets, such as the version.</summary>
        static Label Value(string text)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.AddToClassList("vgc-row__value");
            return l;
        }

        static Button Link(string text, string url)
        {
            var b = new Button(() => Application.OpenURL(url)) { text = text };
            b.AddToClassList("btn");
            return b;
        }

        /// <summary>Reports the result of a check the user started.</summary>
        public void SetUpdateMessage(string message) =>
            SetHint(_updateInfo, message, string.IsNullOrEmpty(message) ? "" : "ok");
    }
}
