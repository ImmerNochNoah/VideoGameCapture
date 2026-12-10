using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// A switch with a track and a thumb that slides across when it turns on.
    ///
    /// Unity's Toggle draws a checkbox: a square checkmark element that only changes colour.
    /// The old interface styled that element into a pill, which left it with no thumb, so
    /// "on" and "off" differed by background colour alone and read as ambiguous against the
    /// dark panels.
    ///
    /// This keeps Unity's Toggle for its input, focus and binding behaviour and restyles the
    /// checkmark into the track, adding a thumb inside it. The thumb moves with a translate
    /// transition, which stays off the layout path, so switching one costs no re-layout.
    /// </summary>
    [UxmlElement]
    public partial class VgcToggle : Toggle
    {
        public const string UssClass = "vgc-toggle";

        public VgcToggle() : this(null) { }

        public VgcToggle(string label) : base(label)
        {
            AddToClassList(UssClass);

            // The checkmark is Unity's own element and keeps its class, so Unity still
            // drives it; Controls.uss turns it into the track and hides its tick image.
            var checkmark = this.Q(className: "unity-toggle__checkmark");
            if (checkmark != null)
            {
                checkmark.AddToClassList("vgc-toggle__track");
                var thumb = new VisualElement { name = "vgc-toggle-thumb", pickingMode = PickingMode.Ignore };
                thumb.AddToClassList("vgc-toggle__thumb");
                checkmark.Add(thumb);
            }

            // Unity adds unity-toggle--checked only on the notifying path, so a switch
            // moved by SetValueWithoutNotify kept its value but not its look: pressing F3
            // lit the stats overlay and left this switch reading "off". The look is driven
            // from our own class instead, synced everywhere the value can arrive.
            RegisterCallback<AttachToPanelEvent>(_ => Sync());
            this.RegisterValueChangedCallback(_ => Sync());
            Sync();
        }

        public override void SetValueWithoutNotify(bool newValue)
        {
            base.SetValueWithoutNotify(newValue);
            Sync();
        }

        void Sync() => EnableInClassList("is-on", value);
    }
}
