using System;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/*
 * Main orchestrator for VideoGameCapture (VGC).
 * Coordinates deterministic initialization, hotkeys, window management, and UI synchronization.
 */
public class VideoGameCaptureController : MonoBehaviour
{
    public GitHubUpdateChecker updateChecker;

    public AudioSource audioSource;

    public WebCamDevice[] devices;
    public WebCamTexture webCameraTexture;

    public StartCapture startCapture;
    public StartAudio startAudio;
    public AudioPureFMOD audioPureFMOD;
    public CcColorController colorController;

    public ScreenAnimation settingsAnimation;
    public ScreenAnimation screenAnimation;

    public VolumeBarManager volumeBarManager;

    public GameObject settingsMenu;
    public GameObject pauseScreen;

    public float soundVolume = 1f;

    public TextMeshProUGUI selectedAudioText;

    public ScreenshotManager screenshotManager;

    public String applicationPath;

    public SaveSystem saveSystem;

    private Dropdown _captureCardDropdown;
    private ResolutionSettings _resolutionSettings;
    private DropdownFPS _fpsDropdown;
    private DropdownAudioFMOD _audioInputDropdown;
    private DropdownOutputSourcesFMOD _audioOutputDropdown;
    private AudioSettingsManager _audioSettingsManager;
    private ColorSettingsManager _colorSettingsManager;
    private ColorRangeDropdown _colorRangeDropdown;
    private OpenCaptureCardSettingsButton[] _captureCardSettingsButtons;
    private CustomSettingsManager[] _customSettingsManagers;

    void Awake()
    {
        // Disable VSync so minor USB capture frame jitter or 59.94Hz sources never drop Unity from 60 FPS to 30 FPS
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;

        applicationPath = ResolveWritableApplicationPath();
        Debug.Log($"[VGC] Storage Path: {applicationPath}");

        CacheUIComponents();

        if (colorController != null)
        {
            colorController.EnsureMaterialInstance();
        }
    }

    void Start()
    {
        devices = WebCamTexture.devices;

        if (screenshotManager != null)
        {
            screenshotManager.checkIfScreenshotFolderExists();
        }

        InitializeDropdownLists();

        bool hasSavedConfig = false;
        if (saveSystem != null)
        {
            saveSystem.EnsureLoaded();
            hasSavedConfig = saveSystem.HasExistingSettingsFile;
        }

        if (hasSavedConfig && saveSystem != null)
        {
            saveSystem.applySettings();

            vgcSettings cfg = saveSystem.getSetting();
            soundVolume = (audioPureFMOD != null && audioPureFMOD.volume > 0f) ? audioPureFMOD.volume : 1f;

            SyncAllUIControls();
            openSettingsMenu(cfg.settingsOpen);
            ConfigureAutoAudioRestart(cfg.restartAudio, cfg.autoRestartAudioEverySeconds);
        }
        else
        {
            soundVolume = (audioPureFMOD != null && audioPureFMOD.volume > 0f) ? audioPureFMOD.volume : 1f;
            SyncAllUIControls();
            openSettingsMenu(true);

            if (saveSystem != null && saveSystem.getSetting() != null)
            {
                vgcSettings defaults = saveSystem.getSetting();
                ConfigureAutoAudioRestart(defaults.restartAudio, defaults.autoRestartAudioEverySeconds);
            }
        }

        if (updateChecker != null)
        {
            StartCoroutine(updateChecker.CheckForUpdates());
        }
    }

    private void CacheUIComponents()
    {
        _captureCardDropdown = FindFirstObjectByType<Dropdown>(FindObjectsInactive.Include);
        _resolutionSettings = FindFirstObjectByType<ResolutionSettings>(FindObjectsInactive.Include);
        _fpsDropdown = FindFirstObjectByType<DropdownFPS>(FindObjectsInactive.Include);
        _audioInputDropdown = FindFirstObjectByType<DropdownAudioFMOD>(FindObjectsInactive.Include);
        _audioOutputDropdown = FindFirstObjectByType<DropdownOutputSourcesFMOD>(FindObjectsInactive.Include);
        _audioSettingsManager = FindFirstObjectByType<AudioSettingsManager>(FindObjectsInactive.Include);
        _colorSettingsManager = FindFirstObjectByType<ColorSettingsManager>(FindObjectsInactive.Include);
        _colorRangeDropdown = FindFirstObjectByType<ColorRangeDropdown>(FindObjectsInactive.Include);
        _captureCardSettingsButtons = FindObjectsByType<OpenCaptureCardSettingsButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        _customSettingsManagers = FindObjectsByType<CustomSettingsManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    }

