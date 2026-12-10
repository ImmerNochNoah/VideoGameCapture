using UnityEngine;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// The volume readout that appears briefly when the volume or mute state changes.
    ///
    /// The fill is a percentage width, so changing the level costs no layout maths,
    /// and showing or hiding is an opacity class rather than a display switch: that
    /// keeps the element laid out and lets the fade transition run.
    /// </summary>
    public sealed class VolumeOsd : VisualElement
    {
        public const string UssClass = "vgc-osd";

        readonly VisualElement _icon;
        readonly VisualElement _fill;
        readonly Label _value;

        public VolumeOsd()
        {
            AddToClassList(UssClass);
            pickingMode = PickingMode.Ignore;

            _icon = new VisualElement { pickingMode = PickingMode.Ignore };
            _icon.AddToClassList("vgc-osd__icon");

            var track = new VisualElement { pickingMode = PickingMode.Ignore };
            track.AddToClassList("vgc-osd__track");

            _fill = new VisualElement { pickingMode = PickingMode.Ignore };
            _fill.AddToClassList("vgc-osd__fill");
            track.Add(_fill);

            _value = new Label(string.Empty) { pickingMode = PickingMode.Ignore };
            _value.AddToClassList("vgc-osd__value");

            Add(_icon);
            Add(track);
            Add(_value);
        }

        /// <summary>Updates the icon, the fill and the readout for the current level.</summary>
        public void SetLevel(float volume01, bool muted)
        {
            _icon.EnableInClassList("vgc-i-volume-x", muted);
            _icon.EnableInClassList("vgc-i-volume-2", !muted);
            _fill.style.width = Length.Percent(Mathf.Clamp01(volume01) * 100f);
            _value.text = muted ? "Muted" : Mathf.RoundToInt(volume01 * 100f) + "%";
        }

        public void SetVisible(bool visible) => EnableInClassList("is-visible", visible);
    }
}
