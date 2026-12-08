using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Controls the SettingsRetro overlay panel (cloned from SettingsScreen) and its
/// Deinterlacing, Field Order, Scaling Filter, Retro Pack dropdowns + Folder/Reload buttons.
/// </summary>
public class RetroSettingsUIController : MonoBehaviour
{
    [Header("Core References")]
    public RetroVideoPipeline retroVideoPipeline;
    public RetroPackManager retroPackManager;

    [Header("Panel References")]
    public GameObject settingsRetroPanel;
    public Transform settingsScreenTransform;
    public ScreenAnimation retroScreenAnimation;

    [Header("Dropdown Controls")]
    public TMP_Dropdown deinterlaceDropdown;
    public TMP_Dropdown fieldOrderDropdown;
    public TMP_Dropdown scalingFilterDropdown;
    public TMP_Dropdown retroPackDropdown;

    private bool _initialized;

    private static readonly string[] DeinterlaceKeys =
    {
        "retro.deinterlace.off",
        "retro.deinterlace.blend",
        "retro.deinterlace.bob",
        "retro.deinterlace.motion_adaptive"
    };

    private static readonly string[] DeinterlaceFallbacks =
    {
        "Off",
        "Blend",
        "Bob (2x)",
        "Motion-Adaptive"
    };

    private static readonly string[] FieldOrderKeys =
    {
        "retro.field_order.top",
        "retro.field_order.bottom"
    };

    private static readonly string[] FieldOrderFallbacks =
    {
        "Top Field First",
        "Bottom Field First"
    };

    private static readonly string[] ScalingFilterKeys =
    {
        "retro.scaling.bilinear",
        "retro.scaling.pixel"
    };

    private static readonly string[] ScalingFilterFallbacks =
    {
        "Smooth (Bilinear)",
        "Sharp (Pixel)"
    };

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        if (_initialized)
        {
            RefreshLocalizedDropdowns();
            SyncUI();
        }
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void Start()
    {
        EnsureInitialized();
        SyncUI();
    }

    public void EnsureInitialized()
    {
        if (retroPackManager != null)
        {
            retroPackManager.Initialize();
        }

        if (!_initialized)
        {
            RefreshLocalizedDropdowns();
            _initialized = true;
        }

        RefreshPackDropdownOptions();
    }

    private void HandleLanguageChanged(string _)
    {
        if (!_initialized) return;
        RefreshLocalizedDropdowns();
        RefreshPackDropdownOptions();
        SyncUI();
    }

    private void RefreshLocalizedDropdowns()
    {
        PopulateDropdown(deinterlaceDropdown, DeinterlaceKeys, DeinterlaceFallbacks);
        PopulateDropdown(fieldOrderDropdown, FieldOrderKeys, FieldOrderFallbacks);
        PopulateDropdown(scalingFilterDropdown, ScalingFilterKeys, ScalingFilterFallbacks);
    }

    public void SyncUI()
    {
        EnsureInitialized();
        if (retroVideoPipeline == null) return;

        if (deinterlaceDropdown != null)
        {
            deinterlaceDropdown.SetValueWithoutNotify((int)retroVideoPipeline.CurrentDeinterlaceMode);
            deinterlaceDropdown.RefreshShownValue();
        }

        if (fieldOrderDropdown != null)
        {
            fieldOrderDropdown.SetValueWithoutNotify((int)retroVideoPipeline.CurrentFieldOrderMode);
            fieldOrderDropdown.RefreshShownValue();
        }

        if (scalingFilterDropdown != null)
        {
            scalingFilterDropdown.SetValueWithoutNotify((int)retroVideoPipeline.CurrentScalingFilterMode);
            scalingFilterDropdown.RefreshShownValue();
        }

        if (retroPackDropdown != null && retroPackManager != null)
        {
            int packIdx = retroPackManager.GetPackIndex(retroVideoPipeline.CurrentPackId);
            retroPackDropdown.SetValueWithoutNotify(packIdx);
            retroPackDropdown.RefreshShownValue();
        }
    }

    public void OpenRetroSettings()
    {
        EnsureInitialized();
        SyncUI();

        if (settingsRetroPanel != null)
        {
            LeanTween.cancel(settingsRetroPanel);
            SyncPanelAlignment();
            settingsRetroPanel.SetActive(true);
        }
    }

