using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// The settings window: a scrim over the video with a centred panel on it, a list of
    /// pages down the left and the selected page scrolling on the right.
    ///
    /// This replaces a 460px drawer glued to the right edge whose six page buttons sat in a
    /// flex-wrap row, so "About" dropped onto a second line and the panel took over a third
    /// of a 1280px window. A centred panel is the desktop pattern and leaves the video
    /// visible behind it, which matters when what you are changing is the video.
    ///
    /// Below 900px of window width there is no room for a sidebar next to readable content,
    /// so the panel fills the window and the page list becomes a horizontal strip. That is a
    /// class on the root; the layout itself is all in Settings.uss.
    ///
    /// The panel stays in the tree when closed, hidden with visibility rather than display,
    /// for two reasons: a display: none element has never been laid out, so the opening
    /// transition has nothing to animate from, and visibility: hidden also stops it picking
    /// up pointer events.
    /// </summary>
    public sealed class SettingsPanel : VisualElement
    {
        public const string UssClass = "vgc-settings";

        /// <summary>The width below which the sidebar cannot sit beside readable content.</summary>
        const float NarrowWidth = 900f;

        /// <summary>Matches --dur-slow, so the panel is hidden only once it has faded out.</summary>
        const long FadeMs = 220;

        public event Action CloseRequested;

        readonly VisualElement _panel, _nav;
        readonly ScrollView _content;
        readonly List<Button> _items = new List<Button>();
        readonly List<VisualElement> _pages = new List<VisualElement>();

        bool _open;
        int _current = -1;

        public bool IsOpen => _open;

        /// <summary>Index of the page on screen, or -1 before any page is added.</summary>
        public int Current => _current;

        public SettingsPanel()
        {
            AddToClassList(UssClass);
            AddToClassList("is-hidden");

            // Clicking the scrim closes, clicking the panel does not. Comparing against the
            // scrim itself is enough: an event from inside the panel has the panel or one of
            // its children as its target.
            RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.target == this) CloseRequested?.Invoke();
            });

            _panel = new VisualElement();
            _panel.AddToClassList("vgc-settings__panel");
            Add(_panel);

            var head = new VisualElement();
            head.AddToClassList("vgc-settings__head");
            _panel.Add(head);

            var title = new Label("Settings") { pickingMode = PickingMode.Ignore };
            title.AddToClassList("vgc-settings__title");
            head.Add(title);

            var close = new IconButton("x", "Close (Esc)", () => CloseRequested?.Invoke());
            close.AddToClassList("vgc-settings__close");
            head.Add(close);

            var body = new VisualElement();
            body.AddToClassList("vgc-settings__body");
            _panel.Add(body);

            _nav = new VisualElement();
            _nav.AddToClassList("vgc-settings__nav");
            _nav.RegisterCallback<KeyDownEvent>(OnNavKey);
            body.Add(_nav);

            _content = new ScrollView(ScrollViewMode.Vertical);
            _content.AddToClassList("vgc-settings__content");
            _content.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            body.Add(_content);

            // The sidebar only collapses on a real size change, so this costs nothing while
            // the window sits still.
            RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        void OnGeometryChanged(GeometryChangedEvent e)
        {
            EnableInClassList("is-narrow", e.newRect.width < NarrowWidth);
        }

        /// <summary>
        /// Adds a page and its entry in the list, and returns the empty container to fill.
        /// </summary>
        public VisualElement AddPage(string label, string icon)
        {
            int index = _pages.Count;

            var item = new Button(() => Select(index));
            item.AddToClassList("vgc-settings__nav-item");
            item.focusable = true;

            var glyph = new VisualElement { pickingMode = PickingMode.Ignore };
            glyph.AddToClassList("vgc-settings__nav-icon");
            glyph.AddToClassList("vgc-i-" + icon);
            item.Add(glyph);

            var text = new Label(label) { pickingMode = PickingMode.Ignore };
            text.AddToClassList("vgc-settings__nav-label");
            item.Add(text);

            _nav.Add(item);
            _items.Add(item);

            var page = new VisualElement();
            page.AddToClassList("vgc-settings__page");
            page.AddToClassList("hidden");
            _content.Add(page);
            _pages.Add(page);

            if (_current < 0) Select(0);
            return page;
        }

        public void Select(int index)
        {
            if (index < 0 || index >= _pages.Count || index == _current) return;
            _current = index;
            for (int i = 0; i < _pages.Count; i++)
            {
                _pages[i].EnableInClassList("hidden", i != index);
                _items[i].EnableInClassList("is-selected", i == index);
            }
            _content.scrollOffset = UnityEngine.Vector2.zero;
        }

        /// <summary>
        /// Up and down move through the pages while the list has focus, which is what a list
        /// of pages does everywhere else. Without this the arrow keys only moved focus from
        /// one entry to the next and the content stayed where it was, so a keyboard user had
        /// to press Enter on each one.
        /// </summary>
        void OnNavKey(KeyDownEvent e)
        {
            int step = e.keyCode == UnityEngine.KeyCode.DownArrow ? 1
                     : e.keyCode == UnityEngine.KeyCode.UpArrow ? -1
                     : 0;
            if (step == 0 || _pages.Count == 0) return;

            int next = _current + step;
            if (next < 0 || next >= _pages.Count) return;

            Select(next);
            _items[next].Focus();
            e.StopPropagation();
        }

        public void SetOpen(bool open)
        {
            if (open == _open) return;
            _open = open;

            if (open)
            {
                RemoveFromClassList("is-hidden");
                // One frame for the layout to settle, or the transition has no start value
                // to run from and the panel simply appears.
                schedule.Execute(() => AddToClassList("is-open")).StartingIn(16);
            }
            else
            {
                RemoveFromClassList("is-open");
                schedule.Execute(() => { if (!_open) AddToClassList("is-hidden"); }).StartingIn(FadeMs);
            }
        }
    }
}
