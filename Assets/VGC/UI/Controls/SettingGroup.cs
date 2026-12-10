using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// A titled card holding related settings.
    ///
    /// The title sits above the card rather than inside it, so the eye can skim the
    /// headings down the left edge without the card borders breaking the line. Children
    /// added to this element land in the card: contentContainer points at the body, which
    /// is how a composite element is built in UI Toolkit.
    /// </summary>
    public sealed class SettingGroup : VisualElement
    {
        public const string UssClass = "vgc-group";

        readonly VisualElement _body;

        public SettingGroup(string title)
        {
            AddToClassList(UssClass);

            var heading = new Label(title) { pickingMode = PickingMode.Ignore };
            heading.AddToClassList("vgc-group__title");
            hierarchy.Add(heading);

            _body = new VisualElement();
            _body.AddToClassList("vgc-group__body");
            hierarchy.Add(_body);
        }

        /// <summary>
        /// Drops the divider under the last row, which the card's own border already
        /// draws. USS has no :last-child, so the page calls this once it has built itself.
        /// </summary>
        public void MarkLastRow()
        {
            int last = _body.childCount - 1;
            for (int i = 0; i <= last; i++) _body[i].EnableInClassList("is-last", i == last);
        }

        public override VisualElement contentContainer => _body;
    }
}
