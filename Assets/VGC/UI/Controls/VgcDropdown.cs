using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// A dropdown that reports the chosen index rather than its label text.
    ///
    /// Every dropdown in VGC maps to an enum or an array index, so callers want the index;
    /// Unity's DropdownField reports the string, which meant each call site repeated the
    /// same index lookup and null guard.
    ///
    /// The popup list is attached to the panel root, outside this element's tree, which is
    /// why Tokens.uss is added to the panel root as well: without that the list renders in
    /// Unity's default grey.
    /// </summary>
    [UxmlElement]
    public partial class VgcDropdown : DropdownField
    {
        public const string UssClass = "vgc-dropdown";

        public VgcDropdown() : this(null) { }

        public VgcDropdown(string label) : base(label)
        {
            AddToClassList(UssClass);
            // Unity ships a baked arrow texture on this element; Controls.uss replaces it
            // with the Lucide chevron so it matches every other icon in the interface.
            this.Q(className: "unity-base-popup-field__arrow")?.AddToClassList("vgc-dropdown__arrow");
        }

        /// <summary>
        /// Sets the choices and the selected index without raising a change event, so
        /// refreshing a device list does not look like the user picked something.
        /// </summary>
        public void SetChoices(List<string> items, int index)
        {
            choices = items;
            if (items == null || items.Count == 0)
            {
                SetValueWithoutNotify(string.Empty);
                return;
            }
            SetValueWithoutNotify(items[Mathf.Clamp(index, 0, items.Count - 1)]);
        }

        /// <summary>Calls back with the chosen index. Ignores the -1 the field reports while its list is empty.</summary>
        public void OnIndexChanged(Action<int> onChange)
        {
            this.RegisterValueChangedCallback(_ =>
            {
                if (index >= 0) onChange(index);
            });
        }

        /// <summary>Builds a labelled dropdown already wired to its setting.</summary>
        public static VgcDropdown Create(VisualElement parent, string label, List<string> items,
                                         int index, Action<int> onChange)
        {
            var d = new VgcDropdown(label);
            d.SetChoices(items, index);
            d.OnIndexChanged(onChange);
            parent.Add(d);
            return d;
        }
    }
}
