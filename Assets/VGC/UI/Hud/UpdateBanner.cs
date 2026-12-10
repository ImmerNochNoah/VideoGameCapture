using System;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// The strip offering a new release. It only ever appears after the optional
    /// GitHub update check has found one, so nothing here starts a network call.
    /// </summary>
    public sealed class UpdateBanner : VisualElement
    {
        public const string UssClass = "vgc-banner";

        public event Action ViewClicked;
        public event Action SkipClicked;
        public event Action CloseClicked;

        readonly Label _text;

        public UpdateBanner()
        {
            AddToClassList(UssClass);
            AddToClassList("chrome");
            AddToClassList("hidden");

            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("vgc-banner__icon");
            icon.AddToClassList("vgc-i-download");
            Add(icon);

            _text = new Label { pickingMode = PickingMode.Ignore };
            _text.AddToClassList("vgc-banner__text");
            Add(_text);

            var view = new Button(() => ViewClicked?.Invoke()) { text = "Download" };
            view.AddToClassList("btn");
            view.AddToClassList("btn-primary");
            view.AddToClassList("btn-small");
            Add(view);

            var skip = new Button(() => SkipClicked?.Invoke()) { text = "Skip this version" };
            skip.AddToClassList("btn");
            skip.AddToClassList("btn-ghost");
            skip.AddToClassList("btn-small");
            Add(skip);

            var close = new IconButton("x", "Dismiss", () => CloseClicked?.Invoke());
            close.AddToClassList("vgc-banner__close");
            Add(close);
        }

        public void Show(string version)
        {
            _text.text = $"VideoGameCapture v{version} is available.";
            RemoveFromClassList("hidden");
        }

        public void Hide() => AddToClassList("hidden");
    }
}
