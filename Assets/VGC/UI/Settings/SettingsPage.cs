using System;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// One page of the settings window.
    ///
    /// The pages used to be six Build...Page methods on MainView, which made that one file
    /// 956 lines and meant the controls of every page, and the fields holding them, shared a
    /// single scope. A page now owns its own controls and the refresh that keeps them in
    /// step with its service, and MainView only routes events to it.
    ///
    /// Build runs once, while the window is still detached, so nothing here may assume a
    /// layout. Refresh and Tick run while the window is open.
    /// </summary>
    public abstract class SettingsPage
    {
        protected VgcApp App { get; private set; }

        /// <summary>Shorthand for the settings being edited.</summary>
        protected AppSettings S => App.Settings.Data;

        public void Attach(VgcApp app, VisualElement root)
        {
            App = app;
            Build(root);
            // USS has no :last-child, so the divider under each card's last row is
            // dropped here, once the page has finished adding rows.
            foreach (var g in root.Query<SettingGroup>().ToList()) g.MarkLastRow();
        }

        protected abstract void Build(VisualElement root);

        /// <summary>Called while the window is open, to follow a value the page does not own.</summary>
        public virtual void Refresh() { }

        /// <summary>Called on the 0.25s tick while the window is open.</summary>
        public virtual void Tick(float now) { }

        /// <summary>Writes the change to disk on the store's own schedule, never per frame.</summary>
        protected void Save() => App.Settings.MarkDirty();

        // ------------------------------------------------------------ building blocks

        /// <summary>Adds a titled card. Rows go into what this returns.</summary>
        protected static SettingGroup Group(VisualElement parent, string title)
        {
            var g = new SettingGroup(title);
            parent.Add(g);
            return g;
        }

        /// <summary>
        /// Adds a setting: its name and optional explanation on the left, an empty control
        /// column on the right for the caller to fill.
        /// </summary>
        protected static SettingRow Setting(VisualElement group, string label, string description = null)
        {
            var row = new SettingRow(label, description);
            group.Add(row);
            return row;
        }

        /// <summary>A setting whose control needs the full width, such as a slider.</summary>
        protected static SettingRow WideSetting(VisualElement group, string label, string description = null)
        {
            var row = new SettingRow(label, description).Wide();
            group.Add(row);
            return row;
        }

        /// <summary>A note about a whole card, under it rather than inside a row.</summary>
        protected static Label Hint(VisualElement parent, string text)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.AddToClassList("info");
            parent.Add(l);
            return l;
        }

        /// <summary>Sets a hint's text and its state colour: "ok", "warn", "err" or none.</summary>
        protected static void SetHint(Label label, string text, string state)
        {
            if (label == null) return;
            label.text = text;
            label.EnableInClassList("ok", state == "ok");
            label.EnableInClassList("warn", state == "warn");
            label.EnableInClassList("err", state == "err");
        }

        protected static VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            parent.Add(row);
            return row;
        }

        protected static Button TextButton(VisualElement parent, string text, Action onClick)
        {
            var b = new Button(onClick) { text = text };
            b.AddToClassList("btn");
            parent.Add(b);
            return b;
        }
    }
}
