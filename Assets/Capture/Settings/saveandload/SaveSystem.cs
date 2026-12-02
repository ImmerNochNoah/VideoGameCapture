using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class vgcSettings
{
    public string captureCardName = "No Capture Card";
    public float fps = 60f;
    public string aspectRatio = "16:9";
    public int resolutionHight = 1080;
    public int resolutionWight = 1920;

    public string audioInput = "";
    public string audioOutput = "";
    public float audioVolume = 1f;
    public float audioLatency = 0.08f;
    public float audioBufferSize = 1.0f;
    public bool restartAudio = true;
    public float autoRestartAudioEverySeconds = 1800f;
    public int savedAudioAPI = 0;

    public int lastRangeMode = 0;
    public float lastBrightness = 0f;
    public float lastContrast = 1f;
    public float lastSaturation = 1f;

    public bool settingsOpen = true;
    public bool checkForUpdates = true;
}

public class SaveSystem : MonoBehaviour
{
    private string _filePath;
    private vgcSettings _loadedSettings;
    private bool _isLoaded;

    public bool HasExistingSettingsFile { get; private set; }

    public VideoGameCaptureController vgcc;

    void Start()
    {
        EnsureLoaded();
    }

    private string GetSettingsFilePath()
    {
        if (!string.IsNullOrEmpty(_filePath))
        {
            return _filePath;
        }

        string baseDir = (vgcc != null && !string.IsNullOrEmpty(vgcc.applicationPath))
            ? vgcc.applicationPath
            : Application.persistentDataPath;

        _filePath = Path.Combine(baseDir, "Settings.json");
        return _filePath;
    }

    public void EnsureLoaded()
    {
        if (_isLoaded && _loadedSettings != null)
        {
            return;
        }
        loadSettings();
    }

