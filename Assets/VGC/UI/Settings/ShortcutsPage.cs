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
            var group = Group(p, "KEYBOARD & MOUSE");
            foreach (var (keys, action) in HotkeyService.Bindings)
                Setting(group, action).Add(new Kbd(keys));
        }
    }
}
