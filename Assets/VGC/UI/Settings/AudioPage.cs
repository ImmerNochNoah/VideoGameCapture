using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// Audio devices, level, and the two latency controls.
    ///
    /// Latency and buffer size restart the audio path, so dragging either slider is
    /// debounced here rather than applied on every value the drag produces.
    /// </summary>
    public sealed class AudioPage : SettingsPage
    {
        /// <summary>Latency applies almost at once; the buffer costs more to rebuild.</summary>
        const float LatencyDelay = 0.25f;
        const float BufferDelay = 0.4f;

        VgcDropdown _input, _output;
        VgcSlider _volume;
        Label _info;

        float _pendingLatency = -1f, _pendingLatencyAt;
        float _pendingBuffer = -1f, _pendingBufferAt;

        protected override void Build(VisualElement p)
        {
            Group(p, "DEVICES", true);
            _input = VgcDropdown.Create(p, "Input (your capture card's audio)", new List<string>(), 0, i =>
            {
                if (i == 0) App.Audio.SelectInput(null);
                else if (i - 1 < App.Audio.Inputs.Count) App.Audio.SelectInput(App.Audio.Inputs[i - 1]);
            });
            _output = VgcDropdown.Create(p, "Output", new List<string>(), 0, i =>
                App.Audio.SelectOutput(i <= 0 || i - 1 >= App.Audio.Outputs.Count ? (AudioDevice?)null : App.Audio.Outputs[i - 1]));
            _info = Hint(p, "");

            Group(p, "LEVEL");
            _volume = VgcSlider.Create(p, "Volume %", 0f, 100f, App.Audio.EffectiveVolume * 100f, 100f, "0",
                v => App.Audio.SetVolume(v / 100f));

            Group(p, "LATENCY");
            VgcSlider.Create(p, "Audio delay (ms)", AudioPassthrough.MinLatencyMs, AudioPassthrough.MaxLatencyMs,
                S.latencyMs, 60f, "0", v =>
                {
                    _pendingLatency = v;
                    _pendingLatencyAt = Time.unscaledTime;
                });
            Hint(p, "Lower = less delay, but too low can crackle. 40–80 ms works for most cards. Changes apply instantly.");
            VgcSlider.Create(p, "Ring buffer (s)", 0.5f, 5f, S.bufferSeconds, 1f, "0.0", v =>
            {
                _pendingBuffer = v;
                _pendingBufferAt = Time.unscaledTime;
            });

            TextButton(Row(p), "Resync audio now", () =>
            {
                App.Audio.Restart();
                App.ShowToast("Audio resynced.");
            });

            Group(p, "ADVANCED");
            var autoRestart = new VgcToggle("Restart audio periodically") { value = S.autoRestartAudio };
            autoRestart.RegisterValueChangedCallback(e => App.Audio.SetAutoRestart(e.newValue, S.autoRestartMinutes));
            p.Add(autoRestart);
            VgcSlider.Create(p, "Every (minutes)", 1f, 120f, S.autoRestartMinutes, 30f, "0",
                v => App.Audio.SetAutoRestart(S.autoRestartAudio, v));
            Hint(p, "Only needed for devices whose clock drifts badly. Drift is corrected continuously anyway.");
        }

        /// <summary>Applies a debounced slider once the user has stopped moving it.</summary>
        public override void Tick(float now)
        {
            if (_pendingLatency >= 0 && now - _pendingLatencyAt > LatencyDelay)
            {
                App.Audio.SetLatencyMs(_pendingLatency);
                _pendingLatency = -1f;
            }
            if (_pendingBuffer >= 0 && now - _pendingBufferAt > BufferDelay)
            {
                App.Audio.SetBufferSeconds(_pendingBuffer);
                _pendingBuffer = -1f;
            }
        }

        /// <summary>Follows the volume when it is changed from the dock or a hotkey.</summary>
        public void SetVolume(float level01) => _volume?.SetValueWithoutNotify(level01 * 100f);

        public void RefreshDevices()
        {
            var au = App.Audio;

            var inputs = new List<string> { "None" };
            foreach (var d in au.Inputs) inputs.Add(d.Name);
            int inIdx = au.SelectedInputPosition + 1;
            // As on the Video page, a saved device that has gone stays selected rather than
            // the setting silently moving to another one.
            if (inIdx == 0 && !string.IsNullOrEmpty(S.audioInput))
            {
                inputs.Add(S.audioInput + " (disconnected)");
                inIdx = inputs.Count - 1;
            }
            _input.SetChoices(inputs, inIdx);

            var outputs = new List<string> { "System default" };
            foreach (var d in au.Outputs) outputs.Add(d.Name);
            _output.SetChoices(outputs, au.SelectedOutputPosition + 1);
        }

        public override void Refresh()
        {
            if (_info == null) return;
            var au = App.Audio;
            switch (au.State)
            {
                case AudioState.Running:
                    SetHint(_info, $"Playing · {au.BufferedMs:0} ms behind the input", "ok");
                    break;
                case AudioState.Starting: SetHint(_info, au.StatusDetail, ""); break;
                case AudioState.Error: SetHint(_info, au.StatusDetail, "err"); break;
                case AudioState.NoDevice: SetHint(_info, au.StatusDetail, "warn"); break;
                default:
                    SetHint(_info, string.IsNullOrEmpty(au.StatusDetail) ? "Audio is off." : au.StatusDetail, "");
                    break;
            }
        }
    }
}
