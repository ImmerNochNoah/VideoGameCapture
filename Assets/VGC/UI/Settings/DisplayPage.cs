using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// How frames are presented, the window itself, and where screenshots go.
    /// </summary>
    public sealed class DisplayPage : SettingsPage
    {
        /// <summary>Raised when the stats overlay is switched on or off here, so the HUD follows.</summary>
        public event Action<bool> StatsToggled;

        VgcToggle _fullscreen, _stats;

        protected override void Build(VisualElement p)
        {
            var perf = Group(p, "PERFORMANCE");
            VgcDropdown.Create(
                Setting(perf, "Presentation", "Low latency shows each frame the moment it arrives. Use Smooth if you see tearing."),
                null, new List<string> { "Low latency (recommended)", "Smooth (V-Sync)" },
                S.presentationMode, i => App.Display.SetPresentationMode((PresentationMode)i));

            var window = Group(p, "WINDOW");

            _fullscreen = new VgcToggle(null) { value = Screen.fullScreen };
            _fullscreen.RegisterValueChangedCallback(e => App.Display.ApplyFullscreen(e.newValue));
            Setting(window, "Fullscreen", "F11, F5 or a double-click on the picture.").Add(_fullscreen);

            VgcSlider.Create(
                WideSetting(window, "Hide controls after (s)", "How long the dock and status stay up once you stop moving the mouse."),
                null, 1f, 10f, S.autoHideSeconds, 2.5f, "0.0", v =>
                {
                    S.autoHideSeconds = v;
                    Save();
                });

            VgcSlider.Create(
                WideSetting(window, "Interface scale",
                    "Size of the menus and overlays. This multiplies your display's own scaling, so 1.00 already matches it."),
                null, 0.75f, 2f, S.uiScale, 1f, "0.00", v =>
                {
                    S.uiScale = v;
                    Save();
                    // The panel is constant-pixel-size, so this is the only thing that
                    // resizes the interface; it applies at once, with no restart.
                    App.View.ApplyUiScale();
                });

            _stats = new VgcToggle(null) { value = S.showStats };
            _stats.RegisterValueChangedCallback(e =>
            {
                S.showStats = e.newValue;
                Save();
                StatsToggled?.Invoke(e.newValue);
            });
            Setting(window, "Show performance stats", "Frame times, capture rate and audio drift. F3.").Add(_stats);

            var shots = Group(p, "SCREENSHOTS");
            var open = new Button(() => VgcApp.OpenFolder(App.Screenshots.Folder)) { text = "Open folder" };
            open.AddToClassList("btn");
            Setting(shots, "Saved files", "At the capture's full resolution, without any menus.").Add(open);
        }

        /// <summary>
        /// Fullscreen can also be entered with F11 or a double-click on the video, and the
        /// window manager can drop out of it on its own, so the switch follows the window
        /// rather than the other way round.
        /// </summary>
        public override void Tick(float now)
        {
            if (_fullscreen != null && _fullscreen.value != Screen.fullScreen)
                _fullscreen.SetValueWithoutNotify(Screen.fullScreen);
        }

        /// <summary>Follows the stats overlay when F3 toggles it.</summary>
        public void SetStats(bool on) => _stats?.SetValueWithoutNotify(on);
    }
}
