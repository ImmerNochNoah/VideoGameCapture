using System;
using UnityEngine;

namespace VGC
{
    /// <summary>
    /// Frame pacing, fullscreen/window handling and idle detection (auto-hide of cursor and UI).
    /// </summary>
    public sealed class DisplayService : MonoBehaviour
    {
        public bool IsIdle { get; private set; }
        public float RenderFps { get; private set; }
        public float FrameMs { get; private set; }

        /// <summary>Raised when the user goes idle or becomes active again.</summary>
        public event Action IdleChanged;

        /// <summary>While true (e.g. settings drawer open, pointer over the dock) the app never goes idle.</summary>
        public Func<bool> KeepAwake;

        VgcApp _app;
        Vector3 _lastMouse;
        float _lastActivity;
        int _framesInWindow;
        float _windowStart;
        int _lastW, _lastH;
        bool _lastFullscreen;

        public void Init(VgcApp app)
        {
            _app = app;
            var s = app.Settings.Data;

            // Nothing in VGC benefits from these; they only cost GPU time.
            QualitySettings.antiAliasing = 0;
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            Application.runInBackground = true;

            ApplyPresentationMode();

            if (s.fullscreen != Screen.fullScreen)
                ApplyFullscreen(s.fullscreen);
            else if (!Screen.fullScreen)
                Screen.SetResolution(s.windowWidth, s.windowHeight, FullScreenMode.Windowed);

            _lastMouse = Input.mousePosition;
            _lastActivity = Time.unscaledTime;
            _lastW = Screen.width;
            _lastH = Screen.height;
            _lastFullscreen = Screen.fullScreen;
        }

        public PresentationMode Mode => (PresentationMode)_app.Settings.Data.presentationMode;

        public void SetPresentationMode(PresentationMode mode)
        {
            _app.Settings.Data.presentationMode = (int)mode;
            _app.Settings.MarkDirty();
            ApplyPresentationMode();
        }

        void ApplyPresentationMode()
        {
            if (Mode == PresentationMode.LowLatency)
            {
                // No vsync wait and at most one queued frame: a new capture frame reaches the
                // screen as soon as possible. Rendering is still capped at the monitor's refresh
                // rate so the GPU isn't spinning for nothing.
                QualitySettings.vSyncCount = 0;
                QualitySettings.maxQueuedFrames = 1;
                double hz = Screen.currentResolution.refreshRateRatio.value;
                Application.targetFrameRate = hz > 1 ? Mathf.CeilToInt((float)hz) : 60;
            }
            else
            {
                QualitySettings.vSyncCount = 1;
                QualitySettings.maxQueuedFrames = 2;
                Application.targetFrameRate = -1;
            }
        }

        public void ToggleFullscreen() => ApplyFullscreen(!Screen.fullScreen);

        public void ApplyFullscreen(bool fullscreen)
        {
            var s = _app.Settings.Data;
            if (fullscreen)
            {
                if (!Screen.fullScreen)
                {
                    s.windowWidth = Screen.width;
                    s.windowHeight = Screen.height;
                }
                var native = Screen.currentResolution;
                Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(s.windowWidth, s.windowHeight, FullScreenMode.Windowed);
            }
            s.fullscreen = fullscreen;
            _app.Settings.MarkDirty();
        }

        /// <summary>Counts as user activity (keeps UI and cursor visible).</summary>
        public void Poke()
        {
            _lastActivity = Time.unscaledTime;
            SetIdle(false);
        }

        void Update()
        {
            if (_app == null) return;
            float now = Time.unscaledTime;

            // Render fps
            _framesInWindow++;
            if (now - _windowStart >= 0.5f)
            {
                RenderFps = _framesInWindow / (now - _windowStart);
                FrameMs = RenderFps > 0 ? 1000f / RenderFps : 0;
                _framesInWindow = 0;
                _windowStart = now;
            }

            // Idle detection
            var mouse = Input.mousePosition;
            if ((mouse - _lastMouse).sqrMagnitude > 4f || Input.anyKeyDown || Input.mouseScrollDelta.sqrMagnitude > 0f)
            {
                _lastMouse = mouse;
                _lastActivity = now;
            }
            if (KeepAwake != null && KeepAwake()) _lastActivity = now;
            SetIdle(now - _lastActivity > _app.Settings.Data.autoHideSeconds);

            // Remember the window size when the user resizes the window by hand.
            if (Screen.width != _lastW || Screen.height != _lastH || Screen.fullScreen != _lastFullscreen)
            {
                bool wasFullscreen = _lastFullscreen;
                _lastW = Screen.width;
                _lastH = Screen.height;
                _lastFullscreen = Screen.fullScreen;
                var s = _app.Settings.Data;
                // Skip the transition frame out of fullscreen, where the size is still the display's.
                if (!Screen.fullScreen && !wasFullscreen && (s.windowWidth != _lastW || s.windowHeight != _lastH))
                {
                    s.windowWidth = _lastW;
                    s.windowHeight = _lastH;
                    _app.Settings.MarkDirty();
                }
            }
        }

        void SetIdle(bool idle)
        {
            if (idle == IsIdle) return;
            IsIdle = idle;
            Cursor.visible = !idle;
            IdleChanged?.Invoke();
        }
    }
}
