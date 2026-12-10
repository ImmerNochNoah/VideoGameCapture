using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// One setting: its name and optional explanation on the left, its control on the right.
    ///
    /// Before this, a dropdown put its label above itself and ran the full width while a
    /// switch put its label beside itself, so two settings in the same group did not line
    /// up and there was nowhere to put an explanation except a separate line underneath
    /// that belonged to nothing in particular. The control column is a fixed width, so
    /// every control in a card starts at the same place whatever its label says.
    ///
    /// Children added to this element land in the control column.
    /// </summary>
    public sealed class SettingRow : VisualElement
    {
        public const string UssClass = "vgc-row";

        readonly VisualElement _control;

        public SettingRow(string label, string description = null)
        {
            AddToClassList(UssClass);

            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.AddToClassList("vgc-row__text");

            var name = new Label(label) { pickingMode = PickingMode.Ignore };
            name.AddToClassList("vgc-row__label");
            text.Add(name);

            if (!string.IsNullOrEmpty(description))
            {
                var desc = new Label(description) { pickingMode = PickingMode.Ignore };
                desc.AddToClassList("vgc-row__desc");
                text.Add(desc);
            }

            hierarchy.Add(text);

            _control = new VisualElement();
            _control.AddToClassList("vgc-row__control");
            hierarchy.Add(_control);
        }

        /// <summary>Lets a slider use the whole row, which a 320px column makes too short to read.</summary>
        public SettingRow Wide()
        {
            AddToClassList("is-wide");
            return this;
        }

        public override VisualElement contentContainer => _control;
    }
}
