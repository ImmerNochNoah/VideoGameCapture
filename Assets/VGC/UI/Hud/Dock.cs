using System;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// The bottom control bar: volume with its level meter, then the actions.
    ///
    /// The two groups are separated by a hairline rather than by spacing alone, so
    /// the bar reads as segmented instead of as one undifferentiated row of icons.
    ///
    /// Nothing in here takes keyboard focus. The arrow keys are global volume keys,
    /// and a focused dock button would swallow them.
    /// </summary>
    public sealed class Dock : VisualElement
    {
        public const string UssClass = "vgc-dock";

        public event Action MuteClicked;
        public event Action ScreenshotClicked;
        public event Action ResyncClicked;
        public event Action FullscreenClicked;
        public event Action SettingsClicked;
        public event Action<float> VolumeChanged;

        /// <summary>True while the pointer is over the bar, which holds off the idle fade.</summary>
        public bool PointerOver { get; private set; }

        readonly IconButton _mute;
        readonly Slider _volume;
        readonly Meter _meter;

        public Dock()
        {
            AddToClassList(UssClass);
            AddToClassList("chrome");

            _mute = new IconButton("volume-2", "Mute (M)");
            _mute.clicked += () => MuteClicked?.Invoke();
            Add(_mute);

            var volumeGroup = new VisualElement();
            volumeGroup.AddToClassList("vgc-dock__volume");

            _volume = new Slider(0f, 1f);
            _volume.AddToClassList("vgc-dock__slider");
            _volume.RegisterValueChangedCallback(e => VolumeChanged?.Invoke(e.newValue));
            volumeGroup.Add(_volume);

            _meter = new Meter();
            volumeGroup.Add(_meter);
            Add(volumeGroup);

            var separator = new VisualElement { pickingMode = PickingMode.Ignore };
            separator.AddToClassList("vgc-dock__separator");
            Add(separator);

            Add(Action("camera", "Screenshot (F9)", () => ScreenshotClicked?.Invoke()));
            Add(Action("refresh-cw", "Resync audio (Ctrl+R)", () => ResyncClicked?.Invoke()));
            Add(Action("maximize", "Fullscreen (F11)", () => FullscreenClicked?.Invoke()));
            Add(Action("settings", "Settings (Esc)", () => SettingsClicked?.Invoke()));

            RegisterCallback<PointerEnterEvent>(_ => PointerOver = true);
            RegisterCallback<PointerLeaveEvent>(_ => PointerOver = false);

            // The slider only: a focused slider eats the arrow keys, which are the
            // volume hotkey, so it would both move itself and change the volume for one
            // press. The buttons stay in the focus order; sweeping the whole subtree
            // took them out of it, which left the dock unreachable by keyboard and made
            // the focus ring in Controls.uss dead style.
            _volume.focusable = false;
            _volume.Query<VisualElement>().ForEach(e => e.focusable = false);
        }

        static IconButton Action(string icon, string tooltip, System.Action onClick)
            => new IconButton(icon, tooltip, onClick);

        /// <summary>Reflects the current volume, without raising a change event.</summary>
        public void SetVolume(float volume01, bool muted)
        {
            _volume.SetValueWithoutNotify(volume01);
            _mute.icon = muted ? "volume-x" : "volume-2";
        }

        public void SetLevel(float level01) => _meter.SetLevel(level01);
    }
}
