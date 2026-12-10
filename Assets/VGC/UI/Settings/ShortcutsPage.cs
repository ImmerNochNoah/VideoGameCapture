using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// The keyboard and mouse bindings, read straight from HotkeyService.Bindings so the
    /// list cannot drift from what the keys actually do.
    /// </summary>
    public sealed class ShortcutsPage : SettingsPage
    {
        protected override void Build(VisualElement p)
        {
            Group(p, "KEYBOARD & MOUSE", true);
            foreach (var (keys, action) in HotkeyService.Bindings)
            {
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.AddToClassList("shortcut-row");
                row.Add(new Label(action) { pickingMode = PickingMode.Ignore });

                var kbd = new Label(keys) { pickingMode = PickingMode.Ignore };
                kbd.AddToClassList("kbd");
                row.Add(kbd);

                p.Add(row);
            }
        }
    }
}