    public void SyncPanelAlignment()
    {
        if (settingsRetroPanel == null || settingsScreenTransform == null)
        {
            return;
        }

        RectTransform retroRect = settingsRetroPanel.GetComponent<RectTransform>();
        RectTransform screenRect = settingsScreenTransform.GetComponent<RectTransform>();
        if (retroRect != null && screenRect != null)
        {
            retroRect.anchoredPosition = screenRect.anchoredPosition;
        }
        else
        {
            settingsRetroPanel.transform.position = settingsScreenTransform.position;
        }
    }

    public void CloseRetroSettings()
    {
        if (settingsRetroPanel != null)
        {
            LeanTween.cancel(settingsRetroPanel);
            settingsRetroPanel.SetActive(false);
        }
    }

    public bool IsOpen()
    {
        return settingsRetroPanel != null && settingsRetroPanel.activeSelf;
    }

    public bool CloseIfOpen()
    {
        if (!IsOpen())
        {
            return false;
        }

        CloseRetroSettings();
        return true;
    }

    public void OnDeinterlaceChanged(int index)
    {
        if (retroVideoPipeline == null) return;
        DeinterlaceMode mode = (DeinterlaceMode)Mathf.Clamp(index, 0, DeinterlaceKeys.Length - 1);
        retroVideoPipeline.SetDeinterlaceMode(mode);
    }

    public void OnFieldOrderChanged(int index)
    {
        if (retroVideoPipeline == null) return;
        FieldOrderMode mode = (FieldOrderMode)Mathf.Clamp(index, 0, FieldOrderKeys.Length - 1);
        retroVideoPipeline.SetFieldOrderMode(mode);
    }

    public void OnScalingFilterChanged(int index)
    {
        if (retroVideoPipeline == null) return;
        ScalingFilterMode mode = (ScalingFilterMode)Mathf.Clamp(index, 0, ScalingFilterKeys.Length - 1);
        retroVideoPipeline.SetScalingFilterMode(mode);
    }

    public void OnRetroPackChanged(int index)
    {
        if (retroVideoPipeline == null || retroPackManager == null) return;

        IReadOnlyList<RetroPackEntry> packs = retroPackManager.AvailablePacks;
        if (index < 0 || index >= packs.Count)
        {
            return;
        }

        retroVideoPipeline.ApplyRetroPack(packs[index].Id);
    }

    public void OnOpenPacksFolderClicked()
    {
        if (retroPackManager == null) return;
        retroPackManager.Initialize();
        retroPackManager.OpenPacksFolderInExplorer();
    }

    public void OnReloadPacksClicked()
    {
        if (retroPackManager == null) return;

        string activePackId = retroVideoPipeline != null
            ? retroVideoPipeline.CurrentPackId
            : RetroPackManager.NonePackId;

        retroPackManager.Initialize();
        retroPackManager.ReloadPacks();
        RefreshPackDropdownOptions();

        if (retroVideoPipeline != null)
        {
            retroVideoPipeline.ApplyRetroPack(activePackId);
        }

        SyncUI();
    }

    private void RefreshPackDropdownOptions()
    {
        if (retroPackDropdown == null || retroPackManager == null) return;

        retroPackDropdown.options.Clear();
        IReadOnlyList<RetroPackEntry> packs = retroPackManager.AvailablePacks;
        for (int i = 0; i < packs.Count; i++)
        {
            string label = packs[i].IsNone
                ? LocalizationManager.Get("retro.pack_none", "None")
                : packs[i].DisplayName;
            retroPackDropdown.options.Add(new TMP_Dropdown.OptionData(label));
        }

        retroPackDropdown.RefreshShownValue();
    }

    private static void PopulateDropdown(TMP_Dropdown dropdown, string[] keys, string[] fallbacks)
    {
        if (dropdown == null) return;

        int currentValue = dropdown.value;
        dropdown.options.Clear();
        for (int i = 0; i < keys.Length; i++)
        {
            string label = LocalizationManager.Get(keys[i], fallbacks[i]);
            dropdown.options.Add(new TMP_Dropdown.OptionData(label));
        }

        if (dropdown.options.Count > 0)
        {
            dropdown.SetValueWithoutNotify(Mathf.Clamp(currentValue, 0, dropdown.options.Count - 1));
        }
        dropdown.RefreshShownValue();
    }
}
