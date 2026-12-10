using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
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
        static readonly string[] Tabs = { "Video", "Picture", "Audio", "Display", "Shortcuts", "About" };

        VgcApp _app;
        UIDocument _doc;
        VisualElement _root, _hit, _message, _messageIcon, _welcome, _status, _statusDot, _banner, _stats, _osd, _osdFill, _osdIcon, _dock, _dockMeter, _drawer, _toasts;
        Label _messageTitle, _messageDetail, _statusName, _statusFormat, _bannerText, _statsText, _osdValue;
        Button _messageAction, _dockMute;
        Slider _dockVolume;
        DropdownField _welcomeVideo, _welcomeAudio;
        ScrollView _pages;

        readonly List<Button> _tabButtons = new List<Button>();
        readonly List<VisualElement> _tabPages = new List<VisualElement>();
        int _currentTab;

        // Settings page controls that need refreshing from outside.
        DropdownField _videoDevice, _videoResolution, _videoFps, _audioInput, _audioOutput;
        Label _videoInfo, _audioInfo, _updateInfo;
        Slider _brightness, _contrast, _saturation, _audioVolume, _latency, _buffer;
        DropdownField _range;
        Toggle _fullscreenToggle, _statsToggle;

        bool _drawerOpen, _pointerOverDock;
        Action _messageActionHandler;
        float _osdHideAt = -1f;
        float _nextSlowTick;
        string _lastFormatText = "";
        float _pendingLatency = -1f, _pendingLatencyAt;
        float _pendingBuffer = -1f, _pendingBufferAt;

        public bool IsDrawerOpen => _drawerOpen;

        // ================================================================ setup

        public void Init(VgcApp app)
        {
            _app = app;
            BuildDocument();
            QueryElements();
            WireStaticControls();
            BuildTabs();

            app.Capture.StateChanged += OnCaptureChanged;
            app.Capture.FormatChanged += OnCaptureChanged;
            app.Capture.DevicesChanged += OnVideoDevicesChanged;
            app.Audio.StateChanged += RefreshAudioInfo;
            app.Audio.DevicesChanged += OnAudioDevicesChanged;
            app.Audio.VolumeChanged += RefreshVolume;
            app.Display.IdleChanged += RefreshIdle;
            app.Display.KeepAwake = () => _drawerOpen || _pointerOverDock || !_welcome.ClassListContains("hidden");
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
            _message = _root.Q("message");
            _messageIcon = _root.Q("message-icon");
            _messageTitle = _root.Q<Label>("message-title");
            _messageDetail = _root.Q<Label>("message-detail");
            _messageAction = _root.Q<Button>("message-action");
            _welcome = _root.Q("welcome");
            _welcomeVideo = _root.Q<DropdownField>("welcome-video");
            _welcomeAudio = _root.Q<DropdownField>("welcome-audio");
            _status = _root.Q("status");
            _statusDot = _root.Q("status-dot");
            _statusName = _root.Q<Label>("status-name");
            _statusFormat = _root.Q<Label>("status-format");
            _banner = _root.Q("banner");
            _bannerText = _root.Q<Label>("banner-text");
            _stats = _root.Q("stats");
            _statsText = _root.Q<Label>("stats-text");
            _osd = _root.Q("osd");
            _osdFill = _root.Q("osd-fill");
            _osdIcon = _root.Q("osd-icon");
            _osdValue = _root.Q<Label>("osd-value");
            _dock = _root.Q("dock");
            _dockMute = _root.Q<Button>("dock-mute");
            _dockVolume = _root.Q<Slider>("dock-volume");
            _dockMeter = _root.Q("dock-meter");
            _toasts = _root.Q("toasts");
            _drawer = _root.Q("drawer");
            _pages = _root.Q<ScrollView>("pages");
        }

        void WireStaticControls()
        {
            // Video surface: double-click = fullscreen, click = close drawer.
            _hit.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                if (e.clickCount == 2) _app.Display.ToggleFullscreen();
                else if (_drawerOpen) SetDrawerOpen(false);
            });

            _messageAction.clicked += () => _messageActionHandler?.Invoke();

            // Dock
            _dock.RegisterCallback<PointerEnterEvent>(_ => _pointerOverDock = true);
            _dock.RegisterCallback<PointerLeaveEvent>(_ => _pointerOverDock = false);
            _dockMute.clicked += () => _app.Audio.ToggleMute();
            _dockVolume.RegisterValueChangedCallback(e => _app.Audio.SetVolume(e.newValue));
            _root.Q<Button>("dock-screenshot").clicked += () => _app.Screenshots.Take();
            _root.Q<Button>("dock-resync").clicked += () =>
            {
                _app.Audio.Restart();
                _app.ShowToast("Audio resynced.");
            };
            _root.Q<Button>("dock-fullscreen").clicked += () => _app.Display.ToggleFullscreen();
            _root.Q<Button>("dock-settings").clicked += ToggleDrawer;
            _root.Q<Button>("drawer-close").clicked += () => SetDrawerOpen(false);

            // Dock controls never keep keyboard focus, so arrow keys stay global volume keys.
            _dock.Query<VisualElement>().ForEach(e => e.focusable = false);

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
            _root.Q<Button>("banner-view").clicked += () => Application.OpenURL(_app.Updates.ReleaseUrl ?? VgcApp.GitHubUrl);
            _root.Q<Button>("banner-skip").clicked += () =>
            {
                _app.Updates.SkipLatest();
                SetVisible(_banner, false);
            };
            _root.Q<Button>("banner-close").clicked += () => SetVisible(_banner, false);
        }

        // ================================================================ public API (hotkeys)

        public void ToggleDrawer() => SetDrawerOpen(!_drawerOpen);

        public void OpenDrawer(int tab)
        {
            SelectTab(tab);
            SetDrawerOpen(true);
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
            _osd.AddToClassList("visible");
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
            if (_app == null || _dockMeter == null) return;
            float now = Time.unscaledTime;

            // Level meter
            float level = _app.Audio.Level;
            _dockMeter.style.width = Length.Percent(Mathf.Clamp01(level) * 100f);
            _dockMeter.EnableInClassList("hot", level > 0.7f && level <= 0.97f);
            _dockMeter.EnableInClassList("clip", level > 0.97f);

            if (_osdHideAt > 0 && now >= _osdHideAt)
            {
                _osdHideAt = -1f;
                _osd.RemoveFromClassList("visible");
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
                if (_drawerOpen && _currentTab == 2) RefreshAudioInfo();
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
            _statusName.text = string.IsNullOrEmpty(s.captureDevice) ? "No device" : s.captureDevice;
            _statusDot.EnableInClassList("live", cap.State == CaptureState.Live);
            _statusDot.EnableInClassList("warn", cap.State == CaptureState.NoSignal || cap.State == CaptureState.Opening || cap.State == CaptureState.DeviceMissing);
            _statusDot.EnableInClassList("err", cap.State == CaptureState.Error);
            RefreshStatusFormat();

            // Center message
            bool welcomeShown = !_welcome.ClassListContains("hidden");
            switch (cap.State)
            {
                case CaptureState.Live:
                    SetVisible(_message, false);
                    break;
                case CaptureState.Idle:
                    ShowMessage(welcomeShown ? null : "icon-gamepad", "No capture device selected",
                        "Choose your capture card to start.", "Choose device", () => OpenDrawer(0));
                    if (welcomeShown) SetVisible(_message, false);
                    break;
                case CaptureState.Opening:
                    ShowMessage("icon-gamepad", "Connecting…", s.captureDevice, null, null);
                    break;
                case CaptureState.DeviceMissing:
                    ShowMessage("icon-warning", "Capture device not found", cap.StatusDetail, "Choose another", () => OpenDrawer(0));
                    break;
                case CaptureState.NoSignal:
                    ShowMessage("icon-warning", "No signal", cap.StatusDetail, null, null);
                    break;
                case CaptureState.Error:
                    ShowMessage("icon-warning", "Couldn't start video", cap.StatusDetail, "Try again", () => _app.Capture.RequestReopen());
                    break;
            }

            if (_drawerOpen) RefreshVideoInfo();
            RefreshIdle();
        }

        void ShowMessage(string iconClass, string title, string detail, string action, Action onAction)
        {
            SetVisible(_message, true);
            _messageIcon.EnableInClassList("icon-gamepad", iconClass == "icon-gamepad");
            _messageIcon.EnableInClassList("icon-warning", iconClass == "icon-warning");
            _messageTitle.text = title;
            _messageDetail.text = detail ?? "";
            SetVisible(_messageAction, action != null);
            _messageAction.text = action ?? "";
            _messageActionHandler = onAction;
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
            _statusFormat.text = text;
            if (_drawerOpen) RefreshVideoInfo();
        }

        void RefreshIdle()
        {
            bool idle = _app.Display.IsIdle && !_drawerOpen && _app.Capture.State == CaptureState.Live;
            _root.EnableInClassList("idle", idle);
        }

        void RefreshVolume()
        {
            var s = _app.Settings.Data;
            float v = _app.Audio.EffectiveVolume;
            _dockVolume.SetValueWithoutNotify(v);
            _audioVolume?.SetValueWithoutNotify(v * 100f);
            bool muted = v <= 0.001f;
            _dockMute.EnableInClassList("icon-muted", muted);
            _dockMute.EnableInClassList("icon-volume", !muted);
            _osdIcon.EnableInClassList("icon-muted", muted);
            _osdIcon.EnableInClassList("icon-volume", !muted);
            _osdFill.style.width = Length.Percent(v * 100f);
            _osdValue.text = s.muted ? "Muted" : Mathf.RoundToInt(v * 100f) + "%";
        }

        void RefreshStats()
        {
            var d = _app.Display;
            var cap = _app.Capture;
            var au = _app.Audio;
            var sb = new StringBuilder(256);
            sb.Append("Render   ").Append(d.RenderFps.ToString("0")).Append(" fps  (").Append(d.FrameMs.ToString("0.0")).Append(" ms)\n");
            sb.Append("Capture  ").Append(cap.MeasuredFps.ToString("0.0")).Append(" fps  ");
            if (cap.Width > 0) sb.Append(cap.Width).Append('×').Append(cap.Height);
            sb.Append('\n');
            sb.Append("Audio    ").Append(au.State);
            if (au.State == AudioState.Running)
                sb.Append("  ").Append(au.BufferedMs.ToString("0")).Append(" ms buffered · rate ")
                  .Append(au.RateTrimPercent >= 0 ? "+" : "").Append(au.RateTrimPercent.ToString("0.00")).Append("% · resyncs ").Append(au.Resyncs);
            sb.Append('\n');
            sb.Append("Mode     ").Append(d.Mode == PresentationMode.LowLatency ? "Low latency (no V-Sync)" : "Smooth (V-Sync)");
            _statsText.text = sb.ToString();
        }

        void SetStatsVisible(bool visible)
        {
            SetVisible(_stats, visible);
            _statsToggle?.SetValueWithoutNotify(visible);
            if (visible) RefreshStats();
        }

        void ShowUpdateBanner()
        {
            _bannerText.text = $"VideoGameCapture v{_app.Updates.LatestVersion} is available.";
            SetVisible(_banner, true);
        }

        // ================================================================ toasts

        void ShowToast(Toast t)
        {
            while (_toasts.childCount >= 4) _toasts.RemoveAt(0);

            var el = new VisualElement();
            el.AddToClassList("toast");
            switch (t.Kind)
            {
                case ToastKind.Success: el.AddToClassList("success"); break;
                case ToastKind.Warning: el.AddToClassList("warning"); break;
                case ToastKind.Error: el.AddToClassList("error"); break;
            }
            var label = new Label(t.Message);
            label.AddToClassList("toast-text");
            el.Add(label);
            if (t.ActionLabel != null && t.Action != null)
            {
                var action = t.Action;
                var btn = new Button(() => action()) { text = t.ActionLabel };
                btn.AddToClassList("btn");
                btn.AddToClassList("btn-small");
                el.Add(btn);
            }
            _toasts.Add(el);
            el.schedule.Execute(() => el.AddToClassList("shown")).StartingIn(16);

            long life = t.Kind == ToastKind.Error ? 8000 : t.Action != null ? 6000 : 3500;
            el.schedule.Execute(() => el.RemoveFromClassList("shown")).StartingIn(life);
            el.schedule.Execute(() => el.RemoveFromHierarchy()).StartingIn(life + 250);
        }

        // ================================================================ drawer

        void SetDrawerOpen(bool open)
        {
            _drawerOpen = open;
            _drawer.EnableInClassList("open", open);
            if (!open) Blur();
            else
            {
                RefreshAudioInfo();
                RefreshVideoInfo();
            }
            RefreshIdle();
        }

        void BuildTabs()
        {
            var tabs = _root.Q("tabs");
            for (int i = 0; i < Tabs.Length; i++)
            {
                int index = i;
                var b = new Button(() => SelectTab(index)) { text = Tabs[i] };
                b.AddToClassList("tab");
                tabs.Add(b);
                _tabButtons.Add(b);

                var page = new VisualElement();
                _pages.Add(page);
                _tabPages.Add(page);
            }

            BuildVideoPage(_tabPages[0]);
            BuildPicturePage(_tabPages[1]);
            BuildAudioPage(_tabPages[2]);
            BuildDisplayPage(_tabPages[3]);
            BuildShortcutsPage(_tabPages[4]);
            BuildAboutPage(_tabPages[5]);
            SelectTab(0);
        }

        void SelectTab(int index)
        {
            _currentTab = index;
            for (int i = 0; i < _tabPages.Count; i++)
            {
                SetVisible(_tabPages[i], i == index);
                _tabButtons[i].EnableInClassList("selected", i == index);
            }
            _pages.scrollOffset = Vector2.zero;
        }

        // ---------------------------------------------------------------- Video

        void BuildVideoPage(VisualElement p)
        {
            var s = _app.Settings.Data;
            Section(p, "CAPTURE DEVICE", true);
            _videoDevice = Dropdown(p, "Device", new List<string>(), 0, i =>
            {
                if (i == 0) _app.Capture.SelectDevice("");
                else if (i - 1 < _app.Capture.DeviceNames.Length) _app.Capture.SelectDevice(_app.Capture.DeviceNames[i - 1]);
                // else: the "(disconnected)" placeholder, keep waiting for that device
            });
            _videoInfo = Info(p, "");

            Section(p, "FORMAT");
            _videoResolution = Dropdown(p, "Resolution", new List<string>(), 0, i =>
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
            _videoFps = Dropdown(p, "Frame rate", fpsLabels, fpsIndex, i => _app.Capture.SetFps(FpsChoices[i]));
            Info(p, "The card picks the closest format it supports; the line under Device shows what it actually delivers.");
            RefreshResolutionChoices();

            Section(p, "SCALING");
            Dropdown(p, "Aspect ratio", new List<string> { "Auto (from source)", "16:9", "4:3" }, s.aspectMode, i =>
            {
                _app.Settings.Data.aspectMode = i;
                _app.Settings.MarkDirty();
            });
            Dropdown(p, "Scaling", new List<string> { "Fit (letterbox)", "Fill (crop)", "Stretch", "Integer (pixel-perfect)" }, s.scaleMode, i =>
            {
                _app.Settings.Data.scaleMode = i;
                _app.Settings.MarkDirty();
            });
            Dropdown(p, "Filtering", new List<string> { "Smooth (bilinear)", "Sharp (nearest, for retro)" }, s.filterMode, i =>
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
            _videoResolution.choices = labels;
            _videoResolution.SetValueWithoutNotify(labels[index]);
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
            _videoDevice.choices = names;
            _videoDevice.SetValueWithoutNotify(names[idx]);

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
            _range = Dropdown(p, "Range conversion", new List<string>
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
            _brightness = SliderRow(p, "Brightness", -1f, 1f, s.brightness, 0f, "0.00", v => { _app.Settings.Data.brightness = v; _app.Settings.MarkDirty(); });
            _contrast = SliderRow(p, "Contrast", 0f, 2f, s.contrast, 1f, "0.00", v => { _app.Settings.Data.contrast = v; _app.Settings.MarkDirty(); });
            _saturation = SliderRow(p, "Saturation", 0f, 2f, s.saturation, 1f, "0.00", v => { _app.Settings.Data.saturation = v; _app.Settings.MarkDirty(); });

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
            _audioInput = Dropdown(p, "Input (your capture card's audio)", new List<string>(), 0, i =>
            {
                if (i == 0) _app.Audio.SelectInput(null);
                else if (i - 1 < _app.Audio.Inputs.Count) _app.Audio.SelectInput(_app.Audio.Inputs[i - 1]);
            });
            _audioOutput = Dropdown(p, "Output", new List<string>(), 0, i =>
                _app.Audio.SelectOutput(i <= 0 || i - 1 >= _app.Audio.Outputs.Count ? (AudioDevice?)null : _app.Audio.Outputs[i - 1]));
            _audioInfo = Info(p, "");

            Section(p, "LEVEL");
            _audioVolume = SliderRow(p, "Volume %", 0f, 100f, _app.Audio.EffectiveVolume * 100f, 100f, "0", v => _app.Audio.SetVolume(v / 100f));

            Section(p, "LATENCY");
            _latency = SliderRow(p, "Audio delay (ms)", AudioPassthrough.MinLatencyMs, AudioPassthrough.MaxLatencyMs, s.latencyMs, 60f, "0", v =>
            {
                _pendingLatency = v;
                _pendingLatencyAt = Time.unscaledTime;
            });
            Info(p, "Lower = less delay, but too low can crackle. 40–80 ms works for most cards. Changes apply instantly.");
            _buffer = SliderRow(p, "Ring buffer (s)", 0.5f, 5f, s.bufferSeconds, 1f, "0.0", v =>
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
            var autoRestart = new Toggle("Restart audio periodically") { value = s.autoRestartAudio };
            autoRestart.RegisterValueChangedCallback(e => _app.Audio.SetAutoRestart(e.newValue, _app.Settings.Data.autoRestartMinutes));
            p.Add(autoRestart);
            SliderRow(p, "Every (minutes)", 1f, 120f, s.autoRestartMinutes, 30f, "0", v => _app.Audio.SetAutoRestart(_app.Settings.Data.autoRestartAudio, v));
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
            _audioInput.choices = inputs;
            _audioInput.SetValueWithoutNotify(inputs[inIdx]);

            var outputs = new List<string> { "System default" };
            foreach (var d in au.Outputs) outputs.Add(d.Name);
            int outIdx = au.SelectedOutputPosition + 1;
            _audioOutput.choices = outputs;
            _audioOutput.SetValueWithoutNotify(outputs[outIdx]);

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
            Dropdown(p, "Presentation", new List<string> { "Low latency (recommended)", "Smooth (V-Sync)" }, s.presentationMode,
                i => _app.Display.SetPresentationMode((PresentationMode)i));
            Info(p, "Low latency shows each frame the moment it arrives. Use Smooth if you see tearing.");

            Section(p, "WINDOW");
            _fullscreenToggle = new Toggle("Fullscreen") { value = Screen.fullScreen };
            _fullscreenToggle.RegisterValueChangedCallback(e => _app.Display.ApplyFullscreen(e.newValue));
            p.Add(_fullscreenToggle);
            SliderRow(p, "Hide controls after (s)", 1f, 10f, s.autoHideSeconds, 2.5f, "0.0", v =>
            {
                _app.Settings.Data.autoHideSeconds = v;
                _app.Settings.MarkDirty();
            });
            _statsToggle = new Toggle("Show performance stats (F3)") { value = s.showStats };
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
            var auto = new Toggle("Check for updates on start") { value = s.checkForUpdates };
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

        static DropdownField Dropdown(VisualElement parent, string label, List<string> choices, int index, Action<int> onChange)
        {
            var d = new DropdownField(label) { choices = choices };
            if (choices.Count > 0) d.SetValueWithoutNotify(choices[Mathf.Clamp(index, 0, choices.Count - 1)]);
            d.AddToClassList("field");
            d.RegisterValueChangedCallback(_ =>
            {
                if (d.index >= 0) onChange(d.index);
            });
            parent.Add(d);
            return d;
        }

        /// <summary>Slider + numeric text box + reset button, kept in sync.</summary>
        static Slider SliderRow(VisualElement parent, string label, float min, float max, float value, float resetValue, string format, Action<float> onChange)
        {
            var row = new VisualElement();
            row.AddToClassList("slider-row");

            var slider = new Slider(label, min, max) { value = Mathf.Clamp(value, min, max) };
            slider.AddToClassList("field");
            var num = new TextField { isDelayed = true, value = slider.value.ToString(format, CultureInfo.InvariantCulture) };
            num.AddToClassList("num");
            var reset = new Button { tooltip = "Reset" };
            reset.AddToClassList("icon-btn");
            reset.AddToClassList("icon-resync");

            slider.RegisterValueChangedCallback(e =>
            {
                num.SetValueWithoutNotify(e.newValue.ToString(format, CultureInfo.InvariantCulture));
                onChange(e.newValue);
            });
            num.RegisterValueChangedCallback(e =>
            {
                string t = (e.newValue ?? "").Replace(',', '.').Trim();
                if (float.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
                    slider.value = Mathf.Clamp(v, min, max);
                else
                    num.SetValueWithoutNotify(slider.value.ToString(format, CultureInfo.InvariantCulture));
            });
            reset.clicked += () => slider.value = resetValue;

            row.Add(slider);
            row.Add(num);
            row.Add(reset);
            parent.Add(row);
            return slider;
        }

        static void SetVisible(VisualElement e, bool visible) => e.EnableInClassList("hidden", !visible);
    }
}
