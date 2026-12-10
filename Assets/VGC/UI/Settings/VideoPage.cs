using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// Capture device, the format asked of it, and how the picture is fitted to the window.
    /// </summary>
    public sealed class VideoPage : SettingsPage
    {
        /// <summary>
        /// Offered formats, largest first. The card picks the closest mode it supports, so
        /// this is a request rather than a guarantee; the hint under the card reports what
        /// actually arrived.
        /// </summary>
        static readonly (int w, int h)[] Resolutions =
        {
            (3840, 2160), (2560, 1440), (1920, 1080), (1600, 900), (1280, 720),
            (1024, 768), (720, 576), (720, 480), (640, 480),
        };

        static readonly int[] FpsChoices = { 240, 144, 120, 60, 50, 30, 25, 24 };

        VgcDropdown _device, _resolution, _fps;
        Label _info;

        protected override void Build(VisualElement p)
        {
            var device = Group(p, "CAPTURE DEVICE");
            _device = VgcDropdown.Create(Setting(device, "Device", "The card or camera the picture comes from."),
                null, new List<string>(), 0, i =>
                {
                    if (i == 0) App.Capture.SelectDevice("");
                    else if (i - 1 < App.Capture.DeviceNames.Length) App.Capture.SelectDevice(App.Capture.DeviceNames[i - 1]);
                    // else: the "(disconnected)" placeholder, keep waiting for that device
                });
            _info = Hint(p, "");

            var format = Group(p, "FORMAT");
            _resolution = VgcDropdown.Create(Setting(format, "Resolution"), null, new List<string>(), 0, i =>
            {
                if (i < Resolutions.Length) App.Capture.SetFormat(Resolutions[i].w, Resolutions[i].h);
            });

            var fpsLabels = new List<string>();
            int fpsIndex = 3;
            for (int i = 0; i < FpsChoices.Length; i++)
            {
                fpsLabels.Add(FpsChoices[i] + " fps");
                if (FpsChoices[i] == S.captureFps) fpsIndex = i;
            }
            _fps = VgcDropdown.Create(Setting(format, "Frame rate"), null, fpsLabels, fpsIndex,
                i => App.Capture.SetFps(FpsChoices[i]));
            Hint(p, "The card picks the closest format it supports; the line under Capture device shows what it actually delivers.");
            RefreshResolutionChoices();

            var scaling = Group(p, "SCALING");
            VgcDropdown.Create(Setting(scaling, "Aspect ratio"), null,
                new List<string> { "Auto (from source)", "16:9", "4:3" }, S.aspectMode, i =>
                {
                    S.aspectMode = i;
                    Save();
                });
            VgcDropdown.Create(Setting(scaling, "Scaling", "How the picture fills a window of a different shape."), null,
                new List<string> { "Fit (letterbox)", "Fill (crop)", "Stretch", "Integer (pixel-perfect)" }, S.scaleMode, i =>
                {
                    S.scaleMode = i;
                    Save();
                });
            VgcDropdown.Create(Setting(scaling, "Filtering", "Sharp keeps the pixels of a retro console crisp."), null,
                new List<string> { "Smooth (bilinear)", "Sharp (nearest, for retro)" }, S.filterMode, i =>
                {
                    S.filterMode = i;
                    Save();
                });
        }

        void RefreshResolutionChoices()
        {
            var labels = new List<string>();
            int index = -1;
            for (int i = 0; i < Resolutions.Length; i++)
            {
                labels.Add($"{Resolutions[i].w} × {Resolutions[i].h}");
                if (Resolutions[i].w == S.captureWidth && Resolutions[i].h == S.captureHeight) index = i;
            }
            // A card asked for a mode that is not on the list keeps it rather than being
            // silently snapped to one that is.
            if (index < 0)
            {
                labels.Add($"{S.captureWidth} × {S.captureHeight} (custom)");
                index = labels.Count - 1;
            }
            _resolution.SetChoices(labels, index);
        }

        /// <summary>Rebuilds the device list after a card is plugged in or pulled out.</summary>
        public void RefreshDevices()
        {
            var names = new List<string> { "None" };
            names.AddRange(App.Capture.DeviceNames);

            // A device that is saved but gone stays selectable, so unplugging a card does not
            // quietly reassign the setting to whatever is first in the list.
            string current = S.captureDevice;
            int idx = Array.IndexOf(App.Capture.DeviceNames, current) + 1;
            if (idx == 0 && !string.IsNullOrEmpty(current))
            {
                names.Add(current + " (disconnected)");
                idx = names.Count - 1;
            }
            _device.SetChoices(names, idx);
        }

        public override void Refresh()
        {
            if (_info == null) return;
            var cap = App.Capture;
            switch (cap.State)
            {
                case CaptureState.Live:
                    SetHint(_info, $"Live · receiving {cap.Width}×{cap.Height} at {cap.MeasuredFps:0.0} fps " +
                                   $"(requested {S.captureWidth}×{S.captureHeight} @ {S.captureFps})", "ok");
                    break;
                case CaptureState.Idle: SetHint(_info, "No device selected.", ""); break;
                case CaptureState.Opening: SetHint(_info, "Connecting…", ""); break;
                case CaptureState.Error: SetHint(_info, cap.StatusDetail, "err"); break;
                default: SetHint(_info, cap.StatusDetail, "warn"); break;
            }
        }
    }
}
