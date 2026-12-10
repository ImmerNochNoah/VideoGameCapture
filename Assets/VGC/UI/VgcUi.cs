using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// The interface shell (UI Toolkit). It owns the panel, the HUD overlays and the settings
    /// window, and routes service events to whichever piece shows them. The settings pages
    /// themselves live one to a file under UI/Settings.
    /// Nothing here runs per frame except the level meter and a few cheap checks; text is only
    /// rebuilt when the value it shows changes.
    /// </summary>
    public sealed class VgcUi : MonoBehaviour
    {
        static readonly (string label, string icon)[] Pages =
        {
            ("Video", "monitor"), ("Picture", "sliders-horizontal"), ("Audio", "volume-2"),
            ("Display", "gauge"), ("Shortcuts", "keyboard"), ("About", "info"),
        };

        VgcApp _app;
        UIDocument _doc;
        VisualElement _root, _hit;
        WelcomeDialog _welcome;
        SettingsPanel _settings;
        MessageOverlay _message;
        UpdateBanner _banner;
        ToastHost _toasts;
        Dock _dock;
        StatusPill _statusPill;
        StatsOverlay _statsOverlay;
        VolumeOsd _volumeOsd;

        // The settings pages, in the order they appear in the list.
        readonly SettingsPage[] _pages = new SettingsPage[6];
        VideoPage _videoPage;
        PicturePage _picturePage;
        AudioPage _audioPage;
        DisplayPage _displayPage;

        float _osdHideAt = -1f;
        float _nextSlowTick;
        string _lastFormatText = "";

        public bool IsSettingsOpen => _settings.IsOpen;

        // ================================================================ setup

        public void Init(VgcApp app)
        {
            _app = app;
            BuildDocument();
            QueryElements();
            WireFocusVisible();
            WireStaticControls();
            BuildPages();

            app.Capture.StateChanged += OnCaptureChanged;
            app.Capture.FormatChanged += OnCaptureChanged;
            app.Capture.DevicesChanged += OnVideoDevicesChanged;
            app.Audio.StateChanged += () => _audioPage.Refresh();
            app.Audio.DevicesChanged += OnAudioDevicesChanged;
            app.Audio.VolumeChanged += RefreshVolume;
            app.Display.IdleChanged += RefreshIdle;
            app.Display.KeepAwake = () => _settings.IsOpen || _dock.PointerOver || _welcome.IsOpen;
            app.Updates.UpdateAvailable += ShowUpdateBanner;
            app.Updates.ManualCheckFinished += msg => ((AboutPage)_pages[5]).SetUpdateMessage(msg);
            app.ToastRaised += ShowToast;

            var s = app.Settings.Data;
            _welcome.SetOpen(!s.onboardingDone && string.IsNullOrEmpty(s.captureDevice));
            // The dialog puts the keyboard on Start so Return works. That is worth a ring:
            // focus was moved for the user, not by them, so nothing else would say where
            // it went. A click anywhere drops it again.
            if (_welcome.IsOpen) SetKeyboardNav(true);

            OnVideoDevicesChanged();
            OnAudioDevicesChanged();
            OnCaptureChanged();
            _audioPage.Refresh();
            RefreshVolume();
            SetStatsVisible(s.showStats);
        }

        void BuildDocument()
        {
            var tree = Resources.Load<VisualTreeAsset>("VGC/UI/Main");
            var tokens = Resources.Load<StyleSheet>("VGC/UI/Tokens");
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
            // tree) are themed too. Tokens must come first: every other sheet reads its
            // variables, and a var() that is not defined yet resolves to nothing.
            var panelRoot = _root.panel?.visualTree;
            var target = panelRoot ?? _root;
            if (tokens != null) target.styleSheets.Add(tokens);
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

            // Over the settings window: on a first run this is the only thing to do, and
            // the dialog has to cover anything a stray Esc may have opened behind it.
            _welcome = new WelcomeDialog();
            _root.Add(_welcome);

            _toasts = new ToastHost();
            _root.Add(_toasts);
        }

        /// <summary>
        /// USS has no :focus-visible, so the distinction is made here: the focus ring is
        /// only drawn once the keyboard has been used to move around. Without this,
        /// clicking a button leaves a ring on it until something else is clicked, which
        /// reads as "stuck" rather than as "this is where the keyboard is".
        /// </summary>
        void WireFocusVisible()
        {
            // Trickle down, so the modality is known before the control reacts to the
            // same event and draws itself.
            _root.RegisterCallback<PointerDownEvent>(
                _ => SetKeyboardNav(false), TrickleDown.TrickleDown);

            _root.RegisterCallback<NavigationMoveEvent>(
                _ => SetKeyboardNav(true), TrickleDown.TrickleDown);

            _root.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Tab || e.keyCode == KeyCode.UpArrow ||
                    e.keyCode == KeyCode.DownArrow || e.keyCode == KeyCode.LeftArrow ||
                    e.keyCode == KeyCode.RightArrow)
                    SetKeyboardNav(true);
            }, TrickleDown.TrickleDown);
        }

        /// <summary>Draws or drops the focus rings. Also called when focus is moved in code.</summary>
        void SetKeyboardNav(bool on) => _root.EnableInClassList("kbd-nav", on);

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
            _welcome.Started += (v, a) =>
            {
                if (v > 0 && v - 1 < _app.Capture.DeviceNames.Length)
                    _app.Capture.SelectDevice(_app.Capture.DeviceNames[v - 1]);
                if (a > 0 && a - 1 < _app.Audio.Inputs.Count)
                    _app.Audio.SelectInput(_app.Audio.Inputs[a - 1]);
                // Marked done whatever was picked: a user who presses Start without
                // choosing has still been asked, and gets the state screen rather than
                // this dialog again on every launch.
                _app.Settings.Data.onboardingDone = true;
                _app.Settings.MarkDirty();
                _welcome.SetOpen(false);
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

        /// <summary>Matches --dur-slow, the idle fade in Layout.uss.</summary>
        const long IdleFadeMs = 220;
        IVisualElementScheduledItem _idleDone;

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

            // A page may have work that has to keep running after the window is closed,
            // such as applying a debounced slider the user let go of on the way out. Each
            // Tick is a couple of comparisons; none of them allocates or touches layout.
            for (int i = 0; i < _pages.Length; i++) _pages[i].Tick(now);

            if (now >= _nextSlowTick)
            {
                _nextSlowTick = now + 0.25f;
                RefreshStatusFormat();
                if (_app.Settings.Data.showStats) RefreshStats();
                // Only the page on screen: the other five are display: none and cost
                // nothing to leave stale until they are shown again.
                if (_settings.IsOpen) _pages[_settings.Current].Refresh();
            }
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

            // Centre message. The welcome dialog covers the same ground on a first run,
            // so the two are never up together: one says "pick a device" over a scrim,
            // the other says it over the video that is not there yet.
            if (_welcome.IsOpen) _message.Hide();
            else switch (cap.State)
            {
                case CaptureState.Live:
                    _message.Hide();
                    break;
                case CaptureState.Idle:
                    _message.Show(cap.State, "No capture device selected",
                        "Choose your capture card to start.", "Choose device", () => OpenSettings(0));
                    break;
                case CaptureState.Opening:
                    _message.Show(cap.State, "Connecting…", s.captureDevice, null, null);
                    break;
                case CaptureState.DeviceMissing:
                    _message.Show(cap.State, "Capture device not found", cap.StatusDetail,
                        "Choose another", () => OpenSettings(0));
                    break;
                case CaptureState.NoSignal:
                    _message.Show(cap.State, "No signal", cap.StatusDetail, null, null);
                    break;
                case CaptureState.Error:
                    _message.Show(cap.State, "Couldn't start video", cap.StatusDetail,
                        "Try again", () => _app.Capture.RequestReopen());
                    break;
            }

            if (_settings.IsOpen) _videoPage.Refresh();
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
            if (_settings.IsOpen) _videoPage.Refresh();
        }

        void RefreshIdle()
        {
            bool idle = _app.Display.IsIdle && !_settings.IsOpen && _app.Capture.State == CaptureState.Live;
            if (idle == _root.ClassListContains("idle")) return;
            _root.EnableInClassList("idle", idle);

            // Chrome at opacity 0 still takes clicks, so it has to be taken out of
            // picking as well, which only visibility does for a whole subtree. That
            // cannot be animated, so it waits for the fade to finish; waking removes it
            // first, before anything is drawn.
            _idleDone?.Pause();
            _idleDone = null;
            if (idle)
                _idleDone = _root.schedule
                    .Execute(() => _root.AddToClassList("idle-done"))
                    .StartingIn(IdleFadeMs);
            else
                _root.RemoveFromClassList("idle-done");
        }

        void RefreshVolume()
        {
            var s = _app.Settings.Data;
            float v = _app.Audio.EffectiveVolume;
            bool muted = s.muted || v <= 0.001f;
            _dock.SetVolume(v, muted);
            _volumeOsd.SetLevel(v, muted);
            _audioPage.SetVolume(v);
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
            _displayPage.SetStats(visible);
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
            else _pages[_settings.Current].Refresh();
            RefreshIdle();
        }

        void BuildPages()
        {
            _videoPage = new VideoPage();
            _picturePage = new PicturePage();
            _audioPage = new AudioPage();
            _displayPage = new DisplayPage();
            _displayPage.StatsToggled += SetStatsVisible;

            _pages[0] = _videoPage;
            _pages[1] = _picturePage;
            _pages[2] = _audioPage;
            _pages[3] = _displayPage;
            _pages[4] = new ShortcutsPage();
            _pages[5] = new AboutPage();

            for (int i = 0; i < _pages.Length; i++)
                _pages[i].Attach(_app, _settings.AddPage(Pages[i].label, Pages[i].icon));
        }

        // ---------------------------------------------------------------- device lists

        /// <summary>
        /// Capture devices come and go while the app runs, so both the Video page and the
        /// first-run screen rebuild their lists here. The welcome screen is not a settings
        /// page, which is why this stays in the shell.
        /// </summary>
        void OnVideoDevicesChanged()
        {
            _videoPage.RefreshDevices();

            var welcome = new List<string> { "Choose…" };
            welcome.AddRange(_app.Capture.DeviceNames);
            _welcome.SetVideoChoices(welcome, welcome.Count > 1 ? 1 : 0);
        }

        void OnAudioDevicesChanged()
        {
            _audioPage.RefreshDevices();

            var au = _app.Audio;
            var welcome = new List<string> { "None" };
            foreach (var d in au.Inputs) welcome.Add(d.Name);
            // Pre-select the input whose name best matches the chosen capture card, so the
            // common case is one click rather than a hunt through the system device names.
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
            _welcome.SetAudioChoices(welcome, guess);
        }

        // ================================================================ helper

        static void SetVisible(VisualElement e, bool visible) => e.EnableInClassList("hidden", !visible);
    }
}
