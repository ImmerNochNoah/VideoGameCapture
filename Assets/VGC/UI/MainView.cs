using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// The whole UI (UI Toolkit). Layout lives in Resources/VGC/UI/Main.uxml, styling in Theme.uss;
    /// the settings pages are built here so every control is bound to its setting in one place.
    /// Nothing here runs per frame except the level meter and a few cheap checks; text is only
    /// rebuilt when the value it shows changes.
    /// </summary>
    public sealed class MainView : MonoBehaviour
    {
        static readonly (int w, int h)[] Resolutions =
        {
            (3840, 2160), (2560, 1440), (1920, 1080), (1600, 900), (1280, 720),
            (1024, 768), (720, 576), (720, 480), (640, 480),
        };
        static readonly int[] FpsChoices = { 240, 144, 120, 60, 50, 30, 25, 24 };
        static readonly (string label, string icon)[] Pages =
        {
            ("Video", "monitor"), ("Picture", "sliders-horizontal"), ("Audio", "volume-2"),
            ("Display", "gauge"), ("Shortcuts", "keyboard"), ("About", "info"),
        };

        VgcApp _app;
        UIDocument _doc;
        VisualElement _root, _hit, _welcome;
        SettingsPanel _settings;
        MessageOverlay _message;
        UpdateBanner _banner;
        ToastHost _toasts;
        Dock _dock;
        StatusPill _statusPill;
        StatsOverlay _statsOverlay;
        VolumeOsd _volumeOsd;
        DropdownField _welcomeVideo, _welcomeAudio;

        // Settings page controls that need refreshing from outside.
        VgcDropdown _videoDevice, _videoResolution, _videoFps, _audioInput, _audioOutput;
        Label _videoInfo, _audioInfo, _updateInfo;
        VgcSlider _brightness, _contrast, _saturation, _audioVolume, _latency, _buffer;
        VgcDropdown _range;
        VgcToggle _fullscreenToggle, _statsToggle;

        float _osdHideAt = -1f;
        float _nextSlowTick;
        string _lastFormatText = "";
        float _pendingLatency = -1f, _pendingLatencyAt;
        float _pendingBuffer = -1f, _pendingBufferAt;

        public bool IsSettingsOpen => _settings.IsOpen;

        // ================================================================ setup

        public void Init(VgcApp app)
        {
            _app = app;
            BuildDocument();
            QueryElements();
            WireStaticControls();
            BuildPages();

            app.Capture.StateChanged += OnCaptureChanged;
            app.Capture.FormatChanged += OnCaptureChanged;
            app.Capture.DevicesChanged += OnVideoDevicesChanged;
            app.Audio.StateChanged += RefreshAudioInfo;
            app.Audio.DevicesChanged += OnAudioDevicesChanged;
            app.Audio.VolumeChanged += RefreshVolume;
            app.Display.IdleChanged += RefreshIdle;
            app.Display.KeepAwake = () => _settings.IsOpen || _dock.PointerOver || !_welcome.ClassListContains("hidden");
            app.Updates.UpdateAvailable += ShowUpdateBanner;
            app.Updates.ManualCheckFinished += msg => SetInfo(_updateInfo, msg, string.IsNullOrEmpty(msg) ? "" : "ok");
            app.ToastRaised += ShowToast;

            var s = app.Settings.Data;
            SetVisible(_welcome, !s.onboardingDone && string.IsNullOrEmpty(s.captureDevice));

            OnVideoDevicesChanged();
            OnAudioDevicesChanged();
            OnCaptureChanged();
            RefreshAudioInfo();
            RefreshVolume();
            SetStatsVisible(s.showStats);
        }

        void BuildDocument()
        {
            var tree = Resources.Load<VisualTreeAsset>("VGC/UI/Main");
            var tokens = Resources.Load<StyleSheet>("VGC/UI/Tokens");
            var theme = Resources.Load<StyleSheet>("VGC/UI/Theme");
            var controls = Resources.Load<StyleSheet>("VGC/UI/Controls");
            var layout = Resources.Load<StyleSheet>("VGC/UI/Layout");
            var settings = Resources.Load<StyleSheet>("VGC/UI/Settings");
            var panel = Resources.Load<PanelSettings>("VGC/UI/VGCPanelSettings");
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.sortingOrder = 10;
            }

            // Desktop apps keep one pixel one pixel. ScaleWithScreenSize against a 1920x1080
            // reference rendered the whole interface at ~0.67x in a 1280x720 window and ~2x on
            // a 4K display, which is why nothing lined up with the video.
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            panel.scale = UiScale();

            var go = new GameObject("VGC UI");
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            _doc = go.AddComponent<UIDocument>();
            _doc.panelSettings = panel;
            _doc.visualTreeAsset = tree;
            go.SetActive(true);

            _root = _doc.rootVisualElement;
            // Attach the sheets to the panel root so dropdown popups (which live outside our
            // tree) are themed too. Tokens must come first: Theme.uss reads its variables.
            var panelRoot = _root.panel?.visualTree;
            var target = panelRoot ?? _root;
            if (tokens != null) target.styleSheets.Add(tokens);
            if (theme != null) target.styleSheets.Add(theme);
            // Controls last: its rules replace the generic Unity control styling Theme.uss
            // still applies to the HUD, which moves to these controls next.
            if (controls != null) target.styleSheets.Add(controls);
            if (layout != null) target.styleSheets.Add(layout);
            if (settings != null) target.styleSheets.Add(settings);
            _root.style.position = Position.Absolute;
            _root.style.left = _root.style.top = _root.style.right = _root.style.bottom = 0;
            _root.pickingMode = PickingMode.Ignore;
        }

        /// <summary>
        /// Scale for the constant-pixel-size panel: the display's DPI step times the user's own
        /// multiplier. DPI is snapped to quarter steps so the interface lands on whole pixels at
        /// the common Windows scalings (100%, 125%, 150%, 200%) instead of between them.
        /// Screen.dpi reports 0 on displays that do not say, which falls back to 1.
        /// </summary>
        float UiScale()
        {
            float dpi = Screen.dpi;
            float dpiStep = dpi > 1f ? Mathf.Clamp(Mathf.Round(dpi / 96f * 4f) / 4f, 1f, 3f) : 1f;
            float user = _app != null ? Mathf.Clamp(_app.Settings.Data.uiScale, 0.75f, 2f) : 1f;
            return dpiStep * user;
        }

        /// <summary>Reapplies the interface scale after the user changes it in Display settings.</summary>
        public void ApplyUiScale()
        {
            if (_doc != null && _doc.panelSettings != null) _doc.panelSettings.scale = UiScale();
        }

        void QueryElements()
        {
            var r = _root.Q("root");
            _root = r ?? _root;
            _hit = _root.Q("hit");

            _welcome = _root.Q("welcome");
            _welcomeVideo = _root.Q<DropdownField>("welcome-video");
            _welcomeAudio = _root.Q<DropdownField>("welcome-audio");

            // The overlays build themselves rather than being looked up by name.
            // "chrome" opts them into the idle fade that Layout.uss drives.
            //
            // UI Toolkit draws siblings in the order they are added, so this order is the
            // stacking order. The HUD goes down first, the settings window over all of it
            // (a full-window one otherwise had the status pill sitting on its title), and
            // toasts last: they report what just happened and have to be readable even
            // while settings is open.
            _message = new MessageOverlay();
            _root.Add(_message);

            _dock = new Dock();
            _root.Add(_dock);

            _statusPill = new StatusPill();
            _statusPill.AddToClassList("chrome");
            _statsOverlay = new StatsOverlay();
            _volumeOsd = new VolumeOsd();
            _root.Add(_statusPill);
            _root.Add(_statsOverlay);
            _root.Add(_volumeOsd);
            SetVisible(_statsOverlay, false);

            _banner = new UpdateBanner();
            _root.Add(_banner);

            _settings = new SettingsPanel();
            _settings.CloseRequested += () => SetSettingsOpen(false);
            _root.Add(_settings);

            _toasts = new ToastHost();
            _root.Add(_toasts);
        }

        void WireStaticControls()
        {
            // Video surface: double-click toggles fullscreen. Closing the settings window
            // is the scrim's job, and the scrim covers this layer whenever it is open.
            _hit.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button == 0 && e.clickCount == 2) _app.Display.ToggleFullscreen();
            });

            // Dock
            _dock.MuteClicked += () => _app.Audio.ToggleMute();
            _dock.VolumeChanged += v => _app.Audio.SetVolume(v);
            _dock.ScreenshotClicked += () => _app.Screenshots.Take();
            _dock.ResyncClicked += () =>
            {
                _app.Audio.Restart();
                _app.ShowToast("Audio resynced.");
            };
            _dock.FullscreenClicked += () => _app.Display.ToggleFullscreen();
            _dock.SettingsClicked += ToggleSettings;

            // Welcome
            _root.Q<Button>("welcome-start").clicked += () =>
            {
                int v = _welcomeVideo.index;
                if (v > 0) _app.Capture.SelectDevice(_app.Capture.DeviceNames[v - 1]);
                int a = _welcomeAudio.index;
                if (a > 0 && a - 1 < _app.Audio.Inputs.Count) _app.Audio.SelectInput(_app.Audio.Inputs[a - 1]);
                _app.Settings.Data.onboardingDone = true;
                _app.Settings.MarkDirty();
                SetVisible(_welcome, false);
                OnCaptureChanged();
            };

            // Update banner
            _banner.ViewClicked += () => Application.OpenURL(_app.Updates.ReleaseUrl ?? VgcApp.GitHubUrl);
            _banner.SkipClicked += () =>
            {
                _app.Updates.SkipLatest();
                _banner.Hide();
            };
            _banner.CloseClicked += _banner.Hide;
        }

        // ================================================================ public API (hotkeys)

        public void ToggleSettings() => SetSettingsOpen(!_settings.IsOpen);

        public void OpenSettings(int page)
        {
            _settings.Select(page);
            SetSettingsOpen(true);
        }

        public void ToggleStats()
        {
            _app.Settings.Data.showStats = !_app.Settings.Data.showStats;
            _app.Settings.MarkDirty();
            SetStatsVisible(_app.Settings.Data.showStats);
        }

        public void ShowVolumeOsd()
        {
            RefreshVolume();
            _volumeOsd.SetVisible(true);
            _osdHideAt = Time.unscaledTime + 1.2f;
        }

        /// <summary>True while a text input has keyboard focus.</summary>
        public bool IsTyping
        {
            get
            {
                for (var e = FocusedElement; e != null; e = e.parent)
                    if (e.ClassListContains(TextField.ussClassName) || e.ClassListContains("unity-base-text-field"))
                        return true;
                return false;
            }
        }

        /// <summary>True while any control (slider, dropdown, button) has keyboard focus.</summary>
        public bool HasFocusedControl => FocusedElement != null;

        public bool IsPointerOverPanel
        {
            get
            {
                var panel = _root.panel;
                if (panel == null) return false;
                var screen = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
                var picked = panel.Pick(RuntimePanelUtils.ScreenToPanel(panel, screen));
                return picked != null && picked != _hit && picked != _root && picked != _doc.rootVisualElement;
            }
        }

        public void Blur() => FocusedElement?.Blur();

        VisualElement FocusedElement => _root.panel?.focusController?.focusedElement as VisualElement;

        // ================================================================ per-frame

        void Update()
        {
            if (_app == null || _dock == null) return;
            float now = Time.unscaledTime;

            // Level meter. Meter skips the write when nothing visible changed.
            _dock.SetLevel(_app.Audio.Level);

            if (_osdHideAt > 0 && now >= _osdHideAt)
            {
                _osdHideAt = -1f;
                _volumeOsd.SetVisible(false);
            }

            // Debounced audio changes: dragging a slider shouldn't resync audio 60 times a second.
            if (_pendingLatency >= 0 && now - _pendingLatencyAt > 0.25f)
            {
                _app.Audio.SetLatencyMs(_pendingLatency);
                _pendingLatency = -1f;
            }
            if (_pendingBuffer >= 0 && now - _pendingBufferAt > 0.4f)
            {
                _app.Audio.SetBufferSeconds(_pendingBuffer);
                _pendingBuffer = -1f;
            }

            if (now >= _nextSlowTick)
            {
                _nextSlowTick = now + 0.25f;
                RefreshStatusFormat();
                if (_app.Settings.Data.showStats) RefreshStats();
                if (_settings.IsOpen && _settings.Current == 2) RefreshAudioInfo();
            }

            if (_fullscreenToggle != null && _fullscreenToggle.value != Screen.fullScreen)
                _fullscreenToggle.SetValueWithoutNotify(Screen.fullScreen);
        }

        // ================================================================ state → UI

        void OnCaptureChanged()
        {
            var cap = _app.Capture;
            var s = _app.Settings.Data;

            // Status pill
            _statusPill.SetDevice(string.IsNullOrEmpty(s.captureDevice) ? "No device" : s.captureDevice);
            _statusPill.SetState(cap.State);
            RefreshStatusFormat();

            // Center message
            bool welcomeShown = !_welcome.ClassListContains("hidden");
            switch (cap.State)
            {
                case CaptureState.Live:
                    _message.Hide();
                    break;
                case CaptureState.Idle:
                    _message.Show(welcomeShown ? null : "gamepad-2", "No capture device selected",
                        "Choose your capture card to start.", "Choose device", () => OpenSettings(0));
                    if (welcomeShown) _message.Hide();
                    break;
                case CaptureState.Opening:
                    _message.Show("gamepad-2", "Connecting…", s.captureDevice, null, null);
                    break;
                case CaptureState.DeviceMissing:
                    _message.Show("triangle-exclamation-point", "Capture device not found", cap.StatusDetail, "Choose another", () => OpenSettings(0));
                    break;
                case CaptureState.NoSignal:
                    _message.Show("triangle-exclamation-point", "No signal", cap.StatusDetail, null, null);
                    break;
                case CaptureState.Error:
                    _message.Show("triangle-exclamation-point", "Couldn't start video", cap.StatusDetail, "Try again", () => _app.Capture.RequestReopen());
                    break;
            }

            if (_settings.IsOpen) RefreshVideoInfo();
            RefreshIdle();
        }

        void RefreshStatusFormat()
        {
            var cap = _app.Capture;
            string text;
            switch (cap.State)
            {
                case CaptureState.Live:
                    text = $"{cap.Width}×{cap.Height} · {cap.MeasuredFps:0} fps";
                    break;
                case CaptureState.NoSignal: text = "No signal"; break;
                case CaptureState.Opening: text = "Connecting…"; break;
                case CaptureState.DeviceMissing: text = "Disconnected"; break;
                case CaptureState.Error: text = "Error"; break;
                default: text = ""; break;
            }
            if (text == _lastFormatText) return;
            _lastFormatText = text;
            _statusPill.SetFormat(text);
            if (_settings.IsOpen) RefreshVideoInfo();
        }

        void RefreshIdle()
        {
            bool idle = _app.Display.IsIdle && !_settings.IsOpen && _app.Capture.State == CaptureState.Live;
            _root.EnableInClassList("idle", idle);
        }

        void RefreshVolume()
        {
            var s = _app.Settings.Data;
            float v = _app.Audio.EffectiveVolume;
            bool muted = s.muted || v <= 0.001f;
            _dock.SetVolume(v, muted);
            _volumeOsd.SetLevel(v, muted);
            _audioVolume?.SetValueWithoutNotify(v * 100f);
        }

        void RefreshStats()
        {
            var d = _app.Display;
            var cap = _app.Capture;
            var au = _app.Audio;

            _statsOverlay.Set(StatsOverlay.Row.Render,
                $"{d.RenderFps:0} fps   {d.FrameMs:0.0} ms");

            _statsOverlay.Set(StatsOverlay.Row.Capture, cap.Width > 0
                ? $"{cap.MeasuredFps:0.0} fps   {cap.Width}\u00d7{cap.Height}"
                : $"{cap.MeasuredFps:0.0} fps");

            string audio = au.State.ToString();
            if (au.State == AudioState.Running)
            {
                string trim = au.RateTrimPercent >= 0 ? "+" : "";
                audio += $"   {au.BufferedMs:0} ms buffered \u00b7 rate {trim}{au.RateTrimPercent:0.00}% \u00b7 resyncs {au.Resyncs}";
            }
            _statsOverlay.Set(StatsOverlay.Row.Audio, audio);

            _statsOverlay.Set(StatsOverlay.Row.Mode,
                d.Mode == PresentationMode.LowLatency ? "Low latency (no V-Sync)" : "Smooth (V-Sync)");
        }

        void SetStatsVisible(bool visible)
        {
            SetVisible(_statsOverlay, visible);
            _statsToggle?.SetValueWithoutNotify(visible);
            if (visible) RefreshStats();
        }

        void ShowUpdateBanner()
        {
            _banner.Show(_app.Updates.LatestVersion);
        }

        // ================================================================ toasts

        void ShowToast(Toast t) => _toasts.Show(t);

        // ================================================================ settings

        void SetSettingsOpen(bool open)
        {
            _settings.SetOpen(open);
            if (!open) Blur();
            else
            {
                RefreshAudioInfo();
                RefreshVideoInfo();
            }
            RefreshIdle();
        }

        void BuildPages()
        {
            var pages = new VisualElement[Pages.Length];
            for (int i = 0; i < Pages.Length; i++)
                pages[i] = _settings.AddPage(Pages[i].label, Pages[i].icon);

            BuildVideoPage(pages[0]);
            BuildPicturePage(pages[1]);
            BuildAudioPage(pages[2]);
            BuildDisplayPage(pages[3]);
            BuildShortcutsPage(pages[4]);
            BuildAboutPage(pages[5]);
        }

        // ---------------------------------------------------------------- Video

        void BuildVideoPage(VisualElement p)
        {
            var s = _app.Settings.Data;
            Section(p, "CAPTURE DEVICE", true);
            _videoDevice = VgcDropdown.Create(p, "Device", new List<string>(), 0, i =>
            {
                if (i == 0) _app.Capture.SelectDevice("");
                else if (i - 1 < _app.Capture.DeviceNames.Length) _app.Capture.SelectDevice(_app.Capture.DeviceNames[i - 1]);
                // else: the "(disconnected)" placeholder, keep waiting for that device
            });
            _videoInfo = Info(p, "");

            Section(p, "FORMAT");
            _videoResolution = VgcDropdown.Create(p, "Resolution", new List<string>(), 0, i =>
            {
                if (i < Resolutions.Length) _app.Capture.SetFormat(Resolutions[i].w, Resolutions[i].h);
            });
            var fpsLabels = new List<string>();
            int fpsIndex = 3;
            for (int i = 0; i < FpsChoices.Length; i++)
            {
                fpsLabels.Add(FpsChoices[i] + " fps");
                if (FpsChoices[i] == s.captureFps) fpsIndex = i;
            }
            _videoFps = VgcDropdown.Create(p, "Frame rate", fpsLabels, fpsIndex, i => _app.Capture.SetFps(FpsChoices[i]));
            Info(p, "The card picks the closest format it supports; the line under Device shows what it actually delivers.");
            RefreshResolutionChoices();

            Section(p, "SCALING");
            VgcDropdown.Create(p, "Aspect ratio", new List<string> { "Auto (from source)", "16:9", "4:3" }, s.aspectMode, i =>
            {
                _app.Settings.Data.aspectMode = i;
                _app.Settings.MarkDirty();
            });
            VgcDropdown.Create(p, "Scaling", new List<string> { "Fit (letterbox)", "Fill (crop)", "Stretch", "Integer (pixel-perfect)" }, s.scaleMode, i =>
            {
                _app.Settings.Data.scaleMode = i;
                _app.Settings.MarkDirty();
            });
            VgcDropdown.Create(p, "Filtering", new List<string> { "Smooth (bilinear)", "Sharp (nearest, for retro)" }, s.filterMode, i =>
            {
                _app.Settings.Data.filterMode = i;
                _app.Settings.MarkDirty();
            });
        }

        void RefreshResolutionChoices()
        {
            var s = _app.Settings.Data;
            var labels = new List<string>();
            int index = -1;
            for (int i = 0; i < Resolutions.Length; i++)
            {
                labels.Add($"{Resolutions[i].w} × {Resolutions[i].h}");
                if (Resolutions[i].w == s.captureWidth && Resolutions[i].h == s.captureHeight) index = i;
            }
            if (index < 0)
            {
                labels.Add($"{s.captureWidth} × {s.captureHeight} (custom)");
                index = labels.Count - 1;
            }
            _videoResolution.SetChoices(labels, index);
        }

        void OnVideoDevicesChanged()
        {
            var names = new List<string> { "None" };
            names.AddRange(_app.Capture.DeviceNames);
            string current = _app.Settings.Data.captureDevice;
            int idx = Array.IndexOf(_app.Capture.DeviceNames, current) + 1;
            if (idx == 0 && !string.IsNullOrEmpty(current))
            {
                names.Add(current + " (disconnected)");
                idx = names.Count - 1;
            }
            _videoDevice.SetChoices(names, idx);

            var welcome = new List<string> { "Choose…" };
            welcome.AddRange(_app.Capture.DeviceNames);
            _welcomeVideo.choices = welcome;
            _welcomeVideo.SetValueWithoutNotify(welcome[welcome.Count > 1 ? 1 : 0]);
        }

        void RefreshVideoInfo()
        {
            if (_videoInfo == null) return;
            var cap = _app.Capture;
            var s = _app.Settings.Data;
            switch (cap.State)
            {
                case CaptureState.Live:
                    SetInfo(_videoInfo, $"Live · receiving {cap.Width}×{cap.Height} at {cap.MeasuredFps:0.0} fps (requested {s.captureWidth}×{s.captureHeight} @ {s.captureFps})", "ok");
                    break;
                case CaptureState.Idle: SetInfo(_videoInfo, "No device selected.", ""); break;
                case CaptureState.Opening: SetInfo(_videoInfo, "Connecting…", ""); break;
                case CaptureState.Error: SetInfo(_videoInfo, cap.StatusDetail, "err"); break;
                default: SetInfo(_videoInfo, cap.StatusDetail, "warn"); break;
            }
        }

        // ---------------------------------------------------------------- Picture

        void BuildPicturePage(VisualElement p)
        {
            var s = _app.Settings.Data;
            Section(p, "COLOR RANGE", true);
            _range = VgcDropdown.Create(p, "Range conversion", new List<string>
            {
                "Off (pass-through)",
                "Limited → Full (fixes a washed-out, grey picture)",
                "Full → Limited (fixes crushed blacks)",
            }, s.rangeMode, i =>
            {
                _app.Settings.Data.rangeMode = i;
                _app.Settings.MarkDirty();
            });
            Info(p, "If blacks look grey, your console outputs limited range: pick \"Limited → Full\" (or set the console to Full/RGB).");

            Section(p, "ADJUSTMENTS");
            _brightness = VgcSlider.Create(p, "Brightness", -1f, 1f, s.brightness, 0f, "0.00", v => { _app.Settings.Data.brightness = v; _app.Settings.MarkDirty(); });
            _contrast = VgcSlider.Create(p, "Contrast", 0f, 2f, s.contrast, 1f, "0.00", v => { _app.Settings.Data.contrast = v; _app.Settings.MarkDirty(); });
            _saturation = VgcSlider.Create(p, "Saturation", 0f, 2f, s.saturation, 1f, "0.00", v => { _app.Settings.Data.saturation = v; _app.Settings.MarkDirty(); });

            var row = new VisualElement();
            row.AddToClassList("row");
            var reset = new Button(() =>
            {
                _app.Settings.Data.ResetPicture();
                _app.Settings.MarkDirty();
                var d = _app.Settings.Data;
                _range.SetValueWithoutNotify(_range.choices[d.rangeMode]);
                _brightness.value = d.brightness;
                _contrast.value = d.contrast;
                _saturation.value = d.saturation;
            }) { text = "Reset picture" };
            reset.AddToClassList("btn");
            row.Add(reset);
            p.Add(row);
        }

        // ---------------------------------------------------------------- Audio

        void BuildAudioPage(VisualElement p)
        {
            var s = _app.Settings.Data;
            Section(p, "DEVICES", true);
            _audioInput = VgcDropdown.Create(p, "Input (your capture card's audio)", new List<string>(), 0, i =>
            {
                if (i == 0) _app.Audio.SelectInput(null);
                else if (i - 1 < _app.Audio.Inputs.Count) _app.Audio.SelectInput(_app.Audio.Inputs[i - 1]);
            });
            _audioOutput = VgcDropdown.Create(p, "Output", new List<string>(), 0, i =>
                _app.Audio.SelectOutput(i <= 0 || i - 1 >= _app.Audio.Outputs.Count ? (AudioDevice?)null : _app.Audio.Outputs[i - 1]));
            _audioInfo = Info(p, "");

            Section(p, "LEVEL");
            _audioVolume = VgcSlider.Create(p, "Volume %", 0f, 100f, _app.Audio.EffectiveVolume * 100f, 100f, "0", v => _app.Audio.SetVolume(v / 100f));

            Section(p, "LATENCY");
            _latency = VgcSlider.Create(p, "Audio delay (ms)", AudioPassthrough.MinLatencyMs, AudioPassthrough.MaxLatencyMs, s.latencyMs, 60f, "0", v =>
            {
                _pendingLatency = v;
                _pendingLatencyAt = Time.unscaledTime;
            });
            Info(p, "Lower = less delay, but too low can crackle. 40–80 ms works for most cards. Changes apply instantly.");
            _buffer = VgcSlider.Create(p, "Ring buffer (s)", 0.5f, 5f, s.bufferSeconds, 1f, "0.0", v =>
            {
                _pendingBuffer = v;
                _pendingBufferAt = Time.unscaledTime;
            });

            var row = new VisualElement();
            row.AddToClassList("row");
            var resync = new Button(() =>
            {
                _app.Audio.Restart();
                _app.ShowToast("Audio resynced.");
            }) { text = "Resync audio now" };
            resync.AddToClassList("btn");
            row.Add(resync);
            p.Add(row);

            Section(p, "ADVANCED");
            var autoRestart = new VgcToggle("Restart audio periodically") { value = s.autoRestartAudio };
            autoRestart.RegisterValueChangedCallback(e => _app.Audio.SetAutoRestart(e.newValue, _app.Settings.Data.autoRestartMinutes));
            p.Add(autoRestart);
            VgcSlider.Create(p, "Every (minutes)", 1f, 120f, s.autoRestartMinutes, 30f, "0", v => _app.Audio.SetAutoRestart(_app.Settings.Data.autoRestartAudio, v));
            Info(p, "Only needed for devices whose clock drifts badly. Drift is corrected continuously anyway.");
        }

        void OnAudioDevicesChanged()
        {
            var au = _app.Audio;
            var s = _app.Settings.Data;

            var inputs = new List<string> { "None" };
            foreach (var d in au.Inputs) inputs.Add(d.Name);
            int inIdx = au.SelectedInputPosition + 1;
            if (inIdx == 0 && !string.IsNullOrEmpty(s.audioInput))
            {
                inputs.Add(s.audioInput + " (disconnected)");
                inIdx = inputs.Count - 1;
            }
            _audioInput.SetChoices(inputs, inIdx);

            var outputs = new List<string> { "System default" };
            foreach (var d in au.Outputs) outputs.Add(d.Name);
            int outIdx = au.SelectedOutputPosition + 1;
            _audioOutput.SetChoices(outputs, outIdx);

            var welcome = new List<string> { "None" };
            foreach (var d in au.Inputs) welcome.Add(d.Name);
            _welcomeAudio.choices = welcome;
            // Pre-select the input whose name best matches the chosen capture card.
            int guess = 0;
            for (int i = 0; i < au.Inputs.Count; i++)
            {
                string n = au.Inputs[i].Name.ToLowerInvariant();
                if (n.Contains("capture") || n.Contains("hdmi") || n.Contains("elgato") || n.Contains("usb3") || n.Contains("cam link"))
                {
                    guess = i + 1;
                    break;
                }
            }
            _welcomeAudio.SetValueWithoutNotify(welcome[guess]);
        }

        void RefreshAudioInfo()
        {
            if (_audioInfo == null) return;
            var au = _app.Audio;
            switch (au.State)
            {
                case AudioState.Running:
                    SetInfo(_audioInfo, $"Playing · {au.BufferedMs:0} ms behind the input", "ok");
                    break;
                case AudioState.Starting: SetInfo(_audioInfo, au.StatusDetail, ""); break;
                case AudioState.Error: SetInfo(_audioInfo, au.StatusDetail, "err"); break;
                case AudioState.NoDevice: SetInfo(_audioInfo, au.StatusDetail, "warn"); break;
                default: SetInfo(_audioInfo, string.IsNullOrEmpty(au.StatusDetail) ? "Audio is off." : au.StatusDetail, ""); break;
            }
        }

        // ---------------------------------------------------------------- Display

        void BuildDisplayPage(VisualElement p)
        {
            var s = _app.Settings.Data;
            Section(p, "PERFORMANCE", true);
            VgcDropdown.Create(p, "Presentation", new List<string> { "Low latency (recommended)", "Smooth (V-Sync)" }, s.presentationMode,
                i => _app.Display.SetPresentationMode((PresentationMode)i));
            Info(p, "Low latency shows each frame the moment it arrives. Use Smooth if you see tearing.");

            Section(p, "WINDOW");
            _fullscreenToggle = new VgcToggle("Fullscreen") { value = Screen.fullScreen };
            _fullscreenToggle.RegisterValueChangedCallback(e => _app.Display.ApplyFullscreen(e.newValue));
            p.Add(_fullscreenToggle);
            VgcSlider.Create(p, "Hide controls after (s)", 1f, 10f, s.autoHideSeconds, 2.5f, "0.0", v =>
            {
                _app.Settings.Data.autoHideSeconds = v;
                _app.Settings.MarkDirty();
            });
            _statsToggle = new VgcToggle("Show performance stats (F3)") { value = s.showStats };
            _statsToggle.RegisterValueChangedCallback(e =>
            {
                _app.Settings.Data.showStats = e.newValue;
                _app.Settings.MarkDirty();
                SetStatsVisible(e.newValue);
            });
            p.Add(_statsToggle);

            Section(p, "SCREENSHOTS");
            Info(p, "Screenshots are saved at the capture's full resolution, without any menus.");
            var row = new VisualElement();
            row.AddToClassList("row");
            var open = new Button(() => VgcApp.OpenFolder(_app.Screenshots.Folder)) { text = "Open screenshots folder" };
            open.AddToClassList("btn");
            row.Add(open);
            p.Add(row);
        }

        // ---------------------------------------------------------------- Shortcuts / About

        void BuildShortcutsPage(VisualElement p)
        {
            Section(p, "KEYBOARD & MOUSE", true);
            foreach (var (keys, action) in HotkeyService.Bindings)
            {
                var row = new VisualElement();
                row.AddToClassList("shortcut-row");
                row.Add(new Label(action));
                var k = new Label(keys);
                k.AddToClassList("kbd");
                row.Add(k);
                p.Add(row);
            }
        }

        void BuildAboutPage(VisualElement p)
        {
            var s = _app.Settings.Data;
            Section(p, "VIDEOGAMECAPTURE", true);
            Info(p, $"Version {Application.version} · Unity {Application.unityVersion} · {SystemInfo.graphicsDeviceType}");

            Section(p, "UPDATES");
            var auto = new VgcToggle("Check for updates on start") { value = s.checkForUpdates };
            auto.RegisterValueChangedCallback(e =>
            {
                _app.Settings.Data.checkForUpdates = e.newValue;
                _app.Settings.MarkDirty();
            });
            p.Add(auto);
            var row = new VisualElement();
            row.AddToClassList("row");
            var check = new Button(() =>
            {
                SetInfo(_updateInfo, "Checking…", "");
                _app.Updates.CheckNow();
            }) { text = "Check now" };
            check.AddToClassList("btn");
            row.Add(check);
            p.Add(row);
            _updateInfo = Info(p, "");

            Section(p, "LINKS");
            var links = new VisualElement();
            links.AddToClassList("row");
            links.Add(LinkButton("GitHub", VgcApp.GitHubUrl));
            links.Add(LinkButton("itch.io", VgcApp.ItchUrl));
            p.Add(links);

            Section(p, "FILES");
            var files = new VisualElement();
            files.AddToClassList("row");
            var openSettings = new Button(() => VgcApp.OpenFolder(_app.Settings.Folder)) { text = "Open settings folder" };
            openSettings.AddToClassList("btn");
            files.Add(openSettings);
            p.Add(files);

            Info(p, "Free software under GPLv3. Audio by FMOD Studio (Firelight Technologies).");
        }

        Button LinkButton(string text, string url)
        {
            var b = new Button(() => Application.OpenURL(url)) { text = text };
            b.AddToClassList("btn");
            return b;
        }

        // ================================================================ control helpers

        static void Section(VisualElement parent, string title, bool first = false)
        {
            var l = new Label(title);
            l.AddToClassList("section-title");
            if (first) l.AddToClassList("first");
            parent.Add(l);
        }

        static Label Info(VisualElement parent, string text)
        {
            var l = new Label(text);
            l.AddToClassList("info");
            parent.Add(l);
            return l;
        }

        static void SetInfo(Label label, string text, string cls)
        {
            if (label == null) return;
            label.text = text;
            label.EnableInClassList("ok", cls == "ok");
            label.EnableInClassList("warn", cls == "warn");
            label.EnableInClassList("err", cls == "err");
        }

        static void SetVisible(VisualElement e, bool visible) => e.EnableInClassList("hidden", !visible);
    }
}
