using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// The stack of transient notices in the bottom right.
    ///
    /// A toast animates in on the frame after it is added, because a transition
    /// only runs when the property changes after the element has been laid out:
    /// setting the final value in the same frame as the first would show no
    /// movement at all.
    /// </summary>
    public sealed class ToastHost : VisualElement
    {
        public const string UssClass = "vgc-toasts";

        /// <summary>Oldest toasts are dropped past this, so the stack cannot grow without bound.</summary>
        const int MaxVisible = 4;

        const long ErrorLifeMs = 8000;
        const long ActionLifeMs = 6000;
        const long PlainLifeMs = 3500;
        const long FadeMs = 250;

        public ToastHost()
        {
            AddToClassList(UssClass);
            // The stack sits over the video, so it must not swallow clicks meant
            // for it. The action button inside a toast sets its own picking mode.
            pickingMode = PickingMode.Ignore;
        }

        public void Show(Toast t)
        {
            while (childCount >= MaxVisible) RemoveAt(0);

            var el = new VisualElement { pickingMode = PickingMode.Ignore };
            el.AddToClassList("vgc-toast");
            switch (t.Kind)
            {
                case ToastKind.Success: el.AddToClassList("is-success"); break;
                case ToastKind.Warning: el.AddToClassList("is-warning"); break;
                case ToastKind.Error: el.AddToClassList("is-error"); break;
            }

            var label = new Label(t.Message) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("vgc-toast__text");
            el.Add(label);

            if (t.ActionLabel != null && t.Action != null)
            {
                var action = t.Action;
                var btn = new Button(() => action()) { text = t.ActionLabel };
                btn.AddToClassList("btn");
                btn.AddToClassList("btn-small");
                btn.AddToClassList("vgc-toast__action");
                el.Add(btn);
            }

            Add(el);
            el.schedule.Execute(() => el.AddToClassList("is-shown")).StartingIn(16);

            long life = t.Kind == ToastKind.Error ? ErrorLifeMs
                      : t.Action != null ? ActionLifeMs
                      : PlainLifeMs;
            el.schedule.Execute(() => el.RemoveFromClassList("is-shown")).StartingIn(life);
            el.schedule.Execute(el.RemoveFromHierarchy).StartingIn(life + FadeMs);
        }
    }
}
