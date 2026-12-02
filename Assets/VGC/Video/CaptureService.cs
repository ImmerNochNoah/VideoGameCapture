using System;
using UnityEngine;

namespace VGC
{
    public enum CaptureState { Idle, DeviceMissing, Opening, Live, NoSignal, Error }

    /// <summary>
    /// Owns the single WebCamTexture used to read the capture card.
    /// - Device/resolution/fps changes in the same frame are coalesced into ONE reopen
    ///   (WebCamTexture only honours requested* values while stopped).
    /// - The previous texture is always stopped and destroyed, so nothing leaks.
    /// - Reports the real negotiated format once the first frame arrives, measures capture fps,
    ///   detects signal loss and device hot-plug.
    /// </summary>
    public sealed class CaptureService : MonoBehaviour
    {
        const float OpenTimeoutSeconds = 6f;
        const float NoSignalAfterSeconds = 2f;
        const float DevicePollSeconds = 2f;

        public CaptureState State { get; private set; } = CaptureState.Idle;
        public string StatusDetail { get; private set; } = "";
        public WebCamTexture Texture { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public float MeasuredFps { get; private set; }
        public string[] DeviceNames { get; private set; } = Array.Empty<string>();
        public string CurrentDevice => _app.Settings.Data.captureDevice;

        public event Action StateChanged;
        public event Action FormatChanged;
        public event Action DevicesChanged;

        VgcApp _app;
        bool _reopenRequested;
        float _openedAt;
        float _lastFrameAt;
        int _framesInWindow;
        float _windowStart;
        float _nextDevicePoll;

        public void Init(VgcApp app)
        {
            _app = app;
            RefreshDevices(false);
            RequestReopen();
        }

        /// <summary>Select a device (empty string = none). Persists the choice.</summary>
        public void SelectDevice(string deviceName)
        {
            _app.Settings.Data.captureDevice = deviceName ?? "";
            if (!string.IsNullOrEmpty(deviceName)) _app.Settings.Data.onboardingDone = true;
            _app.Settings.MarkDirty();
            RequestReopen();
        }

        public void SetFormat(int width, int height)
        {
            var s = _app.Settings.Data;
            if (s.captureWidth == width && s.captureHeight == height) return;
            s.captureWidth = width;
            s.captureHeight = height;
            _app.Settings.MarkDirty();
            RequestReopen();
        }

        public void SetFps(int fps)
        {
            var s = _app.Settings.Data;
            if (s.captureFps == fps) return;
            s.captureFps = fps;
            _app.Settings.MarkDirty();
            RequestReopen();
        }

        /// <summary>Coalesced: the actual reopen happens once, at the start of the next Update.</summary>
        public void RequestReopen() => _reopenRequested = true;

        void Update()
        {
            if (_app == null) return;
            float now = Time.unscaledTime;

            if (now >= _nextDevicePoll)
            {
                _nextDevicePoll = now + DevicePollSeconds;
                RefreshDevices(true);
            }

            if (_reopenRequested)
            {
                _reopenRequested = false;
                Open();
            }

            var tex = Texture;
            if (tex == null) return;

            if (tex.didUpdateThisFrame)
            {
                _lastFrameAt = now;
                _framesInWindow++;

                if (tex.width > 16 && (tex.width != Width || tex.height != Height))
                {
                    Width = tex.width;
                    Height = tex.height;
                    FormatChanged?.Invoke();
                }
                if (State == CaptureState.Opening || State == CaptureState.NoSignal)
                {
                    if (State == CaptureState.NoSignal)
                        _app.ShowToast("Signal is back.", ToastKind.Success);
                    SetState(CaptureState.Live, "");
                }
            }

            if (now - _windowStart >= 1f)
            {
                MeasuredFps = _framesInWindow / (now - _windowStart);
                _framesInWindow = 0;
                _windowStart = now;
            }

            switch (State)
            {
                case CaptureState.Opening when now - _openedAt > OpenTimeoutSeconds:
                    if (!tex.isPlaying)
                        SetState(CaptureState.Error, "Couldn't open the capture device. It may be in use by another app (OBS, Discord, a browser).");
                    else
                        SetState(CaptureState.NoSignal, "Device opened, but no video is arriving. Is the console on and the HDMI cable connected?");
                    break;
                case CaptureState.Live when now - _lastFrameAt > NoSignalAfterSeconds:
                    SetState(CaptureState.NoSignal, "No video signal. Check that the console is on and connected.");
                    break;
            }
        }

        void Open()
        {
            Close();
            var s = _app.Settings.Data;

            if (string.IsNullOrEmpty(s.captureDevice))
            {
                SetState(CaptureState.Idle, "");
                return;
            }
            if (Array.IndexOf(DeviceNames, s.captureDevice) < 0)
            {
                SetState(CaptureState.DeviceMissing, $"\"{s.captureDevice}\" isn't connected. VGC will pick it up as soon as it's plugged in.");
                return;
            }

            Debug.Log($"[VGC] Opening '{s.captureDevice}' at {s.captureWidth}x{s.captureHeight}@{s.captureFps}");
            var tex = new WebCamTexture(s.captureDevice, s.captureWidth, s.captureHeight, s.captureFps)
            {
                filterMode = s.filterMode == (int)VideoFilter.Sharp ? UnityEngine.FilterMode.Point : UnityEngine.FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            Texture = tex;
            Width = Height = 0;
            _openedAt = _lastFrameAt = _windowStart = Time.unscaledTime;
            _framesInWindow = 0;
            MeasuredFps = 0;
            SetState(CaptureState.Opening, "Connecting…");
            tex.Play();
            FormatChanged?.Invoke();
        }

        void Close()
        {
            if (Texture == null) return;
            if (Texture.isPlaying) Texture.Stop();
            Destroy(Texture);
            Texture = null;
            Width = Height = 0;
            MeasuredFps = 0;
            FormatChanged?.Invoke();
        }

        public void ApplyFilterMode()
        {
            if (Texture == null) return;
            Texture.filterMode = _app.Settings.Data.filterMode == (int)VideoFilter.Sharp
                ? UnityEngine.FilterMode.Point
                : UnityEngine.FilterMode.Bilinear;
        }

        void RefreshDevices(bool react)
        {
            var devices = WebCamTexture.devices;
            bool changed = devices.Length != DeviceNames.Length;
            if (!changed)
            {
                for (int i = 0; i < devices.Length; i++)
                    if (devices[i].name != DeviceNames[i]) { changed = true; break; }
            }
            if (!changed) return;

            var names = new string[devices.Length];
            for (int i = 0; i < devices.Length; i++) names[i] = devices[i].name;
            DeviceNames = names;
            DevicesChanged?.Invoke();

            if (!react) return;
            string wanted = _app.Settings.Data.captureDevice;
            if (string.IsNullOrEmpty(wanted)) return;
            bool present = Array.IndexOf(names, wanted) >= 0;

            if (!present && Texture != null)
            {
                Close();
                SetState(CaptureState.DeviceMissing, $"\"{wanted}\" was disconnected. Waiting for it to come back…");
                _app.ShowToast("Capture device disconnected.", ToastKind.Warning);
            }
            else if (present && State == CaptureState.DeviceMissing)
            {
                _app.ShowToast("Capture device reconnected.", ToastKind.Success);
                RequestReopen();
            }
        }

        void SetState(CaptureState state, string detail)
        {
            if (State == state && StatusDetail == detail) return;
            State = state;
            StatusDetail = detail;
            if (state == CaptureState.Error) _app.ShowToast(detail, ToastKind.Error);
            StateChanged?.Invoke();
        }

        void OnDestroy() => Close();
    }
}
