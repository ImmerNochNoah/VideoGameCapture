using System;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// The centred state screen: no device, connecting, no signal, device missing,
    /// error. One element shown with a different icon, title, detail and optional
    /// action rather than one element per state.
    /// </summary>
    public sealed class MessageOverlay : VisualElement
    {
        public const string UssClass = "vgc-message";

        readonly VisualElement _icon;
        readonly Label _title;
        readonly Label _detail;
        readonly Button _action;

        Action _onAction;
        string _iconClass;

        public MessageOverlay()
        {
            AddToClassList(UssClass);
            AddToClassList("hidden");
            pickingMode = PickingMode.Ignore;

            _icon = new VisualElement { pickingMode = PickingMode.Ignore };
            _icon.AddToClassList("vgc-message__icon");
            Add(_icon);

            _title = new Label { pickingMode = PickingMode.Ignore };
            _title.AddToClassList("vgc-message__title");
            Add(_title);

            _detail = new Label { pickingMode = PickingMode.Ignore };
            _detail.AddToClassList("vgc-message__detail");
            Add(_detail);

            _action = new Button(() => _onAction?.Invoke());
            _action.AddToClassList("btn");
            _action.AddToClassList("btn-primary");
            _action.AddToClassList("hidden");
            Add(_action);
        }

        /// <summary>Shows the overlay. A null icon leaves the icon slot empty.</summary>
        public void Show(string icon, string title, string detail, string actionLabel, Action onAction)
        {
            RemoveFromClassList("hidden");

            // Swap rather than accumulate: the icon class carries the image, so
            // leaving the previous one on would keep the previous state's icon.
            if (_iconClass != null) _icon.RemoveFromClassList(_iconClass);
            _iconClass = icon != null ? "vgc-i-" + icon : null;
            if (_iconClass != null) _icon.AddToClassList(_iconClass);
            _icon.EnableInClassList("hidden", icon == null);

            _title.text = title;
            _detail.text = detail ?? "";
            _detail.EnableInClassList("hidden", string.IsNullOrEmpty(detail));

            _onAction = onAction;
            _action.text = actionLabel ?? "";
            _action.EnableInClassList("hidden", actionLabel == null);
        }

        public void Hide() => AddToClassList("hidden");
    }
}
