using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// A slider whose track fills up to the handle.
    ///
    /// Unity's slider draws an empty groove with a dragger on it, so there is nothing to
    /// show how far along the value sits; the old interface styled the dragger but left the
    /// track blank. The fill is a child of Unity's own tracker element and is sized as a
    /// percentage, so it needs no layout maths and no per-frame work: it updates only when
    /// the value changes.
    ///
    /// Unity's Slider is kept rather than rebuilt, so dragging, clicking the track, arrow
    /// keys, page keys and focus all behave exactly as the engine intends.
    /// </summary>
    [UxmlElement]
    public partial class VgcSlider : Slider
    {
        public const string UssClass = "vgc-slider";

        VisualElement _fill;

        /// <summary>Set by Create to keep the number box beside the slider in step.</summary>
        Action<float> _display;

        public VgcSlider() : this(null, 0f, 1f) { }

        public VgcSlider(string label, float start, float end) : base(label, start, end)
        {
            AddToClassList(UssClass);

            var tracker = this.Q(className: "unity-base-slider__tracker");
            if (tracker != null)
            {
                _fill = new VisualElement { name = "vgc-slider-fill", pickingMode = PickingMode.Ignore };
                _fill.AddToClassList("vgc-slider__fill");
                tracker.Add(_fill);
            }

            // Three ways in, because no one of them covers the value being set before the
            // slider is in a panel. A ChangeEvent is sent with SendEvent, which does nothing
            // while panel is null, and the whole interface is built detached and attached
            // afterwards: the initial value in Create raised no event, so every slider but
            // Brightness opened with an empty track. Brightness was not working either, it
            // just happened to want the 50% the constructor had already computed from the
            // default value. Recomputing on attach is what makes the opening state right
            // however the value arrived; it runs once per slider.
            RegisterCallback<AttachToPanelEvent>(_ => SyncDisplay());
            this.RegisterValueChangedCallback(_ => SyncDisplay());
            SyncDisplay();
        }

        /// <summary>
        /// Covers the refreshes that deliberately raise no event, such as the volume slider
        /// following the dock. Those would otherwise leave the fill and the number box
        /// showing the old value.
        /// </summary>
        public override void SetValueWithoutNotify(float newValue)
        {
            base.SetValueWithoutNotify(newValue);
            SyncDisplay();
        }

        /// <summary>Moves everything that shows the value: the fill, and the number box.</summary>
        void SyncDisplay()
        {
            float span = highValue - lowValue;
            // A zero span is a real case: the resolution slider collapses when a device
            // reports one mode. Showing it full is the honest reading of "at the maximum".
            float t = span <= Mathf.Epsilon ? 1f : Mathf.Clamp01((value - lowValue) / span);
            if (_fill != null) _fill.style.width = Length.Percent(t * 100f);
            _display?.Invoke(value);
        }

        /// <summary>
        /// Builds the full row: the slider, a number box that accepts typed values, and a
        /// reset button. The three stay in sync, and only the slider raises the callback,
        /// so a setting is never written twice for one change.
        /// </summary>
        public static VgcSlider Create(VisualElement parent, string label, float min, float max,
                                       float value, float resetValue, string format,
                                       Action<float> onChange)
        {
            var row = new VisualElement();
            row.AddToClassList("vgc-slider-row");

            var slider = new VgcSlider(label, min, max) { value = Mathf.Clamp(value, min, max) };

            var num = new TextField { isDelayed = true, value = Text(slider.value, format) };
            num.AddToClassList("vgc-slider-row__value");

            var reset = new IconButton("refresh-cw", "Reset to default");
            reset.AddToClassList("vgc-slider-row__reset");

            // The box follows every value, including the ones set without notification,
            // such as the volume slider following the dock. Only the slider raises the
            // caller's callback, so a setting is never written twice for one change.
            slider._display = v => num.SetValueWithoutNotify(Text(v, format));
            slider.RegisterValueChangedCallback(e => onChange(e.newValue));

            num.RegisterValueChangedCallback(e =>
            {
                // Accept a comma as the decimal separator: the number is shown invariant,
                // but a keyboard set to a comma locale types one without thinking.
                string typed = (e.newValue ?? string.Empty).Replace(',', '.').Trim();
                if (float.TryParse(typed, NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
                    slider.value = Mathf.Clamp(v, min, max);
                else
                    num.SetValueWithoutNotify(Text(slider.value, format));
            });

            reset.clicked += () => slider.value = resetValue;

            row.Add(slider);
            row.Add(num);
            row.Add(reset);
            parent.Add(row);
            return slider;
        }

        static string Text(float v, string format) => v.ToString(format, CultureInfo.InvariantCulture);
    }
}