    public void loadSettings()
    {
        string path = GetSettingsFilePath();
        HasExistingSettingsFile = File.Exists(path);

        if (HasExistingSettingsFile)
        {
            try
            {
                string json = File.ReadAllText(path);
                vgcSettings parsed = JsonUtility.FromJson<vgcSettings>(json);
                if (parsed != null)
                {
                    _loadedSettings = parsed;
                    _isLoaded = true;
                    Debug.Log($"[VGC Settings] Loaded Settings.json from: {path}");
                    return;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[VGC Settings] Failed to parse Settings.json ({ex.Message}). Falling back to defaults.");
            }
        }
        else
        {
            Debug.Log("[VGC Settings] No Settings.json found. Using default settings.");
        }

        _loadedSettings = new vgcSettings();
        _isLoaded = true;
    }

    public void applySettings()
    {
        EnsureLoaded();
        if (vgcc == null || _loadedSettings == null) return;

        Debug.Log("[VGC Settings] Applying saved settings atomically...");

        // 1. Apply Video Capture ONCE (prevents 3x WebCamTexture recreation & VRAM leaks on startup)
        if (vgcc.startCapture != null)
        {
            if (vgcc.startCapture.aspectRatioDropdown != null)
            {
                vgcc.startCapture.aspectRatioDropdown.selectedAspectRatio =
                    string.IsNullOrEmpty(_loadedSettings.aspectRatio) ? "16:9" : _loadedSettings.aspectRatio;
            }

            vgcc.startCapture.ApplyCaptureSettings(
                _loadedSettings.captureCardName,
                _loadedSettings.resolutionWight,
                _loadedSettings.resolutionHight,
                _loadedSettings.fps);
        }

        // 2. Apply Shader Color Settings ONCE
        if (vgcc.colorController != null)
        {
            vgcc.colorController.ApplyColorSettings(
                _loadedSettings.lastRangeMode,
                _loadedSettings.lastBrightness,
                _loadedSettings.lastContrast,
                _loadedSettings.lastSaturation);
        }

        // 3. Apply FMOD Audio Settings ONCE (output device first, then single capture start)
        if (vgcc.audioPureFMOD != null)
        {
            List<string> outputs = vgcc.audioPureFMOD.getOutputSources();
            int outputIndex = !string.IsNullOrEmpty(_loadedSettings.audioOutput)
                ? outputs.IndexOf(_loadedSettings.audioOutput)
                : -1;

            List<string> inputs = vgcc.audioPureFMOD.getAudioSources();
            int inputIndex = (!string.IsNullOrEmpty(_loadedSettings.audioInput) && _loadedSettings.audioInput != "No Audio Input")
                ? inputs.IndexOf(_loadedSettings.audioInput)
                : -1;

            vgcc.audioPureFMOD.ApplyAudioConfig(
                outputIndex,
                inputIndex,
                _loadedSettings.audioLatency,
                _loadedSettings.audioBufferSize,
                _loadedSettings.audioVolume);
        }
    }

    public void saveSettingsToJson()
    {
        EnsureLoaded();
        if (vgcc == null || _loadedSettings == null) return;

        // Save capture settings if a card is active, otherwise preserve resolution/FPS and record "No Capture Card"
        if (vgcc.startCapture != null)
        {
            if (vgcc.startCapture.webCameraTexture != null)
            {
                _loadedSettings.captureCardName = vgcc.startCapture.webCameraTexture.deviceName;
                _loadedSettings.fps = vgcc.startCapture.targetFPSFloat > 0f
                    ? vgcc.startCapture.targetFPSFloat
                    : vgcc.startCapture.webCameraTexture.requestedFPS;
                _loadedSettings.resolutionWight = vgcc.startCapture.webCameraTexture.requestedWidth;
                _loadedSettings.resolutionHight = vgcc.startCapture.webCameraTexture.requestedHeight;
            }
            else
            {
                _loadedSettings.captureCardName = "No Capture Card";
                if (vgcc.startCapture.targetFPSFloat > 0f)
                {
                    _loadedSettings.fps = vgcc.startCapture.targetFPSFloat;
                }
                if (vgcc.startCapture.requestedWidth > 0 && vgcc.startCapture.requestedHeight > 0)
                {
                    _loadedSettings.resolutionWight = vgcc.startCapture.requestedWidth;
                    _loadedSettings.resolutionHight = vgcc.startCapture.requestedHeight;
                }
            }

            if (vgcc.startCapture.aspectRatioDropdown != null)
            {
                _loadedSettings.aspectRatio = vgcc.startCapture.aspectRatioDropdown.selectedAspectRatio;
            }
        }

        if (vgcc.colorController != null)
        {
            _loadedSettings.lastRangeMode = vgcc.colorController.lastRangeMode;
            _loadedSettings.lastContrast = vgcc.colorController.lastContrast;
            _loadedSettings.lastBrightness = vgcc.colorController.lastBrightness;
            _loadedSettings.lastSaturation = vgcc.colorController.lastSaturation;
        }

        if (vgcc.audioPureFMOD != null)
        {
            _loadedSettings.audioLatency = vgcc.audioPureFMOD.targetLatencySeconds;
            _loadedSettings.audioBufferSize = vgcc.audioPureFMOD.bufferSizeSeconds;
            _loadedSettings.audioInput = vgcc.audioPureFMOD.lastUsedAudioSource ?? string.Empty;
            _loadedSettings.audioVolume = vgcc.audioPureFMOD.volume;
            _loadedSettings.audioOutput = vgcc.audioPureFMOD.lastUsedAudioOutput ?? string.Empty;
        }

        _loadedSettings.settingsOpen = vgcc.getSettingsMenuOpen();

        try
        {
            string path = GetSettingsFilePath();
            string json = JsonUtility.ToJson(_loadedSettings);
            File.WriteAllText(path, json);
            HasExistingSettingsFile = true;
            Debug.Log($"[VGC Settings] Saved settings to {path}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[VGC Settings] Failed to write Settings.json: {ex.Message}");
        }
    }

    private void OnApplicationQuit()
    {
        saveSettingsToJson();
    }

    public vgcSettings getSetting()
    {
        EnsureLoaded();
        return _loadedSettings;
    }

    public void setSetting(vgcSettings settings)
    {
        if (settings != null)
        {
            _loadedSettings = settings;
            _isLoaded = true;
        }
    }

    public bool settingsExist()
    {
        return File.Exists(GetSettingsFilePath());
    }
}
