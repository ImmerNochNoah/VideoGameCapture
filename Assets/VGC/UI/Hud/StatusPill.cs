using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// The top-left pill: a state dot, the device name, and the current format.
    ///
    /// The dot colour is the only thing that says whether the capture is live, so it
    /// is driven from CaptureState in one place rather than by toggling classes at
    /// each call site. Text is written only when it changes, because this is
    /// refreshed from the per-frame path.
    /// </summary>
    public sealed class StatusPill : VisualElement
    {
        public const string UssClass = "vgc-status";

        readonly VisualElement _dot;
        readonly Label _name;
        readonly Label _format;
        string _shownName = string.Empty, _shownFormat = string.Empty;

        public StatusPill()
        {
            AddToClassList(UssClass);
            pickingMode = PickingMode.Ignore;

            _dot = new VisualElement { pickingMode = PickingMode.Ignore };
            _dot.AddToClassList("vgc-status__dot");

            _name = new Label(string.Empty) { pickingMode = PickingMode.Ignore };
            _name.AddToClassList("vgc-status__name");

            _format = new Label(string.Empty) { pickingMode = PickingMode.Ignore };
            _format.AddToClassList("vgc-status__format");

            Add(_dot);
            Add(_name);
            Add(_format);
        }

        public void SetDevice(string deviceName)
        {
            deviceName ??= string.Empty;
            if (_shownName == deviceName) return;
            _shownName = deviceName;
            _name.text = deviceName;
        }

        public void SetFormat(string text)
        {
            text ??= string.Empty;
            if (_shownFormat == text) return;
            _shownFormat = text;
            _format.text = text;
        }

        /// <summary>Colours the dot for the capture state: live, warning, or error.</summary>
        public void SetState(CaptureState state)
        {
            // DeviceMissing counts as a warning, not an error, matching what the
            // interface showed before: the card is simply unplugged and VGC recovers
            // on its own when it comes back.
            _dot.EnableInClassList("is-live", state == CaptureState.Live);
            _dot.EnableInClassList("is-warn", state == CaptureState.Opening
                                          || state == CaptureState.NoSignal
                                          || state == CaptureState.DeviceMissing);
            _dot.EnableInClassList("is-err", state == CaptureState.Error);
        }
    }
}
