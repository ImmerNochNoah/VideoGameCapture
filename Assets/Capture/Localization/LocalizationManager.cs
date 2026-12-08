using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Central runtime localization service for VideoGameCapture (VGC).
/// - Automatically initializes before the first scene loads (works in both FirstLaunch and SampleScene).
/// - Creates the `languages/` folder next to Settings.json and seeds/merges default `en.json`, `de.json`, and `README.txt`.
/// - Discovers any additional community `*.json` language files placed in `languages/`.
/// - Provides a clean C# API for switching languages live without touching FirstLaunch scenes prematurely.
/// </summary>
public static class LocalizationManager
{
    public const string LanguagesFolderName = "languages";
    public const string DefaultLanguageCode = "en";

    [Serializable]
    private class LanguageOnlySettings
    {
        public string language;
    }

    public static event Action<string> OnLanguageChanged;

    private static readonly List<LanguageInfo> _availableLanguages = new List<LanguageInfo>();
    private static readonly Dictionary<string, string> _englishFallback = new Dictionary<string, string>(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> _activeTranslations = new Dictionary<string, string>(StringComparer.Ordinal);

    private static bool _initialized;

    public static string LanguagesFolderPath { get; private set; }
    public static string CurrentLanguageCode { get; private set; } = DefaultLanguageCode;
    public static LanguageInfo CurrentLanguage { get; private set; }
    public static bool HasExplicitLanguageSelection { get; private set; }
    public static IReadOnlyList<LanguageInfo> AvailableLanguages
    {
        get
        {
            EnsureInitialized();
            return _availableLanguages;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInitializeOnStartup()
    {
        Initialize();
    }

    public static void EnsureInitialized()
    {
        if (!_initialized)
        {
            Initialize();
        }
    }

    /// <summary>
    /// Idempotently creates the `languages/` folder, seeds/merges default `en.json` and `de.json`,
    /// scans all available language files, and loads the saved (or default English) language.
    /// </summary>
    public static void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        PopulateBuiltInEnglishFallback();

        string baseDir = VgcConfigPath.ResolveWritableApplicationPath();
        LanguagesFolderPath = Path.Combine(baseDir, LanguagesFolderName);

        EnsureFolderAndDefaultLanguages();
        ScanAvailableLanguages();

        string initialLanguage = TryReadSavedLanguageCode();
        if (string.IsNullOrWhiteSpace(initialLanguage))
        {
            initialLanguage = DefaultLanguageCode;
        }

        ApplyLanguageInternal(initialLanguage, notifyListeners: false, markExplicit: false);
        Debug.Log($"[VGC Localization] Initialized with '{CurrentLanguageCode}' ({_availableLanguages.Count} language(s) in {LanguagesFolderPath}).");
    }

    /// <summary>
    /// Re-scans the `languages/` folder for newly added or edited JSON files and refreshes the active language.
    /// </summary>
    public static void ReloadLanguages()
    {
        EnsureInitialized();
        EnsureFolderAndDefaultLanguages();
        ScanAvailableLanguages();

        string codeToLoad = FindLanguage(CurrentLanguageCode) != null ? CurrentLanguageCode : DefaultLanguageCode;
        ApplyLanguageInternal(codeToLoad, notifyListeners: true, markExplicit: HasExplicitLanguageSelection);
    }

    /// <summary>
    /// Returns all languages discovered in the `languages/` folder.
    /// </summary>
    public static IReadOnlyList<LanguageInfo> GetAvailableLanguages()
    {
        EnsureInitialized();
        return _availableLanguages;
    }

    /// <summary>
    /// Finds a discovered language by code (case-insensitive), or returns null if not found.
    /// </summary>
    public static LanguageInfo FindLanguage(string languageCode)
    {
        EnsureInitialized();
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return null;
        }

        string trimmed = languageCode.Trim();
        for (int i = 0; i < _availableLanguages.Count; i++)
        {
            if (string.Equals(_availableLanguages[i].Code, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return _availableLanguages[i];
            }
        }

        return null;
    }

    /// <summary>
    /// Switches the active UI language immediately and fires <see cref="OnLanguageChanged"/>.
    /// Safe to call during FirstLaunch: when Settings.json does not exist yet, it will NOT
    /// create Settings.json prematurely (avoiding skipping the FirstLaunch wizard on cancel).
    /// </summary>
    public static bool SetLanguage(string languageCode, bool persistIfSettingsExist = true)
    {
        EnsureInitialized();

        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return false;
        }

        LanguageInfo target = FindLanguage(languageCode);
        if (target == null)
        {
            Debug.LogWarning($"[VGC Localization] Language '{languageCode}' not found in {LanguagesFolderPath}. Keeping '{CurrentLanguageCode}'.");
            return false;
        }

        ApplyLanguageInternal(target.Code, notifyListeners: true, markExplicit: true);

        if (persistIfSettingsExist && VgcConfigPath.SettingsFileExists())
        {
            SyncLanguageToActiveSaveSystem();
        }

        return true;
    }

    /// <summary>
    /// Returns the localized string for <paramref name="key"/>, falling back to English,
    /// then <paramref name="fallback"/>, then the key itself.
    /// </summary>
    public static string Get(string key, string fallback = null)
    {
        if (string.IsNullOrEmpty(key))
        {
            return fallback ?? string.Empty;
        }

        EnsureInitialized();

        if (_activeTranslations.TryGetValue(key, out string localized) && !string.IsNullOrEmpty(localized))
        {
            return localized;
        }

        if (_englishFallback.TryGetValue(key, out string english) && !string.IsNullOrEmpty(english))
        {
            return english;
        }

        return !string.IsNullOrEmpty(fallback) ? fallback : key;
    }

    /// <summary>
    /// Retrieves the localized format string for <paramref name="key"/> and safely formats it with <paramref name="args"/>.
    /// Never throws if a community translation contains malformed format placeholders.
    /// </summary>
    public static string Format(string key, params object[] args)
    {
        string template = Get(key);
        if (args == null || args.Length == 0)
        {
            return template;
        }

        try
        {
            return string.Format(CultureInfo.InvariantCulture, template, args);
        }
        catch (FormatException ex)
        {
            Debug.LogWarning($"[VGC Localization] Format error for key '{key}' in '{CurrentLanguageCode}': {ex.Message}");
            if (_englishFallback.TryGetValue(key, out string englishTemplate))
            {
                try
                {
                    return string.Format(CultureInfo.InvariantCulture, englishTemplate, args);
                }
                catch (FormatException)
                {
                    return englishTemplate;
                }
            }
            return template;
        }
    }

    /// <summary>
    /// Opens the runtime `languages/` folder in the OS file explorer.
    /// </summary>
    public static void OpenLanguagesFolderInExplorer()
    {
        EnsureInitialized();
        EnsureFolderAndDefaultLanguages();

        try
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{LanguagesFolderPath}\"",
                UseShellExecute = true
            });
#else
            Application.OpenURL("file://" + LanguagesFolderPath);
#endif
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VGC Localization] Failed to open languages folder with explorer ({ex.Message}). Trying OpenURL fallback.");
            Application.OpenURL("file://" + LanguagesFolderPath);
        }
    }

    private static void PopulateBuiltInEnglishFallback()
    {
        _englishFallback.Clear();
        IReadOnlyList<KeyValuePair<string, string>> en = DefaultLanguageData.GetEnglishEntries();
        for (int i = 0; i < en.Count; i++)
        {
            _englishFallback[en[i].Key] = en[i].Value;
        }
    }

    private static void EnsureFolderAndDefaultLanguages()
    {
        if (string.IsNullOrEmpty(LanguagesFolderPath))
        {
            string baseDir = VgcConfigPath.ResolveWritableApplicationPath();
            LanguagesFolderPath = Path.Combine(baseDir, LanguagesFolderName);
        }

        try
        {
            if (!Directory.Exists(LanguagesFolderPath))
            {
                Directory.CreateDirectory(LanguagesFolderPath);
                Debug.Log($"[VGC Localization] Created languages folder: {LanguagesFolderPath}");
            }

            string readmePath = Path.Combine(LanguagesFolderPath, "README.txt");
            if (!File.Exists(readmePath))
            {
                File.WriteAllText(readmePath, DefaultLanguageData.BuildReadmeContent(), new UTF8Encoding(false));
            }

            SeedOrMergeDefaultLanguage("en.json", DefaultLanguageData.GetEnglishEntries());
            SeedOrMergeDefaultLanguage("de.json", DefaultLanguageData.GetGermanEntries());
        }
        catch (Exception ex)
        {
            Debug.LogError($"[VGC Localization] Failed to initialize languages folder: {ex.Message}");
        }
    }

    private static void SeedOrMergeDefaultLanguage(string fileName, IReadOnlyList<KeyValuePair<string, string>> defaults)
    {
        string path = Path.Combine(LanguagesFolderPath, fileName);

        if (!File.Exists(path))
        {
            string json = LanguageJsonUtility.SerializeOrdered(defaults);
            File.WriteAllText(path, json, new UTF8Encoding(false));
            return;
        }

        try
        {
            string raw = File.ReadAllText(path, Encoding.UTF8);
            List<KeyValuePair<string, string>> existing = LanguageJsonUtility.ParseOrdered(raw);
            var existingKeys = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < existing.Count; i++)
            {
                existingKeys.Add(existing[i].Key);
            }

            bool addedAny = false;
            for (int i = 0; i < defaults.Count; i++)
            {
                if (!existingKeys.Contains(defaults[i].Key))
                {
                    existing.Add(defaults[i]);
                    addedAny = true;
                }
            }

            if (addedAny)
            {
                string mergedJson = LanguageJsonUtility.SerializeOrdered(existing);
                File.WriteAllText(path, mergedJson, new UTF8Encoding(false));
                Debug.Log($"[VGC Localization] Merged missing default keys into {fileName}.");
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VGC Localization] Could not merge '{fileName}' ({ex.Message}). Leaving user file untouched.");
        }
    }

    private static void ScanAvailableLanguages()
    {
        _availableLanguages.Clear();

        if (!string.IsNullOrEmpty(LanguagesFolderPath) && Directory.Exists(LanguagesFolderPath))
        {
            var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                string[] files = Directory.GetFiles(LanguagesFolderPath, "*.json", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < files.Length; i++)
                {
                    string filePath = files[i];
                    if (TryReadLanguageInfo(filePath, out LanguageInfo info) && seenCodes.Add(info.Code))
                    {
                        _availableLanguages.Add(info);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[VGC Localization] Error scanning languages folder: {ex.Message}");
            }
        }

        // Always guarantee at least built-in English & German in-memory if disk access fails completely
        if (_availableLanguages.Count == 0)
        {
            _availableLanguages.Add(new LanguageInfo
            {
                Code = "en",
                DisplayName = "English",
                NativeName = "English",
                Author = "VGC Built-In",
                FilePath = string.Empty
            });
            _availableLanguages.Add(new LanguageInfo
            {
                Code = "de",
                DisplayName = "German",
                NativeName = "Deutsch",
                Author = "VGC Built-In",
                FilePath = string.Empty
            });
        }

        _availableLanguages.Sort(CompareLanguageOrder);
    }

    private static int CompareLanguageOrder(LanguageInfo a, LanguageInfo b)
    {
        int rankA = GetLanguageSortRank(a.Code);
        int rankB = GetLanguageSortRank(b.Code);
        if (rankA != rankB)
        {
            return rankA.CompareTo(rankB);
        }

        return string.Compare(a.NativeName, b.NativeName, StringComparison.OrdinalIgnoreCase);
    }

    private static int GetLanguageSortRank(string code)
    {
        if (string.Equals(code, "en", StringComparison.OrdinalIgnoreCase)) return 0;
        if (string.Equals(code, "de", StringComparison.OrdinalIgnoreCase)) return 1;
        return 2;
    }

    private static bool TryReadLanguageInfo(string filePath, out LanguageInfo info)
    {
        info = null;
        try
        {
            string raw = File.ReadAllText(filePath, Encoding.UTF8);
            List<KeyValuePair<string, string>> entries = LanguageJsonUtility.ParseOrdered(raw);
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < entries.Count; i++)
            {
                map[entries[i].Key] = entries[i].Value;
            }

            string fallbackCode = Path.GetFileNameWithoutExtension(filePath).Trim();
            string code = map.TryGetValue(DefaultLanguageData.MetaCodeKey, out string metaCode) && !string.IsNullOrWhiteSpace(metaCode)
                ? metaCode.Trim()
                : fallbackCode;

            string displayName = map.TryGetValue(DefaultLanguageData.MetaNameKey, out string metaName) && !string.IsNullOrWhiteSpace(metaName)
                ? metaName.Trim()
                : code;

            string nativeName = map.TryGetValue(DefaultLanguageData.MetaNativeNameKey, out string metaNative) && !string.IsNullOrWhiteSpace(metaNative)
                ? metaNative.Trim()
                : displayName;

            string author = map.TryGetValue(DefaultLanguageData.MetaAuthorKey, out string metaAuthor)
                ? metaAuthor.Trim()
                : string.Empty;

            info = new LanguageInfo
            {
                Code = code,
                DisplayName = displayName,
                NativeName = nativeName,
                Author = author,
                FilePath = filePath
            };
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VGC Localization] Skipped invalid language file '{filePath}': {ex.Message}");
            return false;
        }
    }

    private static void ApplyLanguageInternal(string languageCode, bool notifyListeners, bool markExplicit)
    {
        LanguageInfo info = FindLanguage(languageCode) ?? FindLanguage(DefaultLanguageCode) ?? _availableLanguages[0];

        _activeTranslations.Clear();

        // Reload English fallback from en.json on disk if present (so user edits to en.json also apply as fallback)
        LanguageInfo englishInfo = FindLanguage(DefaultLanguageCode);
        if (englishInfo != null && !string.IsNullOrEmpty(englishInfo.FilePath) && File.Exists(englishInfo.FilePath))
        {
            TryMergeFileIntoDictionary(englishInfo.FilePath, _englishFallback);
        }

        if (info != null && !string.IsNullOrEmpty(info.FilePath) && File.Exists(info.FilePath))
        {
            TryMergeFileIntoDictionary(info.FilePath, _activeTranslations);
        }
        else if (info != null && string.Equals(info.Code, "de", StringComparison.OrdinalIgnoreCase))
        {
            IReadOnlyList<KeyValuePair<string, string>> de = DefaultLanguageData.GetGermanEntries();
            for (int i = 0; i < de.Count; i++)
            {
                _activeTranslations[de[i].Key] = de[i].Value;
            }
        }
        else
        {
            foreach (KeyValuePair<string, string> kvp in _englishFallback)
            {
                _activeTranslations[kvp.Key] = kvp.Value;
            }
        }

        CurrentLanguage = info;
        CurrentLanguageCode = info != null ? info.Code : DefaultLanguageCode;
        if (markExplicit)
        {
            HasExplicitLanguageSelection = true;
        }

        if (notifyListeners)
        {
            OnLanguageChanged?.Invoke(CurrentLanguageCode);
        }
    }

    private static void TryMergeFileIntoDictionary(string filePath, Dictionary<string, string> target)
    {
        try
        {
            string raw = File.ReadAllText(filePath, Encoding.UTF8);
            List<KeyValuePair<string, string>> entries = LanguageJsonUtility.ParseOrdered(raw);
            for (int i = 0; i < entries.Count; i++)
            {
                target[entries[i].Key] = entries[i].Value;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VGC Localization] Failed to read '{filePath}': {ex.Message}");
        }
    }

    private static string TryReadSavedLanguageCode()
    {
        try
        {
            string settingsPath = VgcConfigPath.GetSettingsFilePath();
            if (!File.Exists(settingsPath))
            {
                return null;
            }

            string json = File.ReadAllText(settingsPath, Encoding.UTF8);
            LanguageOnlySettings parsed = JsonUtility.FromJson<LanguageOnlySettings>(json);
            return parsed != null ? parsed.language : null;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VGC Localization] Could not read saved language from Settings.json: {ex.Message}");
            return null;
        }
    }

    private static void SyncLanguageToActiveSaveSystem()
    {
        try
        {
            SaveSystem saveSystem = UnityEngine.Object.FindFirstObjectByType<SaveSystem>(FindObjectsInactive.Include);
            if (saveSystem != null && saveSystem.HasExistingSettingsFile)
            {
                vgcSettings cfg = saveSystem.getSetting();
                if (cfg != null)
                {
                    cfg.language = CurrentLanguageCode;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VGC Localization] Could not sync language to SaveSystem: {ex.Message}");
        }
    }
}
