using System;
using System.Collections.Generic;
using FMOD;
using FMODUnity;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace VGC
{
    public enum AudioState { Stopped, NoDevice, Starting, Running, Error }

    public readonly struct AudioDevice
    {
        public readonly int Index;
        public readonly string Name;
        public readonly string Guid;
        public readonly int SampleRate;
        public readonly int Channels;

        public AudioDevice(int index, string name, string guid, int sampleRate, int channels)
        {
            Index = index;
            Name = name;
            Guid = guid;
            SampleRate = sampleRate;
            Channels = channels;
        }
    }

    /// <summary>
    /// Plays the capture card's audio input through the selected output with a small, stable delay.
    ///
    /// The input is recorded into a looping FMOD sound which is played back a fixed number of samples
    /// behind the record cursor. Clock drift between the input and output devices is corrected by
    /// trimming the playback rate a few hundred ppm; only if the gap leaves a safe window do we hard
    /// resync. Everything runs from Update (no coroutines), every FMOD call is checked, and device
    /// lists are polled so unplug/replug recovers on its own.
    /// </summary>
    public sealed class AudioPassthrough : MonoBehaviour
    {
        public const float MinLatencyMs = 10f;
        public const float MaxLatencyMs = 300f;
        const float StartTimeoutSeconds = 3f;
        const float DriftIntervalSeconds = 0.1f;
        const float DevicePollSeconds = 2f;
        const float MaxRateTrim = 0.004f; // ±0.4 %, inaudible

        public AudioState State { get; private set; } = AudioState.Stopped;
        public string StatusDetail { get; private set; } = "";
        public IReadOnlyList<AudioDevice> Inputs => _inputs;
        public IReadOnlyList<AudioDevice> Outputs => _outputs;
        /// <summary>Peak input level 0..1 (pre-volume), smoothed for display.</summary>
        public float Level { get; private set; }
        /// <summary>Current distance between record and play cursors.</summary>
        public float BufferedMs { get; private set; }
        /// <summary>Current playback rate correction in percent.</summary>
        public float RateTrimPercent { get; private set; }
        public int Resyncs { get; private set; }

        public event Action StateChanged;
        public event Action DevicesChanged;
        public event Action VolumeChanged;

        VgcApp _app;
        readonly List<AudioDevice> _inputs = new List<AudioDevice>();
        readonly List<AudioDevice> _outputs = new List<AudioDevice>();
        string _deviceSignature = "";

        int _recordIndex = -1;
        Sound _sound;
        Channel _channel;
        DSP _meterDsp;
        int _sampleRate;
        uint _lengthSamples;
        float _startedAt;
        float _nextDrift;
        float _nextDevicePoll;
        float _nextAutoRestart;
        bool _fmodAvailable = true;

        static FMOD.System Core => RuntimeManager.CoreSystem;

        public void Init(VgcApp app)
        {
            _app = app;
            try
            {
                // The scene is empty, so nothing else carries an FMOD listener. Without one
                // RuntimeManager.Update logs a warning on the first frame, even though every
                // event VGC plays is 2D.
                if (StudioListener.ListenerCount == 0) gameObject.AddComponent<StudioListener>();

                RefreshDevices();
                ApplyOutputDevice(false);
                StartCapture();
            }
            catch (Exception e)
            {
                // Happens when the FMOD integration isn't imported/initialised correctly.
                _fmodAvailable = false;
                SetState(AudioState.Error, "Audio engine (FMOD) failed to start: " + e.Message);
                Debug.LogException(e);
            }
        }

        // ---------------------------------------------------------------- public API

        public void SelectInput(AudioDevice? device)
        {
            var s = _app.Settings.Data;
            s.audioInput = device?.Name ?? "";
            s.audioInputGuid = device?.Guid ?? "";
            _app.Settings.MarkDirty();
            Restart();
        }

        public void SelectOutput(AudioDevice? device)
        {
            var s = _app.Settings.Data;
            s.audioOutput = device?.Name ?? "";
            s.audioOutputGuid = device?.Guid ?? "";
            _app.Settings.MarkDirty();
            ApplyOutputDevice(true);
        }

        public void SetVolume(float volume)
        {
            var s = _app.Settings.Data;
            s.volume = Mathf.Clamp01(volume);
            if (s.volume > 0f) s.muted = false;
            _app.Settings.MarkDirty();
            ApplyVolume();
        }

        public void ToggleMute()
        {
            var s = _app.Settings.Data;
            s.muted = !s.muted;
            if (!s.muted && s.volume <= 0.001f) s.volume = 0.5f;
            _app.Settings.MarkDirty();
            ApplyVolume();
        }

        /// <summary>Applied live: the play cursor is moved to the new distance, no restart needed.</summary>
        public void SetLatencyMs(float ms)
        {
            _app.Settings.Data.latencyMs = Mathf.Clamp(ms, MinLatencyMs, MaxLatencyMs);
            _app.Settings.MarkDirty();
            if (State != AudioState.Running) return;
            if (TargetDelaySamples * 2 + _sampleRate / 20 >= _lengthSamples) Restart(); // buffer too small for new latency
            else HardResync();
        }

        public void SetBufferSeconds(float seconds)
        {
            _app.Settings.Data.bufferSeconds = Mathf.Clamp(seconds, 0.5f, 5f);
            _app.Settings.MarkDirty();
            Restart();
        }

        public void SetAutoRestart(bool enabled, float minutes)
        {
            var s = _app.Settings.Data;
            s.autoRestartAudio = enabled;
            s.autoRestartMinutes = Mathf.Clamp(minutes, 1f, 240f);
            _app.Settings.MarkDirty();
            _nextAutoRestart = Time.unscaledTime + s.autoRestartMinutes * 60f;
        }

        public void Restart()
        {
            if (!_fmodAvailable) return;
            StopCapture();
            StartCapture();
        }

        /// <summary>Plays one of the FMOD Studio UI events (e.g. "SCREENSHOT"). Never throws.</summary>
        public void PlayUiSound(string eventName)
        {
            if (!_fmodAvailable) return;
            try { RuntimeManager.PlayOneShot("event:/" + eventName); }
            catch (Exception e) { Debug.LogWarning($"[VGC] UI sound '{eventName}' unavailable: {e.Message}"); }
        }

        public float EffectiveVolume
        {
            get
            {
                var s = _app.Settings.Data;
                return s.muted ? 0f : s.volume;
            }
        }

        // ---------------------------------------------------------------- lifecycle

        void Update()
        {
            if (_app == null) return;
            if (!_fmodAvailable) return;
            float now = Time.unscaledTime;

            if (now >= _nextDevicePoll)
            {
                _nextDevicePoll = now + DevicePollSeconds;
                PollDevices();
            }

            switch (State)
            {
                case AudioState.Starting:
                    TickStarting(now);
                    break;
                case AudioState.Running:
                    if (now >= _nextDrift)
                    {
                        _nextDrift = now + DriftIntervalSeconds;
                        TickDrift();
                    }
                    if (_app.Settings.Data.autoRestartAudio && now >= _nextAutoRestart)
                        Restart();
                    break;
            }

            UpdateMeter();
        }

        void StartCapture()
        {
            var s = _app.Settings.Data;
            int idx = FindDevice(_inputs, s.audioInputGuid, s.audioInput);
            if (idx < 0)
            {
                if (string.IsNullOrEmpty(s.audioInput))
                    SetState(AudioState.Stopped, "No audio input selected.");
                else
                    SetState(AudioState.NoDevice, $"\"{s.audioInput}\" isn't connected.");
                return;
            }

            var dev = _inputs[idx];
            _recordIndex = dev.Index;
            _sampleRate = dev.SampleRate > 0 ? dev.SampleRate : 48000;
            int channels = Mathf.Max(1, dev.Channels);

            float latencySeconds = s.latencyMs / 1000f;
            float bufferSeconds = Mathf.Max(s.bufferSeconds, latencySeconds * 4f, 0.5f);
            _lengthSamples = (uint)(_sampleRate * bufferSeconds);

            var exinfo = new CREATESOUNDEXINFO
            {
                cbsize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(CREATESOUNDEXINFO)),
                numchannels = channels,
                format = SOUND_FORMAT.PCM16,
                defaultfrequency = _sampleRate,
                length = _lengthSamples * (uint)(sizeof(short) * channels),
            };

            if (!Check(Core.createSound("VGC_Capture", MODE.OPENUSER | MODE.LOOP_NORMAL, ref exinfo, out _sound), "create capture buffer")) { StopCapture(); return; }
            if (!Check(Core.recordStart(_recordIndex, _sound, true), $"start recording from \"{dev.Name}\"")) { StopCapture(); return; }

            _startedAt = Time.unscaledTime;
            SetState(AudioState.Starting, $"Listening to {dev.Name}…");
        }

        void TickStarting(float now)
        {
            Core.getRecordPosition(_recordIndex, out uint recordPos);
            if (recordPos >= TargetDelaySamples)
            {
                BeginPlayback();
                return;
            }
            if (now - _startedAt > StartTimeoutSeconds)
            {
                StopCapture();
                SetState(AudioState.Error, "The audio input isn't delivering any sound. Check that the right input is selected and not in exclusive use by another app.");
            }
        }

        void BeginPlayback()
        {
            if (!Check(Core.playSound(_sound, default(ChannelGroup), true, out _channel), "start playback")) { StopCapture(); return; }

            // Meter the fader's input = the signal before volume/mute, so the meter works while muted.
            if (_channel.getDSP((int)CHANNELCONTROL_DSP_INDEX.FADER, out _meterDsp) == RESULT.OK)
                _meterDsp.setMeteringEnabled(true, false);

            HardResync();
            ApplyVolume();
            _channel.setPaused(false);

            _nextDrift = Time.unscaledTime + DriftIntervalSeconds;
            _nextAutoRestart = Time.unscaledTime + _app.Settings.Data.autoRestartMinutes * 60f;
            Resyncs = 0;
            var s = _app.Settings.Data;
            SetState(AudioState.Running, s.audioInput);
        }

        uint TargetDelaySamples => (uint)(_sampleRate * _app.Settings.Data.latencyMs / 1000f);

        void HardResync()
        {
            if (!_channel.hasHandle()) return;
            Core.getRecordPosition(_recordIndex, out uint recordPos);
            long target = (long)recordPos - TargetDelaySamples;
            if (target < 0) target += _lengthSamples;
            _channel.setPosition((uint)target, TIMEUNIT.PCM);
            _channel.setFrequency(_sampleRate);
            RateTrimPercent = 0f;
        }

        void TickDrift()
        {
            if (Core.isRecording(_recordIndex, out bool recording) != RESULT.OK || !recording)
            {
                string name = _app.Settings.Data.audioInput;
                StopCapture();
                SetState(AudioState.NoDevice, $"\"{name}\" stopped delivering audio. Waiting for it…");
                _app.ShowToast("Audio input lost. VGC will reconnect automatically.", ToastKind.Warning);
                return;
            }

            Core.getRecordPosition(_recordIndex, out uint recordPos);
            _channel.getPosition(out uint playPos, TIMEUNIT.PCM);

            long distance = (long)recordPos - playPos;
            if (distance < 0) distance += _lengthSamples;
            BufferedMs = distance * 1000f / _sampleRate;

            float target = TargetDelaySamples;
            float minSafe = Mathf.Max(_sampleRate * 0.003f, target * 0.25f);
            float maxSafe = target * 2.5f + _sampleRate * 0.03f;

            if (distance < minSafe || distance > maxSafe)
            {
                Resyncs++;
                HardResync();
                return;
            }

            // Proportional rate trim: ahead of target -> play slightly faster, behind -> slower.
            float error = (distance - target) / Mathf.Max(target, 1f);
            float trim = Mathf.Clamp(error * 0.01f, -MaxRateTrim, MaxRateTrim);
            if (Mathf.Abs(error) < 0.1f) trim = 0f; // dead band avoids constant pitch wobble
            _channel.setFrequency(_sampleRate * (1f + trim));
            RateTrimPercent = trim * 100f;
        }

        void UpdateMeter()
        {
            float peak = 0f;
            if (State == AudioState.Running && _meterDsp.hasHandle() &&
                _meterDsp.getMeteringInfo(out DSP_METERING_INFO input, out DSP_METERING_INFO _) == RESULT.OK)
            {
                for (int i = 0; i < input.numchannels && i < input.peaklevel.Length; i++)
                    peak = Mathf.Max(peak, input.peaklevel[i]);
            }
            // Fast attack, slow release.
            Level = peak > Level ? peak : Mathf.MoveTowards(Level, peak, Time.unscaledDeltaTime * 1.5f);
        }

        void StopCapture()
        {
            if (_channel.hasHandle())
            {
                _channel.setVolume(0f);
                _channel.stop();
                _channel.clearHandle();
            }
            _meterDsp.clearHandle();
            if (_recordIndex >= 0)
            {
                Core.recordStop(_recordIndex);
                _recordIndex = -1;
            }
            if (_sound.hasHandle())
            {
                _sound.release();
                _sound.clearHandle();
            }
            BufferedMs = 0f;
            RateTrimPercent = 0f;
            if (State == AudioState.Running || State == AudioState.Starting)
                SetState(AudioState.Stopped, "");
        }

        void ApplyVolume()
        {
            float v = EffectiveVolume;
            // Perceptual curve: slider position -> amplitude.
            if (_channel.hasHandle()) _channel.setVolume(v * v);
            VolumeChanged?.Invoke();
        }

        void ApplyOutputDevice(bool restartIfRunning)
        {
            if (!_fmodAvailable) return;
            var s = _app.Settings.Data;
            int idx = FindDevice(_outputs, s.audioOutputGuid, s.audioOutput);
            int driver = idx >= 0 ? _outputs[idx].Index : 0; // 0 = system default
            Core.getDriver(out int current);
            if (current == driver) return;
            if (Check(Core.setDriver(driver), "switch audio output") && restartIfRunning && State != AudioState.Stopped)
                Restart(); // re-align the delay with the new output clock
        }

        // ---------------------------------------------------------------- devices

        void PollDevices()
        {
            if (!RefreshDevices()) return;

            var s = _app.Settings.Data;
            int wantedPos = FindDevice(_inputs, s.audioInputGuid, s.audioInput);
            bool wantedPresent = wantedPos >= 0;

            if (State == AudioState.NoDevice && wantedPresent)
            {
                _app.ShowToast("Audio input reconnected.", ToastKind.Success);
                StartCapture();
            }
            else if ((State == AudioState.Running || State == AudioState.Starting) && !wantedPresent)
            {
                StopCapture();
                SetState(AudioState.NoDevice, $"\"{s.audioInput}\" was disconnected. Waiting for it…");
                _app.ShowToast("Audio input disconnected.", ToastKind.Warning);
            }
            else if ((State == AudioState.Running || State == AudioState.Starting) && _inputs[wantedPos].Index != _recordIndex)
            {
                // FMOD record ids are list indices: another device shifted the list, so reopen ours.
                Restart();
            }
            ApplyOutputDevice(true);
        }

        /// <summary>Re-enumerates FMOD devices. Returns true when the lists changed.</summary>
        bool RefreshDevices()
        {
            _inputs.Clear();
            _outputs.Clear();
            var sig = new System.Text.StringBuilder(256);

            Core.getRecordNumDrivers(out int numRecord, out int _);
            for (int i = 0; i < numRecord; i++)
            {
                if (Core.getRecordDriverInfo(i, out string name, 256, out Guid guid, out int rate, out SPEAKERMODE _, out int ch, out DRIVER_STATE state) != RESULT.OK)
                    continue;
                if ((state & DRIVER_STATE.CONNECTED) == 0) continue;
                _inputs.Add(new AudioDevice(i, name, guid.ToString(), rate, ch));
                sig.Append('i').Append(guid).Append(';');
            }

            Core.getNumDrivers(out int numOut);
            for (int i = 0; i < numOut; i++)
            {
                if (Core.getDriverInfo(i, out string name, 256, out Guid guid, out int rate, out SPEAKERMODE _, out int ch) != RESULT.OK)
                    continue;
                _outputs.Add(new AudioDevice(i, name, guid.ToString(), rate, ch));
                sig.Append('o').Append(guid).Append(';');
            }

            string signature = sig.ToString();
            if (signature == _deviceSignature) return false;
            _deviceSignature = signature;
            DevicesChanged?.Invoke();
            return true;
        }

        /// <summary>Position in <paramref name="list"/> of the saved device (GUID first, then name), or -1.</summary>
        static int FindDevice(List<AudioDevice> list, string guid, string name)
        {
            if (!string.IsNullOrEmpty(guid))
                for (int i = 0; i < list.Count; i++)
                    if (list[i].Guid == guid) return i;
            if (!string.IsNullOrEmpty(name))
                for (int i = 0; i < list.Count; i++)
                    if (list[i].Name == name) return i;
            return -1;
        }

        public int SelectedInputPosition => FindDevice(_inputs, _app.Settings.Data.audioInputGuid, _app.Settings.Data.audioInput);
        public int SelectedOutputPosition => FindDevice(_outputs, _app.Settings.Data.audioOutputGuid, _app.Settings.Data.audioOutput);

        // ---------------------------------------------------------------- helpers

        bool Check(RESULT result, string what)
        {
            if (result == RESULT.OK) return true;
            SetState(AudioState.Error, $"Couldn't {what}: {Error.String(result)}");
            return false;
        }

        void SetState(AudioState state, string detail)
        {
            if (State == state && StatusDetail == detail) return;
            State = state;
            StatusDetail = detail;
            if (state == AudioState.Error) _app.ShowToast(detail, ToastKind.Error);
            StateChanged?.Invoke();
        }

        void OnDestroy()
        {
            if (_fmodAvailable)
            {
                try { StopCapture(); } catch { /* FMOD may already be shut down */ }
            }
        }
    }
}
