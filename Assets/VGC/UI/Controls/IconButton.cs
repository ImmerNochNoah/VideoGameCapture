using System;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// A square button showing one icon and no text.
    ///
    /// The icon is chosen by name, matching the file in Assets/VGC/UI/Icons without its
    /// extension ("settings", "volume-2", "x"). The name becomes a USS class, so the image
    /// path stays in Controls.uss and never appears in code: a renamed icon is then a
    /// stylesheet change, and VGC/Validate UI Assets catches a name that does not exist.
    ///
    /// The icon is tinted with -unity-background-image-tint-color rather than swapped for a
    /// second PNG, so hover, active and disabled states cost no extra texture.
    /// </summary>
    [UxmlElement]
    public partial class IconButton : Button
    {
        public const string UssClass = "vgc-icon-button";

        string _icon;

        /// <summary>Icon file name without the extension, as found in Assets/VGC/UI/Icons.</summary>
        [UxmlAttribute]
        public string icon
        {
            get => _icon;
            set
            {
                if (!string.IsNullOrEmpty(_icon)) RemoveFromClassList("vgc-i-" + _icon);
                _icon = value;
                if (!string.IsNullOrEmpty(_icon)) AddToClassList("vgc-i-" + _icon);
            }
        }

        public IconButton()
        {
            AddToClassList(UssClass);
            // Buttons are focusable by default, but say so: the focus ring is the only
            // feedback a keyboard user gets, and the old interface had none at all.
            focusable = true;
        }

        public IconButton(string icon, string tooltip = null, Action onClick = null) : this()
        {
            this.icon = icon;
            if (!string.IsNullOrEmpty(tooltip)) this.tooltip = tooltip;
            if (onClick != null) clicked += onClick;
        }

        /// <summary>Marks the button as showing an active or latched state, such as stats being on.</summary>
        public void SetActive(bool active) => EnableInClassList("is-active", active);
    }
}
