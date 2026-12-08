using TMPro;
using UnityEngine;

/// <summary>
/// Attach to any TMP_Text GameObject to bind it to a localization key.
/// Automatically updates in OnEnable (handling initially inactive panels) and whenever
/// LocalizationManager.OnLanguageChanged fires.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    public string localizationKey;
    public bool enableAutoSize = false;
    public float autoSizeMin = 10f;

    private TMP_Text _tmpText;
    private string _originalFallback;

    private void Awake()
    {
        CacheTextComponent();
    }

    private void OnEnable()
    {
        CacheTextComponent();
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        ApplyLocalization();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    /// <summary>
    /// Updates the key at runtime and immediately refreshes the displayed text.
    /// </summary>
    public void SetKey(string newKey)
    {
        localizationKey = newKey;
        ApplyLocalization();
    }

    public void ApplyLocalization()
    {
        CacheTextComponent();
        if (_tmpText == null || string.IsNullOrEmpty(localizationKey))
        {
            return;
        }

        if (enableAutoSize)
        {
            if (!_tmpText.enableAutoSizing)
            {
                _tmpText.fontSizeMax = _tmpText.fontSize;
                _tmpText.fontSizeMin = Mathf.Min(autoSizeMin, _tmpText.fontSize);
                _tmpText.enableAutoSizing = true;
            }
        }

        _tmpText.text = LocalizationManager.Get(localizationKey, _originalFallback);
    }

    private void HandleLanguageChanged(string _)
    {
        ApplyLocalization();
    }

    private void CacheTextComponent()
    {
        if (_tmpText == null)
        {
            _tmpText = GetComponent<TMP_Text>();
            if (_tmpText != null && _originalFallback == null)
            {
                _originalFallback = _tmpText.text;
            }
        }
    }
}
