using System;
using System.IO;
using UnityEngine;

namespace VGC
{
    /// <summary>
    /// Loads and persists <see cref="AppSettings"/> in the per-user data folder.
    /// Writes are debounced (call <see cref="MarkDirty"/> after any change) and atomic
    /// (write to a temp file, then swap), so a crash or kill never loses or corrupts settings.
    /// </summary>
    public sealed class SettingsStore
    {
        const float SaveDelaySeconds = 0.5f;

        public AppSettings Data { get; private set; }
        public string FilePath { get; }
        public string Folder { get; }

        /// <summary>Raised on the main thread after every <see cref="MarkDirty"/>.</summary>
        public event Action Changed;

        bool _dirty;
        float _dirtySince;

        public SettingsStore()
        {
            Folder = Application.persistentDataPath;
            FilePath = Path.Combine(Folder, "settings.json");
            Data = Load();
        }

        public void MarkDirty()
        {
            _dirty = true;
            _dirtySince = Time.unscaledTime;
            Changed?.Invoke();
        }

        /// <summary>Call once per frame.</summary>
        public void Tick()
        {
            if (_dirty && Time.unscaledTime - _dirtySince >= SaveDelaySeconds)
                SaveNow();
        }

        public void SaveNow()
        {
            _dirty = false;
            try
            {
                Directory.CreateDirectory(Folder);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Data, true));
                if (File.Exists(FilePath))
                    File.Replace(tmp, FilePath, null);
                else
                    File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[VGC] Could not save settings to {FilePath}: {e.Message}");
            }
        }

        AppSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var loaded = JsonUtility.FromJson<AppSettings>(File.ReadAllText(FilePath));
                    if (loaded != null)
                        return Sanitize(loaded);
                }

                // First launch of 2.0: pick up the old Settings.json that lived next to the executable.
                string legacyPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Settings.json"));
                if (File.Exists(legacyPath))
                {
                    var migrated = Migrate(JsonUtility.FromJson<LegacySettings>(File.ReadAllText(legacyPath)));
                    Debug.Log($"[VGC] Migrated settings from {legacyPath}");
                    Data = migrated;
                    SaveNow();
                    return migrated;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[VGC] Settings unreadable, using defaults: {e.Message}");
            }
            return new AppSettings();
        }

        static AppSettings Migrate(LegacySettings old)
        {
            var s = new AppSettings();
            if (old == null) return s;

            if (!string.IsNullOrEmpty(old.captureCardName) && old.captureCardName != "No Capture Card")
            {
                s.captureDevice = old.captureCardName;
                s.onboardingDone = true;
            }
            if (old.resolutionWight > 0 && old.resolutionHight > 0)
            {
                s.captureWidth = old.resolutionWight;
                s.captureHeight = old.resolutionHight;
            }
            if (old.fps > 0) s.captureFps = Mathf.RoundToInt(old.fps);
            // "4:9" was the old (mislabelled) 4:3 option; everything else meant "native".
            s.aspectMode = old.aspectRatio == "4:9" ? (int)AspectMode.Classic4x3 : (int)AspectMode.Auto;

            s.audioInput = old.audioInput ?? "";
            s.audioOutput = old.audioOutput ?? "";
            s.volume = old.audioVolume;
            s.latencyMs = old.audioLatency * 1000f;
            s.bufferSeconds = old.audioBufferSize;

            s.rangeMode = old.lastRangeMode;
            s.brightness = old.lastBrightness;
            s.contrast = old.lastContrast;
            s.saturation = old.lastSaturation;
            s.checkForUpdates = old.checkForUpdates;
            return Sanitize(s);
        }

        static AppSettings Sanitize(AppSettings s)
        {
            s.version = AppSettings.CurrentVersion;
            s.captureDevice ??= "";
            s.audioInput ??= "";
            s.audioInputGuid ??= "";
            s.audioOutput ??= "";
            s.audioOutputGuid ??= "";
            s.skippedVersion ??= "";
            s.screenshotFolder ??= "";
            s.captureWidth = Mathf.Clamp(s.captureWidth, 160, 7680);
            s.captureHeight = Mathf.Clamp(s.captureHeight, 120, 4320);
            s.captureFps = Mathf.Clamp(s.captureFps, 1, 240);
            s.aspectMode = Mathf.Clamp(s.aspectMode, 0, 2);
            s.scaleMode = Mathf.Clamp(s.scaleMode, 0, 3);
            s.filterMode = Mathf.Clamp(s.filterMode, 0, 1);
            s.rangeMode = Mathf.Clamp(s.rangeMode, 0, 2);
            s.brightness = Mathf.Clamp(s.brightness, -1f, 1f);
            s.contrast = Mathf.Clamp(s.contrast, 0f, 2f);
            s.saturation = Mathf.Clamp(s.saturation, 0f, 2f);
            s.volume = Mathf.Clamp01(s.volume);
            s.latencyMs = Mathf.Clamp(s.latencyMs, AudioPassthrough.MinLatencyMs, AudioPassthrough.MaxLatencyMs);
            s.bufferSeconds = Mathf.Clamp(s.bufferSeconds, 0.5f, 5f);
            s.autoRestartMinutes = Mathf.Clamp(s.autoRestartMinutes, 1f, 240f);
            s.presentationMode = Mathf.Clamp(s.presentationMode, 0, 1);
            s.autoHideSeconds = Mathf.Clamp(s.autoHideSeconds, 1f, 30f);
            s.windowWidth = Mathf.Max(640, s.windowWidth);
            s.windowHeight = Mathf.Max(360, s.windowHeight);
            return s;
        }
    }
}
