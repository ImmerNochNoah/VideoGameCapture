using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// A keycap, for showing a shortcut. Monospaced, so "Ctrl + R" and "F3" read as keys
    /// rather than as prose.
    /// </summary>
    public sealed class Kbd : Label
    {
        public const string UssClass = "vgc-kbd";

        public Kbd(string keys) : base(keys)
        {
            AddToClassList(UssClass);
            pickingMode = PickingMode.Ignore;
        }
    }
}
