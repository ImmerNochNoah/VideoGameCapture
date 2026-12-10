using UnityEngine;

namespace VGC
{
    /// <summary>
    /// Global keyboard shortcuts. Ignored while a text field has keyboard focus, so typing a value
    /// never mutes the audio or changes the volume.
    /// </summary>
    public sealed class HotkeyService : MonoBehaviour
    {
        const float VolumeStep = 0.05f;

        VgcApp _app;

        public void Init(VgcApp app) => _app = app;

        public static readonly (string keys, string action)[] Bindings =
        {
            ("Esc", "Open or close settings"),
            ("F11 / F5 / double-click", "Toggle fullscreen"),
            ("F9", "Save screenshot"),
            ("M", "Mute / unmute"),
            ("↑ / ↓ / mouse wheel", "Volume up / down"),
            ("Ctrl + R", "Resync audio"),
            ("F3", "Show performance stats"),
        };

        void Update()
        {
            if (_app == null || _app.View == null) return;
            var view = _app.View;

            if (view.IsTyping)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) view.Blur();
                return;
            }

            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

            if (Input.GetKeyDown(KeyCode.Escape)) view.ToggleSettings();

            if (Input.GetKeyDown(KeyCode.F11) || Input.GetKeyDown(KeyCode.F5)) _app.Display.ToggleFullscreen();
            if (Input.GetKeyDown(KeyCode.F9)) _app.Screenshots.Take();
            if (Input.GetKeyDown(KeyCode.F3)) view.ToggleStats();
            if (Input.GetKeyDown(KeyCode.M)) _app.Audio.ToggleMute();
            if (ctrl && Input.GetKeyDown(KeyCode.R))
            {
                _app.Audio.Restart();
                _app.ShowToast("Audio resynced.");
            }

            float step = 0f;
            // With the drawer open, arrow keys belong to the focused setting (slider, dropdown).
            if (!view.IsSettingsOpen)
            {
                if (Input.GetKeyDown(KeyCode.UpArrow)) step += VolumeStep;
                if (Input.GetKeyDown(KeyCode.DownArrow)) step -= VolumeStep;
            }
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f && !view.IsPointerOverPanel) step += Mathf.Sign(wheel) * VolumeStep;

            if (step != 0f)
            {
                var s = _app.Settings.Data;
                float current = s.muted ? 0f : s.volume;
                // Round to the step grid so repeated presses never accumulate float error.
                float next = Mathf.Clamp01(Mathf.Round((current + step) / VolumeStep) * VolumeStep);
                _app.Audio.SetVolume(next);
                view.ShowVolumeOsd();
            }
        }
    }
}