    private void InitializeDropdownLists()
    {
        if (_captureCardDropdown != null) _captureCardDropdown.EnsureInitialized();
        if (_resolutionSettings != null) _resolutionSettings.EnsureInitialized();
        if (_fpsDropdown != null) _fpsDropdown.EnsureInitialized();
        if (startCapture != null && startCapture.aspectRatioDropdown != null) startCapture.aspectRatioDropdown.EnsureInitialized();
        if (_audioInputDropdown != null) _audioInputDropdown.EnsureInitialized();
        if (_audioOutputDropdown != null) _audioOutputDropdown.EnsureInitialized();
        if (_colorRangeDropdown != null) _colorRangeDropdown.EnsureInitialized();
    }

    public void SyncAllUIControls()
    {
        SyncVideoUIControls();
        SyncAudioUIControls();
        SyncColorUIControls();
    }

    public void SyncVideoUIControls()
    {
        if (startCapture == null) return;

        string activeDevice = startCapture.webCameraTexture != null ? startCapture.webCameraTexture.deviceName : "No Capture Card";
        if (_captureCardDropdown != null)
        {
            _captureCardDropdown.SyncSelection(activeDevice);
        }
        if (_resolutionSettings != null && startCapture.requestedWidth > 0 && startCapture.requestedHeight > 0)
        {
            _resolutionSettings.SyncSelection(startCapture.requestedWidth, startCapture.requestedHeight);
        }
        if (_fpsDropdown != null && startCapture.targetFPSFloat > 0f)
        {
            _fpsDropdown.SyncSelection(startCapture.targetFPSFloat);
        }
        if (startCapture.aspectRatioDropdown != null)
        {
            startCapture.aspectRatioDropdown.SyncUI(startCapture.aspectRatioDropdown.selectedAspectRatio);
        }
    }

    public void SyncAudioUIControls()
    {
        if (audioPureFMOD == null) return;

        if (_audioInputDropdown != null)
        {
            _audioInputDropdown.SyncSelection(audioPureFMOD.lastUsedAudioSource);
        }
        if (_audioOutputDropdown != null)
        {
            _audioOutputDropdown.SyncSelection(audioPureFMOD.lastUsedAudioOutput);
        }
        if (_audioSettingsManager != null)
        {
            _audioSettingsManager.SyncUI();
        }
    }

    public void SyncColorUIControls()
    {
        if (_colorSettingsManager != null)
        {
            _colorSettingsManager.SyncUI();
        }
        if (_colorRangeDropdown != null)
        {
            _colorRangeDropdown.SyncUI();
        }
    }

    public void ConfigureAutoAudioRestart(bool enabled, float intervalSeconds)
    {
        CancelInvoke(nameof(restartAudio));
        if (enabled)
        {
            float safeInterval = Mathf.Max(30f, intervalSeconds);
            // Delay first automatic restart by safeInterval instead of 0f so startup audio isn't interrupted
            InvokeRepeating(nameof(restartAudio), safeInterval, safeInterval);
            Debug.Log($"[VGC Audio] Auto-restart scheduled every {safeInterval} seconds.");
        }
    }

