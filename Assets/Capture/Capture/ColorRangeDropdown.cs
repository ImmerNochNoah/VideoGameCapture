using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ColorRangeDropdown : MonoBehaviour
{
    public CcColorController cc;
    public TMP_Dropdown dropdown;

    private bool _initialized;

    // Dropdown: 0 = None, 1 = Expand (16-235 -> 0-255), 2 = Compress
    void Start()
    {
        EnsureInitialized();
        SyncUI();
    }

    public void EnsureInitialized()
    {
        if (dropdown == null)
        {
            dropdown = GetComponent<TMP_Dropdown>();
        }
        if (dropdown == null) return;

        if (_initialized && dropdown.options.Count == 3)
        {
            return;
        }

        List<string> options = new List<string> { "None", "Expand", "Compress" };
        dropdown.ClearOptions();
        dropdown.AddOptions(options);
        _initialized = true;
    }

    public void SyncUI()
    {
        EnsureInitialized();
        if (dropdown == null || cc == null) return;

        dropdown.SetValueWithoutNotify(Mathf.Clamp(cc.lastRangeMode, 0, 2));
        dropdown.RefreshShownValue();
    }

    public void HandleInputData(int val)
    {
        if (cc != null)
        {
            cc.SetRangeMode(val);
        }
    }
}
