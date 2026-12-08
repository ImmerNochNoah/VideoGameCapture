using Nobi.UiRoundedCorners;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor builder that populates Assets/Scenes/FirstLaunch.unity
/// with the 3-step VGC First Launch Wizard matching SampleScene.unity's exact design tokens.
/// Clones the polished CaptureCardsMenu directly from SampleScene.unity so all dropdowns
/// inherit the exact rounded corners, shadows, radio checkmarks, and scrollbar styling.
/// Run via top menu: VGC -> Build FirstLaunch UI
/// </summary>
public static class FirstLaunchSceneBuilder
{
    private const string FirstLaunchScenePath = "Assets/Scenes/FirstLaunch.unity";
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    // VGC Design System Palette (extracted from SampleScene.unity)
    private static readonly Color AccentRed = new Color(1.000f, 0.271f, 0.333f, 1.0f);         // #FF4555
    private static readonly Color CardSurface = new Color(0.208f, 0.231f, 0.247f, 1.0f);       // #353B3F
    private static readonly Color BarSurface = new Color(0.255f, 0.271f, 0.282f, 1.0f);        // #414548
    private static readonly Color DarkSecondary = new Color(0.146f, 0.154f, 0.160f, 1.0f);     // #252729
    private static readonly Color BackdropBase = new Color(0.118f, 0.141f, 0.157f, 1.0f);      // #1E2428
    private static readonly Color DropdownTemplateBg = new Color(0.306f, 0.322f, 0.333f, 1.0f);// #4E5255
    private static readonly Color InactiveDotColor = new Color(0.800f, 0.800f, 0.808f, 1.0f);  // #CCCCCE
    private static readonly Color TextPrimary = new Color(0.784f, 0.839f, 0.898f, 1.0f);       // #C8D6E5
    private static readonly Color TextWhite = Color.white;                                     // #FFFFFF

    private const float CardCornerRadius = 25f;

    [MenuItem("VGC/Build FirstLaunch UI")]
    public static void BuildFirstLaunchUI()
    {
        if (!System.IO.File.Exists(FirstLaunchScenePath))
        {
            ShowDialogIfInteractive("VGC Builder", $"Scene not found at {FirstLaunchScenePath}.");
            return;
        }

        if (!System.IO.File.Exists(SampleScenePath))
        {
            ShowDialogIfInteractive("VGC Builder", $"SampleScene not found at {SampleScenePath}.");
            return;
        }

        Scene firstLaunchScene = EditorSceneManager.OpenScene(FirstLaunchScenePath, OpenSceneMode.Single);
        Scene sampleScene = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Additive);