    private static string ResolveWritableApplicationPath()
    {
        try
        {
            string candidate = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string probeFile = Path.Combine(candidate, ".vgc_write_probe.tmp");
            File.WriteAllText(probeFile, "ok");
            File.Delete(probeFile);
            return candidate;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VGC] Application directory is read-only ({ex.Message}). Using persistentDataPath: {Application.persistentDataPath}");
            return Application.persistentDataPath;
        }
    }

    void Update()
    {
        appKeys();
    }

    void appKeys()
    {
        if (IsTypingInInputField())
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscapePressed();
        }

        if (Input.GetKeyDown(KeyCode.F5))
        {
            changeWindowMode();
        }

        if (Input.GetKeyDown(KeyCode.F9) && screenshotManager != null)
        {
            screenshotManager.takeScreenshot();
        }

        volumeCheck();
    }

    private static bool IsTypingInInputField()
    {
        if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null)
        {
            return false;
        }

        TMP_InputField inputField = EventSystem.current.currentSelectedGameObject.GetComponent<TMP_InputField>();
        return inputField != null && inputField.isFocused;
    }

    private void HandleEscapePressed()
    {
        if (updateChecker != null && updateChecker.updateBox != null && updateChecker.updateBox.activeSelf)
        {
            updateChecker.showUpdateBox(false);
            return;
        }

        bool closedAnySubPanel = false;

        if (_captureCardSettingsButtons != null)
        {
            foreach (OpenCaptureCardSettingsButton btn in _captureCardSettingsButtons)
            {
                if (btn != null && btn.CloseIfOpen())
                {
                    closedAnySubPanel = true;
                }
            }
        }

        if (_customSettingsManagers != null)
        {
            foreach (CustomSettingsManager mgr in _customSettingsManagers)
            {
                if (mgr != null && mgr.CloseIfOpen())
                {
                    closedAnySubPanel = true;
                }
            }
        }

        if (!closedAnySubPanel)
        {
            openSettingsMenu();
        }
    }

    void volumeCheck()
    {
        if (audioPureFMOD == null) return;

        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            changeAudioVolume(audioPureFMOD.volume + 0.10f);
        }

        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            changeAudioVolume(audioPureFMOD.volume - 0.10f);
        }

        if (Input.GetKeyDown(KeyCode.M))
        {
            muteSound();
        }
    }

    public void changeWindowMode()
    {
        if (!Screen.fullScreen)
        {
            Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
            Cursor.visible = getSettingsMenuOpen();
        }
        else
        {
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            Cursor.visible = true;
        }
    }

    public void muteSound()
    {
        if (audioPureFMOD == null) return;

        if (audioPureFMOD.volume > 0.0001f)
        {
            soundVolume = audioPureFMOD.volume;
            audioPureFMOD.SetVolume(0f);
        }
        else
        {
            float restored = soundVolume > 0.0001f ? soundVolume : 0.3f;
            audioPureFMOD.SetVolume(restored);
            soundVolume = audioPureFMOD.volume;
        }

        if (volumeBarManager != null)
        {
            volumeBarManager.updateVolumeBar();
        }
    }

    public void changeAudioVolume(float volume)
    {
        if (audioPureFMOD == null) return;

        audioPureFMOD.SetVolume(volume);
        if (audioPureFMOD.volume > 0.0001f)
        {
            soundVolume = audioPureFMOD.volume;
        }

        if (volumeBarManager != null)
        {
            volumeBarManager.updateVolumeBar();
        }
    }

    public bool getSettingsMenuOpen()
    {
        return settingsMenu != null && settingsMenu.activeSelf;
    }

    public void openSettingsMenu()
    {
        bool show = !getSettingsMenuOpen();
        openSettingsMenu(show);
    }

    public void openSettingsMenu(bool show)
    {
        if (settingsAnimation != null)
        {
            settingsAnimation.show(show);
        }
        Cursor.visible = show || !Screen.fullScreen;
    }

    public void restartAudio()
    {
        if (audioPureFMOD != null)
        {
            audioPureFMOD.RestartAudio();
        }
    }

    public void QuitApplication()
    {
        if (saveSystem != null)
        {
            saveSystem.saveSettingsToJson();
        }
        Application.Quit();
    }

    public float ValidateAndClamp(string input, float min, float max, float defaultValue)
    {
        if (string.IsNullOrEmpty(input)) return defaultValue;

        string sanitizedInput = input.Trim().Replace(',', '.');
        if (float.TryParse(sanitizedInput, NumberStyles.Float, CultureInfo.InvariantCulture, out float result))
        {
            return Mathf.Clamp(result, min, max);
        }

        Debug.LogWarning($"[VGC] Parsing failed for '{sanitizedInput}'. Using default: {defaultValue}");
        return defaultValue;
    }
}
