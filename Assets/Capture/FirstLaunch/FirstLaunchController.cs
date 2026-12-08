using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 3-step First Launch setup wizard for VideoGameCapture (VGC).
/// - Checks on Awake whether Settings.json already exists; if so, loads SampleScene immediately.
/// - Step 1: Select Capture Card (WebCamTexture devices)
/// - Step 2: Capture Card Audio (Auto-Detect vs Manual FMOD record driver)
/// - Step 3: Audio Output (Windows Default vs Custom FMOD output driver)
/// Saves Settings.json only upon completion so cancelling mid-wizard re-runs setup next time.
/// </summary>
public class FirstLaunchController : MonoBehaviour
{
    public static bool ForceOpenWizard = false;

    [Header("Scene Navigation")]
    public string mainSceneName = "SampleScene";

    [Header("Header & Step Indicators")]
    public TMP_Text stepCounterText;
    public Image[] stepDots;
    public Sprite activeStepDotSprite;
    public Sprite inactiveStepDotSprite;

    [Header("Step Panels")]
    public GameObject step1VideoPanel;
    public GameObject step2AudioInputPanel;
    public GameObject step3AudioOutputPanel;

    [Header("Step 1 - Capture Card (Video)")]
    public TMP_Dropdown captureCardDropdown;
    public TMP_Text videoStatusText;
    public Button refreshDevicesButton;
    public RawImage videoPreviewImage;
    public TMP_Text videoPreviewPlaceholderText;
    public Toggle videoPreviewToggle;
    public Image videoPreviewCheckboxBg;
    public GameObject videoPreviewCheckmark;

    [Header("Step 2 - Capture Card Audio")]
    public Button audioInputAutoButton;
    public Button audioInputManualButton;
    public GameObject audioInputAutoIcon;
    public GameObject audioInputManualRow;
    public TMP_Dropdown audioInputDropdown;
    public TMP_Text audioInputStatusText;

    [Header("Step 3 - Audio Output")]
    public Button audioOutputDefaultButton;
    public Button audioOutputCustomButton;
    public GameObject audioOutputDefaultIcon;
    public GameObject audioOutputCustomRow;
    public TMP_Dropdown audioOutputDropdown;
    public TMP_Text audioOutputStatusText;

    [Header("Footer Navigation")]
    public Button backButton;
    public Button nextButton;
    public TMP_Text nextButtonLabel;

    [Header("Language Switcher (Footer Left on Step 1)")]
    public GameObject languageButtonsContainer;
    public Button englishLanguageButton;
    public Button germanLanguageButton;

    // VGC Design System Tokens (from SampleScene.unity)
    private static readonly Color AccentRed = new Color(1.000f, 0.271f, 0.333f, 1.0f);       // #FF4555
    private static readonly Color DarkSecondary = new Color(0.146f, 0.154f, 0.160f, 1.0f);   // #252729
    private static readonly Color InactiveDot = new Color(0.800f, 0.800f, 0.808f, 1.0f);     // #CCCCCE
    private static readonly Color TextPrimary = new Color(0.784f, 0.839f, 0.898f, 1.0f);     // #C8D6E5
    private static readonly Color TextWarning = new Color(1.000f, 0.560f, 0.600f, 1.0f);     // soft coral warning
    private static readonly Color InactiveFlagTint = new Color(1.000f, 1.000f, 1.000f, 0.48f);

    private enum PreviewPlaceholderState
    {
        Hidden,
        NoDeviceSelected,
        Connecting,
        Error,
        WaitingForSignal
    }

