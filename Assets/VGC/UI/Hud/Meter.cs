using UnityEngine;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// The audio level meter in the dock.
    ///
    /// This is the one element VGC updates every frame, so it is the one place where
    /// a wasted write costs real work. Setting style.width dirties layout and
    /// EnableInClassList re-resolves style, and the previous code did all three on
    /// every frame whether or not the level had moved. A level is noisy in the last
    /// fraction of a percent, so the width is quantised to a step the eye cannot
    /// resolve on a 72px bar and written only when that step changes; the colour
    /// bands likewise only change when the band changes.
    /// </summary>
    public sealed class Meter : VisualElement
    {
        public const string UssClass = "vgc-meter";

        /// <summary>Above this the bar warns; the bar is about 72px, so a step is well under a pixel.</summary>
        const float HotLevel = 0.7f;
        const float ClipLevel = 0.97f;
        const float Step = 0.005f;

        readonly VisualElement _fill;
        int _shownStep = -1;
        int _shownBand = -1;

        public Meter()
        {
            AddToClassList(UssClass);
            pickingMode = PickingMode.Ignore;

            _fill = new VisualElement { pickingMode = PickingMode.Ignore };
            _fill.AddToClassList("vgc-meter__fill");
            Add(_fill);
        }

        /// <summary>Sets the level, skipping the write when nothing visible has changed.</summary>
        public void SetLevel(float level01)
        {
            float level = Mathf.Clamp01(level01);

            int step = Mathf.RoundToInt(level / Step);
            if (step != _shownStep)
            {
                _shownStep = step;
                _fill.style.width = Length.Percent(step * Step * 100f);
            }

            int band = level > ClipLevel ? 2 : level > HotLevel ? 1 : 0;
            if (band == _shownBand) return;
            _shownBand = band;
            _fill.EnableInClassList("is-hot", band == 1);
            _fill.EnableInClassList("is-clip", band == 2);
        }
    }
}
