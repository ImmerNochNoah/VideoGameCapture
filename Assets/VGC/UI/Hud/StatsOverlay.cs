using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// The F3 performance overlay: a fixed label column and a value column.
    ///
    /// The old overlay was one Label holding a string whose columns were faked with
    /// trailing spaces ("Render   ", "Audio    "). That only lines up in a monospaced
    /// font, and nothing in the project set one, so the numbers sat ragged. Here the
    /// label column is a real column and the values use JetBrains Mono, which also
    /// stops a number jittering sideways as its digits change.
    ///
    /// Each value is written only when it differs from what is already shown: the
    /// overlay refreshes on the slow tick, and setting Label.text always dirties the
    /// element even when the string is identical.
    /// </summary>
    public sealed class StatsOverlay : VisualElement
    {
        public const string UssClass = "vgc-stats";

        public enum Row { Render = 0, Capture = 1, Audio = 2, Mode = 3 }

        static readonly string[] Labels = { "Render", "Capture", "Audio", "Mode" };

        readonly Label[] _values = new Label[Labels.Length];
        readonly string[] _shown = new string[Labels.Length];

        public StatsOverlay()
        {
            AddToClassList(UssClass);
            pickingMode = PickingMode.Ignore;

            for (int i = 0; i < Labels.Length; i++)
            {
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.AddToClassList("vgc-stats__row");

                var key = new Label(Labels[i]) { pickingMode = PickingMode.Ignore };
                key.AddToClassList("vgc-stats__key");

                var value = new Label(string.Empty) { pickingMode = PickingMode.Ignore };
                value.AddToClassList("vgc-stats__value");

                row.Add(key);
                row.Add(value);
                Add(row);

                _values[i] = value;
                _shown[i] = string.Empty;
            }
        }

        /// <summary>Sets one row's value, skipping the write when it has not changed.</summary>
        public void Set(Row row, string value)
        {
            int i = (int)row;
            value ??= string.Empty;
            if (_shown[i] == value) return;
            _shown[i] = value;
            _values[i].text = value;
        }
    }
}