        try
        {
            GameObject captureCardsTemplate = FindObjectInScene(sampleScene, "CaptureCardsMenu");
            if (captureCardsTemplate == null)
            {
                ShowDialogIfInteractive("VGC Builder", "Could not find 'CaptureCardsMenu' in SampleScene.unity.");
                return;
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Sprite backdropSprite = LoadFirstSpriteAtPath("Assets/Capture/Images/no signal.jpg");
            Sprite activeDotSprite = LoadFirstSpriteAtPath("Assets/Capture/Images/button_BG 1.png");
            Sprite inactiveDotSprite = LoadFirstSpriteAtPath("Assets/Capture/Images/button_BG3.png");
            Sprite gamepadIcon = LoadFirstSpriteAtPath("Assets/Capture/Images/gamepad (2).png");
            Sprite audioIcon = LoadFirstSpriteAtPath("Assets/Capture/Images/wave-sound.png");
            Sprite headphonesIcon = LoadFirstSpriteAtPath("Assets/Capture/Images/headphones.png");
            Sprite enFlagSprite = LoadFirstSpriteAtPath("Assets/Capture/Images/Languages/en.png");
            Sprite deFlagSprite = LoadFirstSpriteAtPath("Assets/Capture/Images/Languages/de.png");

            SceneManager.SetActiveScene(firstLaunchScene);

            EnsureCameraAndFmodListener(firstLaunchScene);
            EnsureEventSystem(firstLaunchScene);

            // Remove previous builder output if re-running
            GameObject existingCanvas = FindObjectInScene(firstLaunchScene, "FirstLaunchCanvas");
            if (existingCanvas != null)
            {
                Object.DestroyImmediate(existingCanvas);
            }

            // 1. Canvas (1920x1080 ScaleWithScreenSize)
            GameObject canvasGo = new GameObject("FirstLaunchCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(canvasGo, firstLaunchScene);

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            FirstLaunchController controller = canvasGo.AddComponent<FirstLaunchController>();

            // 2. Full-Screen Dark Backdrop (uses VGC default "no signal" background image)
            GameObject backdrop = CreatePanel("Backdrop", canvasGo.transform, backdropSprite != null ? Color.white : BackdropBase);
            StretchFull(backdrop.GetComponent<RectTransform>());
            if (backdropSprite != null)
            {
                Image backdropImg = backdrop.GetComponent<Image>();
                backdropImg.sprite = backdropSprite;
                backdropImg.type = Image.Type.Simple;
                backdropImg.preserveAspect = false;
            }

            // 3. Centered Wizard Card container (no background image behind Header/Footer corners)
            GameObject card = new GameObject("WizardCard", typeof(RectTransform));
            card.transform.SetParent(canvasGo.transform, false);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(940f, 780f);
            cardRt.anchoredPosition = Vector2.zero;

            // Card middle body surface between HeaderBar and FooterBar (1px underlap prevents subpixel seams,
            // while staying well clear of the 25px rounded outer corners on HeaderBar & FooterBar)
            GameObject cardBody = CreatePanel("CardBody", card.transform, CardSurface);
            RectTransform cardBodyRt = cardBody.GetComponent<RectTransform>();
            cardBodyRt.anchorMin = Vector2.zero;
            cardBodyRt.anchorMax = Vector2.one;
            cardBodyRt.offsetMin = new Vector2(0f, 83f);
            cardBodyRt.offsetMax = new Vector2(0f, -83f);

            // 4. Header Bar (top-left & top-right rounded 25px: X=TL, Y=TR, Z=BR, W=BL)
            GameObject header = CreatePanel("HeaderBar", card.transform, BarSurface);
            RectTransform headerRt = header.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.sizeDelta = new Vector2(0f, 84f);
            headerRt.anchoredPosition = Vector2.zero;
            AddIndependentRoundedCorners(header, new Vector4(CardCornerRadius, CardCornerRadius, 0f, 0f));

            TMP_Text brandTitle = CreateText("Title", header.transform, "VideoGameCapture Setup", font, 26f, FontStyles.Bold, TextWhite, TextAlignmentOptions.MidlineLeft);
            RectTransform brandRt = brandTitle.rectTransform;
            brandRt.anchorMin = new Vector2(0f, 0f);
            brandRt.anchorMax = new Vector2(0.6f, 1f);
            brandRt.offsetMin = new Vector2(36f, 0f);
            brandRt.offsetMax = Vector2.zero;
            AttachLocalizedText(brandTitle, "firstLaunch.title", enableAutoSize: true, minSize: 18f);

            TMP_Text stepCounter = CreateText("StepCounter", header.transform, "Step 1 of 3", font, 18f, FontStyles.Normal, TextPrimary, TextAlignmentOptions.MidlineRight);
            RectTransform counterRt = stepCounter.rectTransform;
            counterRt.anchorMin = new Vector2(0.6f, 0f);
            counterRt.anchorMax = new Vector2(1f, 1f);
            counterRt.offsetMin = Vector2.zero;
            counterRt.offsetMax = new Vector2(-120f, 0f);
            controller.stepCounterText = stepCounter;

            // Step Indicator Dots (3 circles: red active sprite + light gray inactive sprite)
            Image[] dots = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject dotGo = new GameObject($"StepDot_{i + 1}", typeof(RectTransform), typeof(Image));
                dotGo.transform.SetParent(header.transform, false);
                RectTransform dotRt = dotGo.GetComponent<RectTransform>();
                dotRt.anchorMin = new Vector2(1f, 0.5f);
                dotRt.anchorMax = new Vector2(1f, 0.5f);
                dotRt.pivot = new Vector2(0.5f, 0.5f);
                dotRt.sizeDelta = new Vector2(14f, 14f);
                dotRt.anchoredPosition = new Vector2(-92f + (i * 26f), 0f);
                Image dotImg = dotGo.GetComponent<Image>();
                if (activeDotSprite != null && inactiveDotSprite != null)
                {
                    dotImg.sprite = i == 0 ? activeDotSprite : inactiveDotSprite;
                    dotImg.color = i == 0 ? Color.white : InactiveDotColor;
                }
                else
                {
                    dotImg.sprite = inactiveDotSprite != null ? inactiveDotSprite : activeDotSprite;
                    dotImg.color = i == 0 ? AccentRed : InactiveDotColor;
                }
                dots[i] = dotImg;
            }
            controller.stepDots = dots;
            controller.activeStepDotSprite = activeDotSprite;
            controller.inactiveStepDotSprite = inactiveDotSprite;

            // 5. Footer Bar (bottom-right & bottom-left rounded 25px: X=TL, Y=TR, Z=BR, W=BL)
            GameObject footer = CreatePanel("FooterBar", card.transform, BarSurface);
            RectTransform footerRt = footer.GetComponent<RectTransform>();
            footerRt.anchorMin = new Vector2(0f, 0f);
            footerRt.anchorMax = new Vector2(1f, 0f);
            footerRt.pivot = new Vector2(0.5f, 0f);
            footerRt.sizeDelta = new Vector2(0f, 84f);
            footerRt.anchoredPosition = Vector2.zero;
            AddIndependentRoundedCorners(footer, new Vector4(0f, 0f, CardCornerRadius, CardCornerRadius));

            Button backBtn = CreateStyledButton("BackButton", footer.transform, "Back", font, DarkSecondary, TextWhite, 160f, 48f, out TMP_Text backLbl);
            RectTransform backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0f, 0.5f);
            backRt.anchorMax = new Vector2(0f, 0.5f);
            backRt.pivot = new Vector2(0f, 0.5f);
            backRt.anchoredPosition = new Vector2(36f, 0f);
            AttachLocalizedText(backLbl, "firstLaunch.back", enableAutoSize: true, minSize: 14f);
            backBtn.gameObject.SetActive(false); // Hidden on Step 1; language flags occupy this slot
            controller.backButton = backBtn;

            // Language Flag Switcher (bottom-left of Footer on Step 1, 3:2 rounded flag PNGs, no text)
            GameObject langContainer = new GameObject("LanguageButtons", typeof(RectTransform));
            langContainer.transform.SetParent(footer.transform, false);
            RectTransform langRt = langContainer.GetComponent<RectTransform>();
            langRt.anchorMin = new Vector2(0f, 0.5f);
            langRt.anchorMax = new Vector2(0f, 0.5f);
            langRt.pivot = new Vector2(0f, 0.5f);
            langRt.sizeDelta = new Vector2(128f, 38f);
            langRt.anchoredPosition = new Vector2(36f, 0f);

            Button enFlagBtn = CreateFlagButton("LanguageButton_EN", langContainer.transform, enFlagSprite, 0f, 57f, 38f);
            Button deFlagBtn = CreateFlagButton("LanguageButton_DE", langContainer.transform, deFlagSprite, 71f, 57f, 38f);
            controller.languageButtonsContainer = langContainer;
            controller.englishLanguageButton = enFlagBtn;
            controller.germanLanguageButton = deFlagBtn;

            Button nextBtn = CreateStyledButton("NextButton", footer.transform, "Next", font, AccentRed, TextWhite, 240f, 48f, out TMP_Text nextLbl);
            RectTransform nextRt = nextBtn.GetComponent<RectTransform>();
            nextRt.anchorMin = new Vector2(1f, 0.5f);
            nextRt.anchorMax = new Vector2(1f, 0.5f);
            nextRt.pivot = new Vector2(1f, 0.5f);
            nextRt.anchoredPosition = new Vector2(-36f, 0f);
            controller.nextButton = nextBtn;
            controller.nextButtonLabel = nextLbl;

            // 6. Content Container (between Header and Footer)
            GameObject content = new GameObject("StepContent", typeof(RectTransform));
            content.transform.SetParent(card.transform, false);
            RectTransform contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 0f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.offsetMin = new Vector2(48f, 84f);
            contentRt.offsetMax = new Vector2(-48f, -84f);

            // --- STEP 1: CAPTURE CARD (VIDEO) ---
            GameObject step1 = CreateStepContainer("Step1_CaptureCard", content.transform);
            controller.step1VideoPanel = step1;

            TMP_Text step1Headline = CreateCenteredText("Headline", step1.transform, "Select your Capture Card", font, 30f, FontStyles.Bold, TextWhite, 252f, 780f, 42f);
            AttachLocalizedText(step1Headline, "firstLaunch.video.title", enableAutoSize: true, minSize: 22f);
            TMP_Text step1Subtitle = CreateCenteredText("Subtitle", step1.transform, "Choose the video input device connected to your console or PC.", font, 18f, FontStyles.Normal, TextPrimary, 206f, 780f, 32f);
            AttachLocalizedText(step1Subtitle, "firstLaunch.video.subtitle", enableAutoSize: true, minSize: 13f);

            // Fixed 16:9 Opt-In Video Preview Frame (privacy-safe placeholder by default)
            GameObject previewFrame = CreatePanel("VideoPreviewFrame", step1.transform, DarkSecondary);
            RectTransform previewFrameRt = previewFrame.GetComponent<RectTransform>();
            previewFrameRt.anchorMin = new Vector2(0.5f, 0.5f);
            previewFrameRt.anchorMax = new Vector2(0.5f, 0.5f);
            previewFrameRt.pivot = new Vector2(0.5f, 0.5f);
            previewFrameRt.sizeDelta = new Vector2(320f, 180f);
            previewFrameRt.anchoredPosition = new Vector2(0f, 84f);
            AddRoundedCorners(previewFrame, 16f);

            GameObject previewRawGo = new GameObject("VideoPreviewImage", typeof(RectTransform), typeof(RawImage));
            previewRawGo.transform.SetParent(previewFrame.transform, false);
            RectTransform previewRawRt = previewRawGo.GetComponent<RectTransform>();
            previewRawRt.anchorMin = Vector2.zero;
            previewRawRt.anchorMax = Vector2.one;
            previewRawRt.offsetMin = new Vector2(4f, 4f);
            previewRawRt.offsetMax = new Vector2(-4f, -4f);
            RawImage previewRaw = previewRawGo.GetComponent<RawImage>();
            previewRaw.color = Color.white;
            previewRaw.enabled = false;
            controller.videoPreviewImage = previewRaw;

            TMP_Text previewPlaceholder = CreateText(
                "VideoPreviewPlaceholder",
                previewFrame.transform,
                "Video preview hidden\nEnable 'Show Video Preview' below to test",
                font,
                14f,
                FontStyles.Normal,
                TextPrimary,
                TextAlignmentOptions.Center);
            RectTransform placeholderRt = previewPlaceholder.rectTransform;
            placeholderRt.anchorMin = Vector2.zero;
            placeholderRt.anchorMax = Vector2.one;
            placeholderRt.offsetMin = new Vector2(16f, 12f);
            placeholderRt.offsetMax = new Vector2(-16f, -12f);
            controller.videoPreviewPlaceholderText = previewPlaceholder;

            TMP_Text videoStatus = CreateCenteredText("VideoStatus", step1.transform, "", font, 16f, FontStyles.Normal, TextPrimary, -202f, 780f, 30f);
            controller.videoStatusText = videoStatus;

            // Bottom action row: Opt-in preview checkbox + Refresh Devices button
            Toggle previewToggle = CreateStyledCheckbox(
                "ShowPreviewToggle",
                step1.transform,
                "Show Video Preview",
                font,
                264f,
                44f,
                out Image checkboxBg,
                out GameObject checkmarkObj,
                out TMP_Text previewToggleLabel);
            previewToggle.GetComponent<RectTransform>().anchoredPosition = new Vector2(-138f, -256f);
            AttachLocalizedText(previewToggleLabel, "firstLaunch.video.show_preview", enableAutoSize: true, minSize: 12f);
            controller.videoPreviewToggle = previewToggle;
            controller.videoPreviewCheckboxBg = checkboxBg;
            controller.videoPreviewCheckmark = checkmarkObj;

            Button refreshBtn = CreateStyledButton("RefreshDevicesButton", step1.transform, "Refresh Devices", font, DarkSecondary, TextPrimary, 220f, 44f, out TMP_Text refreshLbl);
            refreshBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(138f, -256f);
            AttachLocalizedText(refreshLbl, "firstLaunch.video.refresh", enableAutoSize: true, minSize: 13f);
            controller.refreshDevicesButton = refreshBtn;

            // Keep dropdown row last in sibling order so its expanded list renders above status/buttons
            GameObject videoRow = CloneCaptureCardsMenu(captureCardsTemplate, "VideoDropdownRow", step1.transform, gamepadIcon, "Capture\nCard", "firstLaunch.video.badge", -72f, out TMP_Dropdown videoDropdown);
            videoRow.transform.SetAsLastSibling();
            controller.captureCardDropdown = videoDropdown;

            // --- STEP 2: CAPTURE CARD AUDIO ---
            GameObject step2 = CreateStepContainer("Step2_CaptureCardAudio", content.transform);
            controller.step2AudioInputPanel = step2;

            TMP_Text step2Headline = CreateCenteredText("Headline", step2.transform, "Capture Card Audio", font, 30f, FontStyles.Bold, TextWhite, 210f, 780f, 44f);
            AttachLocalizedText(step2Headline, "firstLaunch.audio_in.title", enableAutoSize: true, minSize: 22f);
            TMP_Text step2Subtitle = CreateCenteredText("Subtitle", step2.transform, "Should VGC automatically detect your Capture Card's audio,\nor would you like to select it manually?", font, 18f, FontStyles.Normal, TextPrimary, 150f, 780f, 52f);
            AttachLocalizedText(step2Subtitle, "firstLaunch.audio_in.subtitle", enableAutoSize: true, minSize: 13f);

            Button autoInBtn = CreateStyledButton("AutoDetectAudioButton", step2.transform, "Auto-Detect (Recommended)", font, AccentRed, TextWhite, 310f, 52f, out TMP_Text autoInLbl);
            autoInBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-168f, 66f);
            AttachLocalizedText(autoInLbl, "firstLaunch.audio_in.auto_button", enableAutoSize: true, minSize: 13f);
            controller.audioInputAutoButton = autoInBtn;

