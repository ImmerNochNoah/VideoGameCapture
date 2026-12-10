using System;

namespace VGC
{
    public enum AspectMode { Auto = 0, Wide16x9 = 1, Classic4x3 = 2 }
    public enum VideoScale { Fit = 0, Fill = 1, Stretch = 2, Integer = 3 }
    public enum VideoFilter { Smooth = 0, Sharp = 1 }
    public enum ColorRange { None = 0, Expand = 1, Compress = 2 }
    public enum PresentationMode { LowLatency = 0, Smooth = 1 }

    /// <summary>
    /// Everything the user can configure. Serialized with JsonUtility, so keep fields public and simple.
    /// Bump <see cref="CurrentVersion"/> and extend <see cref="SettingsStore"/> migration when renaming fields.
    /// </summary>
    [Serializable]
    public class AppSettings
    {
        public const int CurrentVersion = 2;
        public int version = CurrentVersion;

        // Video
        public string captureDevice = "";
        public int captureWidth = 1920;
        public int captureHeight = 1080;
        public int captureFps = 60;
        public int aspectMode = (int)AspectMode.Auto;
        public int scaleMode = (int)VideoScale.Fit;
        public int filterMode = (int)VideoFilter.Smooth;

        // Picture
        public int rangeMode = (int)ColorRange.None;
        public float brightness = 0f;
        public float contrast = 1f;
        public float saturation = 1f;

        // Audio
        public string audioInput = "";
        public string audioInputGuid = "";
        public string audioOutput = "";
        public string audioOutputGuid = "";
        public float volume = 1f;
        public bool muted = false;
        public float latencyMs = 60f;
        public float bufferSeconds = 1f;
        public bool autoRestartAudio = false;
        public float autoRestartMinutes = 30f;

        // Display
        public int presentationMode = (int)PresentationMode.LowLatency;
        public float autoHideSeconds = 2.5f;
        public bool showStats = false;
        public bool fullscreen = false;
        public int windowWidth = 1280;
        public int windowHeight = 720;

        // App
        public bool checkForUpdates = true;

        /// <summary>
        /// Interface size multiplier applied on top of the display's own DPI scaling.
        /// A new field with a default needs no SettingsStore migration: an older
        /// settings.json simply deserialises it to 1.
        /// </summary>
        public float uiScale = 1f;
        public string skippedVersion = "";
        public string screenshotFolder = "";
        public bool onboardingDone = false;

        public void ResetPicture()
        {
            rangeMode = (int)ColorRange.None;
            brightness = 0f;
            contrast = 1f;
            saturation = 1f;
        }
    }

    /// <summary>Shape of the pre-2.0 Settings.json (field names kept verbatim, typos included).</summary>
    [Serializable]
    internal class LegacySettings
    {
        public string captureCardName;
        public float fps;
        public string aspectRatio;
        public int resolutionHight;
        public int resolutionWight;
        public string audioInput = "";
        public string audioOutput = "";
        public float audioVolume = 1f;
        public float audioLatency = 0.08f;
        public float audioBufferSize = 0.5f;
        public int lastRangeMode;
        public float lastBrightness;
        public float lastContrast = 1f;
        public float lastSaturation = 1f;
        public bool checkForUpdates = true;
    }
}
