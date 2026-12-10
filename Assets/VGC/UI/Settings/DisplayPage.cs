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
            Group(p, "PERFORMANCE", true);
            VgcDropdown.Create(p, "Presentation", new List<string> { "Low latency (recommended)", "Smooth (V-Sync)" },
                S.presentationMode, i => App.Display.SetPresentationMode((PresentationMode)i));
            Hint(p, "Low latency shows each frame the moment it arrives. Use Smooth if you see tearing.");

            Group(p, "WINDOW");
            _fullscreen = new VgcToggle("Fullscreen") { value = Screen.fullScreen };
            _fullscreen.RegisterValueChangedCallback(e => App.Display.ApplyFullscreen(e.newValue));
            p.Add(_fullscreen);

            VgcSlider.Create(p, "Hide controls after (s)", 1f, 10f, S.autoHideSeconds, 2.5f, "0.0", v =>
            {
                S.autoHideSeconds = v;
                Save();
            });

            _stats = new VgcToggle("Show performance stats (F3)") { value = S.showStats };
            _stats.RegisterValueChangedCallback(e =>
            {
                S.showStats = e.newValue;
                Save();
                StatsToggled?.Invoke(e.newValue);
            });
            p.Add(_stats);

            Group(p, "SCREENSHOTS");
            Hint(p, "Screenshots are saved at the capture's full resolution, without any menus.");
            TextButton(Row(p), "Open screenshots folder", () => VgcApp.OpenFolder(App.Screenshots.Folder));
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