            Button manualInBtn = CreateStyledButton("ManualAudioButton", step2.transform, "Select Manually", font, DarkSecondary, TextWhite, 310f, 52f, out TMP_Text manualInLbl);
            manualInBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(168f, 66f);
            AttachLocalizedText(manualInLbl, "firstLaunch.audio_in.manual_button", enableAutoSize: true, minSize: 13f);
            controller.audioInputManualButton = manualInBtn;

            GameObject audioInAutoIcon = CreateCenteredIcon("AudioInputAutoIcon", step2.transform, audioIcon, DarkSecondary, -58f, 112f);
            controller.audioInputAutoIcon = audioInAutoIcon;

            TMP_Text audioInStatus = CreateCenteredText("AudioInputStatus", step2.transform, "", font, 16f, FontStyles.Normal, TextPrimary, -196f, 780f, 64f);
            controller.audioInputStatusText = audioInStatus;

            GameObject audioInRow = CloneCaptureCardsMenu(captureCardsTemplate, "AudioInputManualRow", step2.transform, audioIcon, "Capture\nAudio", "firstLaunch.audio_in.badge", -42f, out TMP_Dropdown audioInDropdown);
            audioInRow.transform.SetAsLastSibling();
            controller.audioInputManualRow = audioInRow;
            controller.audioInputDropdown = audioInDropdown;