    private static readonly HashSet<string> NoiseTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "usb", "video", "audio", "capture", "card", "device", "digital", "interface",
        "line", "microphone", "mic", "input", "output", "in", "out", "stereo", "mono",
        "hd", "full", "the", "and", "for", "with", "high", "definition", "speaker", "speakers"
    };

    private int _currentStep;
    private bool _bootedToMainScene;

    private readonly List<string> _videoDevices = new List<string>();
    private readonly List<string> _fmodRecordDrivers = new List<string>();
    private readonly List<string> _fmodOutputDrivers = new List<string>();

    private bool _useAutoAudioInput = true;
    private bool _useDefaultAudioOutput = true;
    private string _autoDetectedAudioInput = string.Empty;
    private string _systemDefaultOutputName = string.Empty;

    private bool _isVideoPreviewEnabled;
    private WebCamTexture _previewWebCam;
    private Coroutine _previewInitCoroutine;
    private Material _previewRoundedMaterial;
    private PreviewPlaceholderState _previewPlaceholderState = PreviewPlaceholderState.Hidden;
    private string _previewConnectingDeviceName = string.Empty;

    void Awake()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        WindowModeHelper.NormalizeBrokenStartupWindowIfNeeded();

        if (!ForceOpenWizard && VgcConfigPath.SettingsFileExists())
        {
            _bootedToMainScene = true;
            Debug.Log("[VGC FirstLaunch] Existing Settings.json detected. Loading main scene...");
            SceneManager.LoadScene(mainSceneName);
            return;
        }

        ForceOpenWizard = false;
        Cursor.visible = true;
    }

    void Start()
    {
        if (_bootedToMainScene) return;

        // If custom active/inactive dot sprites were configured directly in the scene
        // without explicitly assigning the sprite fields, capture them before ShowStep runs.
        if ((activeStepDotSprite == null || inactiveStepDotSprite == null) &&
            stepDots != null && stepDots.Length >= 2 &&
            stepDots[0] != null && stepDots[1] != null &&
            stepDots[0].sprite != stepDots[1].sprite)
        {
            activeStepDotSprite = stepDots[0].sprite;
            inactiveStepDotSprite = stepDots[1].sprite;
        }

        WireButtonListeners();
        LocalizationManager.OnLanguageChanged += OnLanguageChanged;
        UpdateLanguageButtonVisuals();
        ApplyRoundedMaterialToPreview();
        ResetVideoPreviewToHidden();
        RefreshVideoDevices();
        ShowStep(0);

        StartCoroutine(WaitForFmodAndPopulateAudio());
    }

    void OnDisable()
    {
        StopVideoPreview();
    }

    void OnDestroy()
    {
        LocalizationManager.OnLanguageChanged -= OnLanguageChanged;
        StopVideoPreview();
        if (_previewRoundedMaterial != null)
        {
            Destroy(_previewRoundedMaterial);
            _previewRoundedMaterial = null;
        }
    }

    private void WireButtonListeners()
    {
        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(OnBackClicked);
        }

        if (nextButton != null)
        {
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(OnNextClicked);
        }

        if (refreshDevicesButton != null)
        {
            refreshDevicesButton.onClick.RemoveAllListeners();
            refreshDevicesButton.onClick.AddListener(RefreshAllDevices);
        }

        if (audioInputAutoButton != null)
        {
            audioInputAutoButton.onClick.RemoveAllListeners();
            audioInputAutoButton.onClick.AddListener(() => SetAudioInputMode(autoMode: true));
        }

        if (audioInputManualButton != null)
        {
            audioInputManualButton.onClick.RemoveAllListeners();
            audioInputManualButton.onClick.AddListener(() => SetAudioInputMode(autoMode: false));
        }

        if (audioOutputDefaultButton != null)
        {
            audioOutputDefaultButton.onClick.RemoveAllListeners();
            audioOutputDefaultButton.onClick.AddListener(() => SetAudioOutputMode(defaultMode: true));
        }

        if (audioOutputCustomButton != null)
        {
            audioOutputCustomButton.onClick.RemoveAllListeners();
            audioOutputCustomButton.onClick.AddListener(() => SetAudioOutputMode(defaultMode: false));
        }

        if (captureCardDropdown != null)
        {
            captureCardDropdown.onValueChanged.RemoveAllListeners();
            captureCardDropdown.onValueChanged.AddListener(OnCaptureCardDropdownChanged);
        }

        if (videoPreviewToggle != null)
        {
            videoPreviewToggle.onValueChanged.RemoveAllListeners();
            videoPreviewToggle.onValueChanged.AddListener(OnVideoPreviewToggleChanged);
        }

        if (englishLanguageButton != null)
        {
            englishLanguageButton.onClick.RemoveAllListeners();
            englishLanguageButton.onClick.AddListener(() => SelectLanguage("en"));
        }

        if (germanLanguageButton != null)
        {
            germanLanguageButton.onClick.RemoveAllListeners();
            germanLanguageButton.onClick.AddListener(() => SelectLanguage("de"));
        }
    }

    private void SelectLanguage(string languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode)) return;
        LocalizationManager.SetLanguage(languageCode);
    }

    private void OnLanguageChanged(string _)
    {
        UpdateLanguageButtonVisuals();
        RefreshLocalizedDropdownSentinels();
        RefreshDynamicLocalizedTexts();
    }

    private void UpdateLanguageButtonVisuals()
    {
        string current = LocalizationManager.CurrentLanguageCode;
        bool isGerman = string.Equals(current, "de", StringComparison.OrdinalIgnoreCase);

        ApplyFlagButtonVisual(englishLanguageButton, !isGerman);
        ApplyFlagButtonVisual(germanLanguageButton, isGerman);
    }

    private static void ApplyFlagButtonVisual(Button button, bool isActive)
    {
        if (button == null || button.targetGraphic == null) return;
        button.targetGraphic.color = isActive ? Color.white : InactiveFlagTint;
    }

    private void RefreshLocalizedDropdownSentinels()
    {
        if (captureCardDropdown != null && captureCardDropdown.options.Count > 0)
        {
            captureCardDropdown.options[0].text = LocalizationManager.Get("capture.no_capture_card", "No Capture Card");
            captureCardDropdown.RefreshShownValue();
        }

        if (audioInputDropdown != null && audioInputDropdown.options.Count > 0)
        {
            audioInputDropdown.options[0].text = LocalizationManager.Get("audio.no_audio_input", "No Audio Input");
            audioInputDropdown.RefreshShownValue();
        }

        if (audioOutputDropdown != null && _fmodOutputDrivers.Count == 0 && audioOutputDropdown.options.Count > 0)
        {
            audioOutputDropdown.options[0].text = LocalizationManager.Get("audio.default_output", "Default Output");
            audioOutputDropdown.RefreshShownValue();
        }
    }

    private void RefreshDynamicLocalizedTexts()
    {
        if (stepCounterText != null)
        {
            stepCounterText.text = LocalizationManager.Format("firstLaunch.step_counter", _currentStep + 1, 3);
        }

        if (nextButtonLabel != null)
        {
            nextButtonLabel.text = LocalizationManager.Get(_currentStep == 2 ? "firstLaunch.finish" : "firstLaunch.next");
        }

        UpdateVideoStatus();
        RefreshPreviewPlaceholderText();
        UpdateAudioInputStepUI();
        UpdateAudioOutputStepUI();
    }

    private void OnCaptureCardDropdownChanged(int _)
    {
        UpdateVideoStatus();

        if (_isVideoPreviewEnabled && _currentStep == 0)
        {
            StartVideoPreviewForSelectedDevice();
        }
    }

    private void OnVideoPreviewToggleChanged(bool isOn)
    {
        _isVideoPreviewEnabled = isOn;
        UpdatePreviewCheckboxVisual(isOn);

        if (isOn)
        {
            StartVideoPreviewForSelectedDevice();
        }
        else
        {
            StopVideoPreview();
        }
    }

    private void ResetVideoPreviewToHidden()
    {
        _isVideoPreviewEnabled = false;
        if (videoPreviewToggle != null)
        {
            videoPreviewToggle.SetIsOnWithoutNotify(false);
        }

        UpdatePreviewCheckboxVisual(false);
        StopVideoPreview();
    }

    private void UpdatePreviewCheckboxVisual(bool isOn)
    {
        if (videoPreviewCheckboxBg != null)
        {
            videoPreviewCheckboxBg.color = isOn ? AccentRed : DarkSecondary;
        }

        if (videoPreviewCheckmark != null)
        {
            videoPreviewCheckmark.SetActive(isOn);
        }
    }

    private void ApplyRoundedMaterialToPreview()
    {
        if (videoPreviewImage == null) return;

        Shader roundedShader = Shader.Find("UI/RoundedCorners/RoundedCorners");
        if (roundedShader == null) return;

        if (_previewRoundedMaterial == null)
        {
            _previewRoundedMaterial = new Material(roundedShader);
        }

        Rect rect = videoPreviewImage.rectTransform.rect;
        float w = rect.width > 1f ? rect.width : videoPreviewImage.rectTransform.sizeDelta.x;
        float h = rect.height > 1f ? rect.height : videoPreviewImage.rectTransform.sizeDelta.y;
        _previewRoundedMaterial.SetVector("_WidthHeightRadius", new Vector4(w, h, 14f, 0f));
        videoPreviewImage.material = _previewRoundedMaterial;
    }

    private void StartVideoPreviewForSelectedDevice()
    {
        StopVideoPreview(keepPlaceholderText: true);

        string deviceName = GetSelectedVideoDevice();
        if (string.IsNullOrEmpty(deviceName) || deviceName == "No Capture Card")
        {
            if (videoPreviewImage != null)
            {
                videoPreviewImage.enabled = false;
                videoPreviewImage.texture = null;
            }
            SetPreviewPlaceholder(PreviewPlaceholderState.NoDeviceSelected);
            return;
        }

        _previewConnectingDeviceName = deviceName;
        SetPreviewPlaceholder(PreviewPlaceholderState.Connecting);

        try
        {
            _previewWebCam = new WebCamTexture(deviceName, 640, 360, 30);
            _previewWebCam.Play();
            _previewInitCoroutine = StartCoroutine(WaitForPreviewReady());
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VGC FirstLaunch] Failed to start video preview for '{deviceName}': {ex.Message}");
            StopVideoPreview(keepPlaceholderText: true);
            SetPreviewPlaceholder(PreviewPlaceholderState.Error);
        }
    }

    private IEnumerator WaitForPreviewReady()
    {
        float elapsed = 0f;
        bool showedWaitingHint = false;

        while (_previewWebCam != null && _isVideoPreviewEnabled)
        {
            if (_previewWebCam.width > 16 && _previewWebCam.height > 16)
            {
                if (videoPreviewImage != null)
                {
                    ApplyRoundedMaterialToPreview();
                    videoPreviewImage.texture = _previewWebCam;
                    videoPreviewImage.uvRect = _previewWebCam.videoVerticallyMirrored
                        ? new Rect(0f, 1f, 1f, -1f)
                        : new Rect(0f, 0f, 1f, 1f);
                    videoPreviewImage.enabled = true;
                }

                if (videoPreviewPlaceholderText != null)
                {
                    videoPreviewPlaceholderText.gameObject.SetActive(false);
                }

                _previewInitCoroutine = null;
                yield break;
            }

            elapsed += Time.unscaledDeltaTime;
            if (!showedWaitingHint && elapsed >= 3.5f)
            {
                showedWaitingHint = true;
                SetPreviewPlaceholder(PreviewPlaceholderState.WaitingForSignal);
            }

            yield return null;
        }

        _previewInitCoroutine = null;
    }

    private void StopVideoPreview(bool keepPlaceholderText = false)
    {
        if (_previewInitCoroutine != null)
        {
            StopCoroutine(_previewInitCoroutine);
            _previewInitCoroutine = null;
        }

        if (_previewWebCam != null)
        {
            if (_previewWebCam.isPlaying)
            {
                _previewWebCam.Stop();
            }
            Destroy(_previewWebCam);
            _previewWebCam = null;
        }

        if (videoPreviewImage != null)
        {
            videoPreviewImage.texture = null;
            videoPreviewImage.enabled = false;
        }

        if (!keepPlaceholderText)
        {
            SetPreviewPlaceholder(PreviewPlaceholderState.Hidden);
        }
    }

    private void SetPreviewPlaceholder(PreviewPlaceholderState state)
    {
        _previewPlaceholderState = state;
        if (videoPreviewPlaceholderText != null)
        {
            videoPreviewPlaceholderText.gameObject.SetActive(true);
        }
        RefreshPreviewPlaceholderText();
    }

    private void RefreshPreviewPlaceholderText()
    {
        if (videoPreviewPlaceholderText == null || !videoPreviewPlaceholderText.gameObject.activeSelf)
        {
            return;
        }

        switch (_previewPlaceholderState)
        {
            case PreviewPlaceholderState.NoDeviceSelected:
                videoPreviewPlaceholderText.color = TextPrimary;
                videoPreviewPlaceholderText.text = LocalizationManager.Get("firstLaunch.video.preview_none");
                break;
            case PreviewPlaceholderState.Connecting:
                videoPreviewPlaceholderText.color = TextPrimary;
                videoPreviewPlaceholderText.text = LocalizationManager.Format("firstLaunch.video.preview_connecting", _previewConnectingDeviceName);
                break;
            case PreviewPlaceholderState.Error:
                videoPreviewPlaceholderText.color = TextWarning;
                videoPreviewPlaceholderText.text = LocalizationManager.Get("firstLaunch.video.preview_error");
                break;
            case PreviewPlaceholderState.WaitingForSignal:
                videoPreviewPlaceholderText.color = TextWarning;
                videoPreviewPlaceholderText.text = LocalizationManager.Get("firstLaunch.video.preview_waiting");
                break;
            default:
                videoPreviewPlaceholderText.color = TextPrimary;
                videoPreviewPlaceholderText.text = LocalizationManager.Get("firstLaunch.video.preview_hidden");
                break;
        }
    }

    public void RefreshAllDevices()
    {
        RefreshVideoDevices();
        RefreshFmodAudioDevices();

        if (_currentStep == 0 && _isVideoPreviewEnabled)
        {
            StartVideoPreviewForSelectedDevice();
        }
        else if (_currentStep == 1)
        {
            UpdateAudioInputStepUI();
        }
        else if (_currentStep == 2)
        {
            UpdateAudioOutputStepUI();
        }
    }

    private void RefreshVideoDevices()
    {
        string previousSelection = GetSelectedVideoDevice();

        _videoDevices.Clear();
        _videoDevices.Add("No Capture Card");

        WebCamDevice[] devices = WebCamTexture.devices;
        for (int i = 0; i < devices.Length; i++)
        {
            if (!string.IsNullOrEmpty(devices[i].name))
            {
                _videoDevices.Add(devices[i].name);
            }
        }

        if (captureCardDropdown != null)
        {
            List<string> displayOptions = new List<string>(_videoDevices.Count)
            {
                LocalizationManager.Get("capture.no_capture_card", "No Capture Card")
            };
            for (int i = 1; i < _videoDevices.Count; i++)
            {
                displayOptions.Add(_videoDevices[i]);
            }

            captureCardDropdown.ClearOptions();
            captureCardDropdown.AddOptions(displayOptions);

            int targetIndex = 0;
            if (!string.IsNullOrEmpty(previousSelection) && previousSelection != "No Capture Card")
            {
                int prevIdx = _videoDevices.IndexOf(previousSelection);
                if (prevIdx > 0) targetIndex = prevIdx;
            }
            else if (_videoDevices.Count > 1)
            {
                // Pre-select the first detected capture card for convenience
                targetIndex = 1;
            }

            captureCardDropdown.SetValueWithoutNotify(targetIndex);
            captureCardDropdown.RefreshShownValue();
        }

        UpdateVideoStatus();
    }

    private void UpdateVideoStatus()
    {
        if (videoStatusText == null) return;

        int foundCount = Mathf.Max(0, _videoDevices.Count - 1);
        if (foundCount == 0)
        {
            videoStatusText.color = TextWarning;
            videoStatusText.text = LocalizationManager.Get("firstLaunch.video.status_none");
        }
        else if (foundCount == 1)
        {
            videoStatusText.color = TextPrimary;
            videoStatusText.text = LocalizationManager.Get("firstLaunch.video.status_one");
        }
        else
        {
            videoStatusText.color = TextPrimary;
            videoStatusText.text = LocalizationManager.Format("firstLaunch.video.status_many", foundCount);
        }
    }

    private IEnumerator WaitForFmodAndPopulateAudio()
    {
        float timeout = 5f;
        float elapsed = 0f;

        while (!FMODUnity.RuntimeManager.IsInitialized && elapsed < timeout)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        RefreshFmodAudioDevices();

        if (_currentStep == 1)
        {
            UpdateAudioInputStepUI();
        }
        else if (_currentStep == 2)
        {
            UpdateAudioOutputStepUI();
        }
    }

    private void RefreshFmodAudioDevices()
    {
        _fmodRecordDrivers.Clear();
        _fmodOutputDrivers.Clear();
        _systemDefaultOutputName = string.Empty;

        if (!FMODUnity.RuntimeManager.IsInitialized)
        {
            Debug.LogWarning("[VGC FirstLaunch] FMOD RuntimeManager is not initialized yet.");
            return;
        }

        FMOD.System coreSystem = FMODUnity.RuntimeManager.CoreSystem;

        // Record drivers (Capture Card Audio inputs)
        if (coreSystem.getRecordNumDrivers(out int numRecordDrivers, out _) == FMOD.RESULT.OK)
        {
            for (int i = 0; i < numRecordDrivers; i++)
            {
                if (coreSystem.getRecordDriverInfo(i, out string name, 256, out _, out _, out _, out _, out _) == FMOD.RESULT.OK)
                {
                    _fmodRecordDrivers.Add(name);
                }
            }
        }

        if (audioInputDropdown != null)
        {
            List<string> inputOptions = new List<string> { LocalizationManager.Get("audio.no_audio_input", "No Audio Input") };
            inputOptions.AddRange(_fmodRecordDrivers);
            audioInputDropdown.ClearOptions();
            audioInputDropdown.AddOptions(inputOptions);
            audioInputDropdown.SetValueWithoutNotify(0);
            audioInputDropdown.RefreshShownValue();
        }

        // Output drivers (Speakers / Headphones)
        if (coreSystem.getNumDrivers(out int numDrivers) == FMOD.RESULT.OK)
        {
            for (int i = 0; i < numDrivers; i++)
            {
                if (coreSystem.getDriverInfo(i, out string name, 256, out _, out _, out _, out _) == FMOD.RESULT.OK)
                {
                    _fmodOutputDrivers.Add(name);
                }
            }
        }

        int defaultDriverIndex = 0;
        if (coreSystem.getDriver(out int currentDriver) == FMOD.RESULT.OK &&
            currentDriver >= 0 && currentDriver < _fmodOutputDrivers.Count)
        {
            defaultDriverIndex = currentDriver;
            _systemDefaultOutputName = _fmodOutputDrivers[currentDriver];
        }
        else if (_fmodOutputDrivers.Count > 0)
        {
            _systemDefaultOutputName = _fmodOutputDrivers[0];
        }

        if (audioOutputDropdown != null)
        {
            audioOutputDropdown.ClearOptions();
            if (_fmodOutputDrivers.Count > 0)
            {
                audioOutputDropdown.AddOptions(_fmodOutputDrivers);
                audioOutputDropdown.SetValueWithoutNotify(defaultDriverIndex);
            }
            else
            {
                audioOutputDropdown.AddOptions(new List<string> { LocalizationManager.Get("audio.default_output", "Default Output") });
                audioOutputDropdown.SetValueWithoutNotify(0);
            }
            audioOutputDropdown.RefreshShownValue();
        }
    }

    private void ShowStep(int stepIndex)
    {
        _currentStep = Mathf.Clamp(stepIndex, 0, 2);

        if (_currentStep != 0)
        {
            ResetVideoPreviewToHidden();
        }

        if (step1VideoPanel != null) step1VideoPanel.SetActive(_currentStep == 0);
        if (step2AudioInputPanel != null) step2AudioInputPanel.SetActive(_currentStep == 1);
        if (step3AudioOutputPanel != null) step3AudioOutputPanel.SetActive(_currentStep == 2);

        if (stepCounterText != null)
        {
            stepCounterText.text = LocalizationManager.Format("firstLaunch.step_counter", _currentStep + 1, 3);
        }

        if (stepDots != null)
        {
            for (int i = 0; i < stepDots.Length; i++)
            {
                if (stepDots[i] != null)
                {
                    bool isActive = i <= _currentStep;
                    if (activeStepDotSprite != null && inactiveStepDotSprite != null)
                    {
                        stepDots[i].sprite = isActive ? activeStepDotSprite : inactiveStepDotSprite;
                        stepDots[i].color = isActive ? Color.white : InactiveDot;
                    }
                    else
                    {
                        stepDots[i].color = isActive ? AccentRed : InactiveDot;
                    }
                }
            }
        }

        if (backButton != null)
        {
            backButton.gameObject.SetActive(_currentStep > 0);
        }

        if (languageButtonsContainer != null)
        {
            languageButtonsContainer.SetActive(_currentStep == 0);
        }

        if (nextButtonLabel != null)
        {
            nextButtonLabel.text = LocalizationManager.Get(_currentStep == 2 ? "firstLaunch.finish" : "firstLaunch.next");
        }

        if (_currentStep == 1)
        {
            UpdateAudioInputStepUI();
        }
        else if (_currentStep == 2)
        {
            UpdateAudioOutputStepUI();
        }
    }

    private void OnBackClicked()
    {
        if (_currentStep > 0)
        {
            ShowStep(_currentStep - 1);
        }
    }

    private void OnNextClicked()
    {
        if (_currentStep < 2)
        {
            ShowStep(_currentStep + 1);
        }
        else
        {
            CompleteSetupAndLaunchMainScene();
        }
    }

    private void SetAudioInputMode(bool autoMode)
    {
        _useAutoAudioInput = autoMode;
        UpdateAudioInputStepUI();
    }

    private void UpdateAudioInputStepUI()
    {
        ApplyToggleButtonColor(audioInputAutoButton, _useAutoAudioInput);
        ApplyToggleButtonColor(audioInputManualButton, !_useAutoAudioInput);

        string selectedVideo = GetSelectedVideoDevice();
        bool matched = TryAutoDetectCaptureCardAudio(selectedVideo, out _autoDetectedAudioInput);

        if (_useAutoAudioInput)
        {
            if (matched)
            {
                if (audioInputManualRow != null) audioInputManualRow.SetActive(false);
                if (audioInputAutoIcon != null) audioInputAutoIcon.SetActive(true);
                if (audioInputStatusText != null)
                {
                    audioInputStatusText.color = TextPrimary;
                    audioInputStatusText.text = LocalizationManager.Format("firstLaunch.audio_in.detected", _autoDetectedAudioInput);
                }
                PreselectAudioInputDropdown(_autoDetectedAudioInput);
            }
            else
            {
                // Fallback: never leave the user stuck if auto-detect finds no matching device
                if (audioInputManualRow != null) audioInputManualRow.SetActive(true);
                if (audioInputAutoIcon != null) audioInputAutoIcon.SetActive(false);
                if (audioInputStatusText != null)
                {
                    audioInputStatusText.color = TextWarning;
                    audioInputStatusText.text = LocalizationManager.Get("firstLaunch.audio_in.auto_failed");
                }
            }
        }
        else
        {
            if (audioInputManualRow != null) audioInputManualRow.SetActive(true);
            if (audioInputAutoIcon != null) audioInputAutoIcon.SetActive(false);
            if (matched && audioInputDropdown != null && audioInputDropdown.value == 0)
            {
                PreselectAudioInputDropdown(_autoDetectedAudioInput);
            }

            if (audioInputStatusText != null)
            {
                audioInputStatusText.color = TextPrimary;
                audioInputStatusText.text = LocalizationManager.Get("firstLaunch.audio_in.manual_hint");
            }
        }
    }

    private void PreselectAudioInputDropdown(string driverName)
    {
        if (audioInputDropdown == null || string.IsNullOrEmpty(driverName)) return;

        int fmodIndex = _fmodRecordDrivers.IndexOf(driverName);
        if (fmodIndex >= 0 && (fmodIndex + 1) < audioInputDropdown.options.Count)
        {
            audioInputDropdown.SetValueWithoutNotify(fmodIndex + 1);
            audioInputDropdown.RefreshShownValue();
        }
    }

    private void SetAudioOutputMode(bool defaultMode)
    {
        _useDefaultAudioOutput = defaultMode;
        UpdateAudioOutputStepUI();
    }

    private void UpdateAudioOutputStepUI()
    {
        ApplyToggleButtonColor(audioOutputDefaultButton, _useDefaultAudioOutput);
        ApplyToggleButtonColor(audioOutputCustomButton, !_useDefaultAudioOutput);

        if (audioOutputCustomRow != null)
        {
            audioOutputCustomRow.SetActive(!_useDefaultAudioOutput);
        }

        if (audioOutputDefaultIcon != null)
        {
            audioOutputDefaultIcon.SetActive(_useDefaultAudioOutput);
        }

        if (audioOutputStatusText != null)
        {
            audioOutputStatusText.color = TextPrimary;
            if (_useDefaultAudioOutput)
            {
                string displayName = string.IsNullOrEmpty(_systemDefaultOutputName)
                    ? LocalizationManager.Get("firstLaunch.audio_out.system_default")
                    : _systemDefaultOutputName;
                audioOutputStatusText.text = LocalizationManager.Format("firstLaunch.audio_out.using_default", displayName);
            }
            else
            {
                audioOutputStatusText.text = LocalizationManager.Get("firstLaunch.audio_out.custom_hint");
            }
        }
    }

    private static void ApplyToggleButtonColor(Button button, bool isActive)
    {
        if (button == null || button.targetGraphic == null) return;
        button.targetGraphic.color = isActive ? AccentRed : DarkSecondary;
    }

    private string GetSelectedVideoDevice()
    {
        if (captureCardDropdown == null || _videoDevices.Count == 0)
        {
            return "No Capture Card";
        }

        int idx = Mathf.Clamp(captureCardDropdown.value, 0, _videoDevices.Count - 1);
        return _videoDevices[idx];
    }

    private string GetResolvedAudioInput()
    {
        if (_useAutoAudioInput && !string.IsNullOrEmpty(_autoDetectedAudioInput))
        {
            return _autoDetectedAudioInput;
        }

        if (audioInputDropdown == null || audioInputDropdown.options.Count == 0 || audioInputDropdown.value <= 0)
        {
            return "No Audio Input";
        }

        int driverIdx = audioInputDropdown.value - 1;
        if (driverIdx >= 0 && driverIdx < _fmodRecordDrivers.Count)
        {
            return _fmodRecordDrivers[driverIdx];
        }

        return "No Audio Input";
    }

    private string GetResolvedAudioOutput()
    {
        if (_useDefaultAudioOutput)
        {
            return _systemDefaultOutputName ?? string.Empty;
        }

        if (audioOutputDropdown == null || _fmodOutputDrivers.Count == 0)
        {
            return _systemDefaultOutputName ?? string.Empty;
        }

        int idx = Mathf.Clamp(audioOutputDropdown.value, 0, _fmodOutputDrivers.Count - 1);
        return _fmodOutputDrivers[idx];
    }

    /// <summary>
    /// Matches a DirectShow/WebCamTexture video device name against FMOD WASAPI record driver names.
    /// </summary>
    private bool TryAutoDetectCaptureCardAudio(string videoDeviceName, out string matchedDriver)
    {
        matchedDriver = string.Empty;
        if (string.IsNullOrWhiteSpace(videoDeviceName) ||
            videoDeviceName == "No Capture Card" ||
            _fmodRecordDrivers.Count == 0)
        {
            return false;
        }

        string normalizedVideo = videoDeviceName.Trim();

        // 1. Direct substring match (e.g. "4K60 Pro MK.2" inside "Digital Audio Interface (4K60 Pro MK.2)")
        foreach (string driver in _fmodRecordDrivers)
        {
            if (driver.IndexOf(normalizedVideo, StringComparison.OrdinalIgnoreCase) >= 0 ||
                normalizedVideo.IndexOf(driver, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                matchedDriver = driver;
                return true;
            }
        }

        // 2. Token-based scoring
        List<string> videoTokens = ExtractMeaningfulTokens(normalizedVideo);
        if (videoTokens.Count == 0)
        {
            return false;
        }

        int bestScore = 0;
        string bestDriver = string.Empty;

        foreach (string driver in _fmodRecordDrivers)
        {
            List<string> driverTokens = ExtractMeaningfulTokens(driver);
            int score = 0;

            foreach (string token in videoTokens)
            {
                if (driverTokens.Any(dt => string.Equals(dt, token, StringComparison.OrdinalIgnoreCase)))
                {
                    score += token.Length >= 4 ? 3 : 2;
                }
                else if (driver.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    score += 1;
                }
            }

            // Tie-breaker: prefer capture-style WASAPI names over generic voice microphones
            if (score > 0)
            {
                if (driver.IndexOf("digital audio", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    driver.IndexOf("hdmi", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    driver.IndexOf("capture", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    driver.IndexOf("line", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    score += 1;
                }
            }

            if (score > bestScore)
            {
                bestScore = score;
                bestDriver = driver;
            }
        }

        if (bestScore >= 3)
        {
            matchedDriver = bestDriver;
            return true;
        }

        return false;
    }

    private static List<string> ExtractMeaningfulTokens(string input)
    {
        return Regex.Split(input, @"[^a-zA-Z0-9]+")
            .Where(t => t.Length >= 2 && !NoiseTokens.Contains(t))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private void CompleteSetupAndLaunchMainScene()
    {
        StopVideoPreview();

        string selectedVideo = GetSelectedVideoDevice();
        string selectedAudioInput = GetResolvedAudioInput();
        string selectedAudioOutput = GetResolvedAudioOutput();

        bool hasVideo = !string.IsNullOrEmpty(selectedVideo) && selectedVideo != "No Capture Card";
        bool hasAudio = !string.IsNullOrEmpty(selectedAudioInput) && selectedAudioInput != "No Audio Input";

        vgcSettings settings = new vgcSettings
        {
            captureCardName = selectedVideo,
            audioInput = selectedAudioInput,
            audioOutput = selectedAudioOutput,
            language = LocalizationManager.CurrentLanguageCode,
            // Close settings menu automatically when both video and audio are configured
            settingsOpen = !(hasVideo && hasAudio)
        };

        try
        {
            string path = VgcConfigPath.GetSettingsFilePath();
            string json = JsonUtility.ToJson(settings);
            File.WriteAllText(path, json);
            Debug.Log($"[VGC FirstLaunch] Saved initial Settings.json to {path} (Video='{selectedVideo}', AudioIn='{selectedAudioInput}', AudioOut='{selectedAudioOutput}', settingsOpen={settings.settingsOpen})");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[VGC FirstLaunch] Failed to write Settings.json: {ex.Message}");
        }

        SceneManager.LoadScene(mainSceneName);
    }
}