            // --- STEP 3: AUDIO OUTPUT ---
            GameObject step3 = CreateStepContainer("Step3_AudioOutput", content.transform);
            controller.step3AudioOutputPanel = step3;

            TMP_Text step3Headline = CreateCenteredText("Headline", step3.transform, "Select Audio Output", font, 30f, FontStyles.Bold, TextWhite, 210f, 780f, 44f);
            AttachLocalizedText(step3Headline, "firstLaunch.audio_out.title", enableAutoSize: true, minSize: 22f);
            TMP_Text step3Subtitle = CreateCenteredText("Subtitle", step3.transform, "Should VGC use your Windows default audio output,\nor would you like to choose a custom device?", font, 18f, FontStyles.Normal, TextPrimary, 150f, 780f, 52f);
            AttachLocalizedText(step3Subtitle, "firstLaunch.audio_out.subtitle", enableAutoSize: true, minSize: 13f);

            Button defaultOutBtn = CreateStyledButton("DefaultOutputButton", step3.transform, "Use System Default", font, AccentRed, TextWhite, 310f, 52f, out TMP_Text defaultOutLbl);
            defaultOutBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-168f, 66f);
            AttachLocalizedText(defaultOutLbl, "firstLaunch.audio_out.default_button", enableAutoSize: true, minSize: 13f);
            controller.audioOutputDefaultButton = defaultOutBtn;

            Button customOutBtn = CreateStyledButton("CustomOutputButton", step3.transform, "Select Custom Output", font, DarkSecondary, TextWhite, 310f, 52f, out TMP_Text customOutLbl);
            customOutBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(168f, 66f);
            AttachLocalizedText(customOutLbl, "firstLaunch.audio_out.custom_button", enableAutoSize: true, minSize: 13f);
            controller.audioOutputCustomButton = customOutBtn;

            GameObject audioOutDefaultIcon = CreateCenteredIcon("AudioOutputDefaultIcon", step3.transform, headphonesIcon, DarkSecondary, -58f, 112f);
            controller.audioOutputDefaultIcon = audioOutDefaultIcon;

            TMP_Text audioOutStatus = CreateCenteredText("AudioOutputStatus", step3.transform, "", font, 16f, FontStyles.Normal, TextPrimary, -196f, 780f, 64f);
            controller.audioOutputStatusText = audioOutStatus;

            GameObject audioOutRow = CloneCaptureCardsMenu(captureCardsTemplate, "AudioOutputCustomRow", step3.transform, headphonesIcon, "Audio\nOutput", "firstLaunch.audio_out.badge", -42f, out TMP_Dropdown audioOutDropdown);
            audioOutRow.transform.SetAsLastSibling();
            controller.audioOutputCustomRow = audioOutRow;
            controller.audioOutputDropdown = audioOutDropdown;

            // Refresh all rounded-corner shaders once layout is assembled
            RefreshAllRoundedCorners(canvasGo);

            // Default visibility in Edit Mode (Step 1 active)
            step1.SetActive(true);
            step2.SetActive(false);
            step3.SetActive(false);

            EditorSceneManager.MarkSceneDirty(firstLaunchScene);
            EditorSceneManager.SaveScene(firstLaunchScene);

            Debug.Log("[VGC Builder] Successfully built FirstLaunch 3-step UI using SampleScene's CaptureCardsMenu.");
            ShowDialogIfInteractive("VGC Builder", "FirstLaunch 3-step UI has been rebuilt with SampleScene's CaptureCardsMenu and saved!");
        }
        finally
        {
            if (sampleScene.IsValid() && sampleScene.isLoaded)
            {
                EditorSceneManager.CloseScene(sampleScene, true);
            }
        }
    }

    private static GameObject CloneCaptureCardsMenu(
        GameObject template,
        string instanceName,
        Transform parent,
        Sprite iconSprite,
        string labelText,
        string labelLocalizationKey,
        float yPos,
        out TMP_Dropdown dropdown)
    {
        GameObject clone = Object.Instantiate(template, parent);
        clone.name = instanceName;
        clone.SetActive(true);

        // Remove SampleScene-specific runtime scripts so the clone is clean for FirstLaunchController
        foreach (Dropdown d in clone.GetComponentsInChildren<Dropdown>(true))
        {
            Object.DestroyImmediate(d);
        }
        foreach (DropdownAudioFMOD d in clone.GetComponentsInChildren<DropdownAudioFMOD>(true))
        {
            Object.DestroyImmediate(d);
        }
        foreach (DropdownOutputSourcesFMOD d in clone.GetComponentsInChildren<DropdownOutputSourcesFMOD>(true))
        {
            Object.DestroyImmediate(d);
        }
        foreach (LocalizedText lt in clone.GetComponentsInChildren<LocalizedText>(true))
        {
            Object.DestroyImmediate(lt);
        }

        // Center the cloned menu cleanly inside the wizard step
        RectTransform rt = clone.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, yPos);
            rt.localScale = Vector3.one;
        }

        // Swap the circular badge icon sprite (TextLayout/Icon/Logo)
        Transform logoTransform = clone.transform.Find("TextLayout/Icon/Logo");
        if (logoTransform != null && iconSprite != null)
        {
            Image logoImg = logoTransform.GetComponent<Image>();
            if (logoImg != null)
            {
                logoImg.sprite = iconSprite;
            }
        }

        // Swap the badge caption under the icon (TextLayout/Icon/Logo/InfoText (TMP))
        Transform infoTextTransform = clone.transform.Find("TextLayout/Icon/Logo/InfoText (TMP)");
        if (infoTextTransform != null)
        {
            TMP_Text infoTmp = infoTextTransform.GetComponent<TMP_Text>();
            if (infoTmp != null)
            {
                infoTmp.text = labelText;
                AttachLocalizedText(infoTmp, labelLocalizationKey, enableAutoSize: true, minSize: 10f);
            }
        }

        // Clear persistent SampleScene onValueChanged calls on TMP_Dropdown
        dropdown = clone.GetComponentInChildren<TMP_Dropdown>(true);
        if (dropdown != null)
        {
            SerializedObject so = new SerializedObject(dropdown);
            SerializedProperty calls = so.FindProperty("m_OnValueChanged.m_PersistentCalls.m_Calls");
            if (calls != null)
            {
                calls.ClearArray();
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        return clone;
    }

    private static GameObject FindObjectInScene(Scene scene, string targetName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == targetName) return root;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == targetName) return t.gameObject;
            }
        }
        return null;
    }

    private static void EnsureCameraAndFmodListener(Scene scene)
    {
        Camera cam = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            cam = root.GetComponentInChildren<Camera>(true);
            if (cam != null) break;
        }

        if (cam == null)
        {
            GameObject camGo = new GameObject("Main Camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(camGo, scene);
            camGo.tag = "MainCamera";
            cam = camGo.GetComponent<Camera>();
        }

        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = BackdropBase;

        AudioListener unityListener = cam.GetComponent<AudioListener>();
        if (unityListener != null)
        {
            Object.DestroyImmediate(unityListener);
        }

        if (cam.GetComponent<FMODUnity.StudioListener>() == null)
        {
            cam.gameObject.AddComponent<FMODUnity.StudioListener>();
        }
    }

    private static void EnsureEventSystem(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<EventSystem>(true) != null)
            {
                return;
            }
        }

        GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        SceneManager.MoveGameObjectToScene(esGo, scene);
    }

    private static GameObject CreateStepContainer(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        StretchFull(go.GetComponent<RectTransform>());
        return go;
    }

    private static GameObject CreatePanel(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        return go;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void AddRoundedCorners(GameObject target, float radius)
    {
        ImageWithRoundedCorners rounded = target.AddComponent<ImageWithRoundedCorners>();
        rounded.radius = radius;
        rounded.Validate();
        rounded.Refresh();
    }

    private static void AddIndependentRoundedCorners(GameObject target, Vector4 radii)
    {
        ImageWithIndependentRoundedCorners rounded = target.AddComponent<ImageWithIndependentRoundedCorners>();
        rounded.r = radii;
        rounded.Validate();
        rounded.Refresh();
    }

    private static void RefreshAllRoundedCorners(GameObject root)
    {
        Canvas.ForceUpdateCanvases();

        foreach (ImageWithRoundedCorners rc in root.GetComponentsInChildren<ImageWithRoundedCorners>(true))
        {
            rc.Validate();
            rc.Refresh();
        }

        foreach (ImageWithIndependentRoundedCorners irc in root.GetComponentsInChildren<ImageWithIndependentRoundedCorners>(true))
        {
            irc.Validate();
            irc.Refresh();
        }
    }

    private static TMP_Text CreateText(string name, Transform parent, string text, TMP_FontAsset font, float size, FontStyles style, Color color, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.richText = true;
        return tmp;
    }

    private static TMP_Text CreateCenteredText(string name, Transform parent, string text, TMP_FontAsset font, float size, FontStyles style, Color color, float yPos, float width, float height)
    {
        TMP_Text tmp = CreateText(name, parent, text, font, size, style, color, TextAlignmentOptions.Center);
        RectTransform rt = tmp.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(0f, yPos);
        return tmp;
    }

    private static Button CreateStyledButton(string name, Transform parent, string label, TMP_FontAsset font, Color bgColor, Color textColor, float width, float height, out TMP_Text labelComponent)
    {
        GameObject go = CreatePanel(name, parent, bgColor);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(width, height);

        // Full pill rounding (half of height, capped at 25px) matching SampleScene's dropdowns
        AddRoundedCorners(go, Mathf.Min(25f, height * 0.5f));

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = go.GetComponent<Image>();

        labelComponent = CreateText("Label", go.transform, label, font, 18f, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
        StretchFull(labelComponent.rectTransform);
        return btn;
    }

    private static Toggle CreateStyledCheckbox(
        string name,
        Transform parent,
        string label,
        TMP_FontAsset font,
        float width,
        float height,
        out Image checkboxBg,
        out GameObject checkmarkObj,
        out TMP_Text labelComponent)
    {
        GameObject pillGo = CreatePanel(name, parent, BarSurface);
        RectTransform pillRt = pillGo.GetComponent<RectTransform>();
        pillRt.anchorMin = new Vector2(0.5f, 0.5f);
        pillRt.anchorMax = new Vector2(0.5f, 0.5f);
        pillRt.pivot = new Vector2(0.5f, 0.5f);
        pillRt.sizeDelta = new Vector2(width, height);
        AddRoundedCorners(pillGo, Mathf.Min(25f, height * 0.5f));

        // Rounded checkbox square on the left
        GameObject boxGo = CreatePanel("CheckboxBox", pillGo.transform, DarkSecondary);
        RectTransform boxRt = boxGo.GetComponent<RectTransform>();
        boxRt.anchorMin = new Vector2(0f, 0.5f);
        boxRt.anchorMax = new Vector2(0f, 0.5f);
        boxRt.pivot = new Vector2(0f, 0.5f);
        boxRt.sizeDelta = new Vector2(22f, 22f);
        boxRt.anchoredPosition = new Vector2(14f, 0f);
        AddRoundedCorners(boxGo, 6f);
        checkboxBg = boxGo.GetComponent<Image>();

        // Built-in crisp white checkmark sprite inside the box
        GameObject checkGo = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
        checkGo.transform.SetParent(boxGo.transform, false);
        RectTransform checkRt = checkGo.GetComponent<RectTransform>();
        checkRt.anchorMin = Vector2.zero;
        checkRt.anchorMax = Vector2.one;
        checkRt.offsetMin = new Vector2(3f, 3f);
        checkRt.offsetMax = new Vector2(-3f, -3f);
        Image checkImg = checkGo.GetComponent<Image>();
        checkImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
        checkImg.color = TextWhite;
        checkImg.preserveAspect = true;
        checkGo.SetActive(false);
        checkmarkObj = checkGo;

        // Label on the right
        labelComponent = CreateText("Label", pillGo.transform, label, font, 16f, FontStyles.Bold, TextWhite, TextAlignmentOptions.MidlineLeft);
        RectTransform lblRt = labelComponent.rectTransform;
        lblRt.anchorMin = new Vector2(0f, 0f);
        lblRt.anchorMax = new Vector2(1f, 1f);
        lblRt.offsetMin = new Vector2(46f, 0f);
        lblRt.offsetMax = new Vector2(-12f, 0f);

        Toggle toggle = pillGo.AddComponent<Toggle>();
        toggle.targetGraphic = pillGo.GetComponent<Image>();
        toggle.graphic = null; // Managed explicitly via FirstLaunchController for crisp visual state
        toggle.isOn = false;
        return toggle;
    }

    private static Button CreateFlagButton(string name, Transform parent, Sprite flagSprite, float xPos, float width, float height)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(xPos, 0f);

        Image img = go.GetComponent<Image>();
        img.sprite = flagSprite;
        img.color = Color.white;
        img.type = Image.Type.Simple;
        img.preserveAspect = true;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.selectedColor = Color.white;
        btn.colors = colors;
        return btn;
    }

    private static Sprite LoadFirstSpriteAtPath(string assetPath)
    {
        Sprite direct = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (direct != null) return direct;

        Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        if (allAssets != null)
        {
            for (int i = 0; i < allAssets.Length; i++)
            {
                if (allAssets[i] is Sprite sprite)
                {
                    return sprite;
                }
            }
        }

        return null;
    }

    private static void AttachLocalizedText(TMP_Text target, string key, bool enableAutoSize = false, float minSize = 10f)
    {
        if (target == null || string.IsNullOrEmpty(key)) return;

        LocalizedText localized = target.GetComponent<LocalizedText>();
        if (localized == null)
        {
            localized = target.gameObject.AddComponent<LocalizedText>();
        }
        localized.localizationKey = key;
        localized.enableAutoSize = enableAutoSize;
        localized.autoSizeMin = minSize;
    }

    private static GameObject CreateCenteredIcon(string name, Transform parent, Sprite sprite, Color color, float yPos, float size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = new Vector2(0f, yPos);

        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return go;
    }

    private static void ShowDialogIfInteractive(string title, string message)
    {
        if (!Application.isBatchMode)
        {
            EditorUtility.DisplayDialog(title, message, "OK");
        }
    }
}
