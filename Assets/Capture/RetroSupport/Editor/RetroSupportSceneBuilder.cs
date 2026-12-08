using System;
using Nobi.UiRoundedCorners;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Idempotent Unity Editor builder that wires VGC 0.0.16 Retro Support UI into SampleScene.unity:
/// - Creates RetroSupportSystem (RetroPackManager, RetroVideoPipeline, RetroSettingsUIController)
/// - Creates RetroBezelOverlay inside CaptureCanvas right above OutputFromCapureCard
/// - Adds a red #FF4555 "Retro Support" button in SettingsScreen/TopLayout
/// - Clones SettingsScreen into SettingsRetro with identical VGC styling and wires all 4 dropdowns + 2 footer buttons.
/// Run via top menu: VGC -> Build Retro Support UI
/// </summary>
public static class RetroSupportSceneBuilder
{
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    private static readonly Color AccentRed = new Color(1.000f, 0.271f, 0.333f, 1.0f);       // #FF4555
    private static readonly Color DarkSecondary = new Color(0.146f, 0.154f, 0.160f, 1.0f);   // #252729
    private static readonly Color TextWhite = Color.white;                                   // #FFFFFF

    [MenuItem("VGC/Build Retro Support UI")]
    public static void BuildRetroSupportUI()
    {
        if (!System.IO.File.Exists(SampleScenePath))
        {
            Debug.LogError($"[VGC Retro Builder] Scene not found at {SampleScenePath}");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

        VideoGameCaptureController vgc = Object.FindFirstObjectByType<VideoGameCaptureController>(FindObjectsInactive.Include);
        StartCapture startCapture = Object.FindFirstObjectByType<StartCapture>(FindObjectsInactive.Include);
        CcColorController colorController = Object.FindFirstObjectByType<CcColorController>(FindObjectsInactive.Include);

        GameObject captureCardSettings = FindObjectInScene(scene, "CaptureCardSettings");
        if (captureCardSettings == null)
        {
            Debug.LogError("[VGC Retro Builder] Could not find 'CaptureCardSettings' in SampleScene.unity.");
            return;
        }

        Transform settingsScreenTf = captureCardSettings.transform.Find("SettingsScreen");
        if (settingsScreenTf == null)
        {
            Debug.LogError("[VGC Retro Builder] Could not find 'CaptureCardSettings/SettingsScreen'.");
            return;
        }

        GameObject settingsScreen = settingsScreenTf.gameObject;

        // 1. Create or reuse RetroSupportSystem at scene root
        GameObject retroSystemGo = FindObjectInScene(scene, "RetroSupportSystem");
        if (retroSystemGo == null)
        {
            retroSystemGo = new GameObject("RetroSupportSystem");
            SceneManager.MoveGameObjectToScene(retroSystemGo, scene);
        }

        RetroPackManager packManager = GetOrAddComponent<RetroPackManager>(retroSystemGo);
        RetroVideoPipeline pipeline = GetOrAddComponent<RetroVideoPipeline>(retroSystemGo);
        RetroSettingsUIController uiController = GetOrAddComponent<RetroSettingsUIController>(retroSystemGo);

        pipeline.startCapture = startCapture;
        pipeline.colorController = colorController;
        pipeline.packManager = packManager;

        uiController.retroPackManager = packManager;
        uiController.retroVideoPipeline = pipeline;

        // 2. Create RetroBezelOverlay in CaptureCanvas directly after OutputFromCapureCard
        BuildBezelOverlay(scene, pipeline);

        // 2b. Ensure CaptureCanvas CanvasScaler uses Expand so heights never shrink below 1080 on wide windows/monitors
        GameObject captureCanvasGo = FindObjectInScene(scene, "CaptureCanvas");
        if (captureCanvasGo != null)
        {
            CanvasScaler scaler = captureCanvasGo.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                EditorUtility.SetDirty(scaler);
            }
        }

        // 3. Remove any previous builder artifacts for idempotency
        Transform existingRetroPanel = captureCardSettings.transform.Find("SettingsRetro");
        if (existingRetroPanel != null)
        {
            Object.DestroyImmediate(existingRetroPanel.gameObject);
        }

        Transform topLayoutOrig = settingsScreen.transform.Find("TopLayout");
        if (topLayoutOrig != null)
        {
            Transform existingBtn = topLayoutOrig.Find("RetroSupportButton");
            if (existingBtn != null)
            {
                Object.DestroyImmediate(existingBtn.gameObject);
            }
        }

        // 4. Clone SettingsScreen -> SettingsRetro directly above it in sibling order
        GameObject settingsRetro = Object.Instantiate(settingsScreen, captureCardSettings.transform);
        settingsRetro.name = "SettingsRetro";
        settingsRetro.transform.SetSiblingIndex(settingsScreen.transform.GetSiblingIndex() + 1);

        // Strip legacy scripts from the clone so SettingsRetro never interferes with original Capture settings
        StripLegacyScripts(settingsRetro);

        // Remove ScreenAnimation from SettingsRetro so opening/closing over SettingsScreen is instant (no slide)
        ScreenAnimation clonedAnim = settingsRetro.GetComponent<ScreenAnimation>();
        if (clonedAnim != null)
        {
            Object.DestroyImmediate(clonedAnim);
        }

        uiController.settingsRetroPanel = settingsRetro;
        uiController.settingsScreenTransform = settingsScreen.transform;
        uiController.retroScreenAnimation = null;

        GameObject volUpTemplate = FindObjectInScene(scene, "VolUpButton");
        Transform colorBtnTemplateTf = settingsScreen.transform.Find("BottomLayout/ColorButton");
        GameObject colorBtnTemplate = colorBtnTemplateTf != null ? colorBtnTemplateTf.gameObject : volUpTemplate;

        Sprite retroIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Capture/Images/retro.png");
        Sprite backIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Capture/Images/back.png");

        // 5. Configure SettingsRetro/TopLayout (circular Back button on the left, no title text)
        Transform retroTopLayout = settingsRetro.transform.Find("TopLayout");
        if (retroTopLayout != null)
        {
            ClearChildren(retroTopLayout);
            BuildRetroHeaderBar(retroTopLayout, colorBtnTemplate, backIcon, uiController);
        }

        // 6. Configure SettingsRetro/2Layout (4 pill dropdowns matching exact SettingsScreen design)
        Transform retro2Layout = settingsRetro.transform.Find("2Layout");
        if (retro2Layout != null)
        {
            Sprite deinterlaceIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Capture/Images/framerate.png");
            Sprite fieldOrderIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Capture/Images/aspectratio.png");
            Sprite scalingIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Capture/Images/resolution2.png");
            Sprite packIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Capture/Images/Colors.png");

            uiController.deinterlaceDropdown = ConfigureDropdownRow(
                retro2Layout, "ResolutionCardsMenu", "DeinterlaceMenu",
                "Deinterlace", "Off", deinterlaceIcon,
                uiController.OnDeinterlaceChanged);

            uiController.fieldOrderDropdown = ConfigureDropdownRow(
                retro2Layout, "ColorRangeMenu", "FieldOrderMenu",
                "Field Order", "Top Field First", fieldOrderIcon,
                uiController.OnFieldOrderChanged);

            uiController.scalingFilterDropdown = ConfigureDropdownRow(
                retro2Layout, "FpsCardsMenu", "ScalingFilterMenu",
                "Scaling", "Smooth (Bilinear)", scalingIcon,
                uiController.OnScalingFilterChanged);

            uiController.retroPackDropdown = ConfigureDropdownRow(
                retro2Layout, "AspectRatioMenu", "RetroPackMenu",
                "Retro Pack", "None", packIcon,
                uiController.OnRetroPackChanged);
        }

        // 7. Configure SettingsRetro/BottomLayout (Open Packs Folder + Reload Packs buttons)
        Transform retroBottomLayout = settingsRetro.transform.Find("BottomLayout");
        if (retroBottomLayout != null)
        {
            Sprite folderIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Capture/Images/open_folder.png");
            Sprite reloadIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Capture/Images/refresh.png");

            ConfigureFooterButton(
                retroBottomLayout, "ColorButton", "OpenFolderButton",
                "Open Packs\nFolder", folderIcon,
                uiController.OnOpenPacksFolderClicked);

            ConfigureFooterButton(
                retroBottomLayout, "AudioAdjustmentsButton", "ReloadPacksButton",
                "Reload\nPacks", reloadIcon,
                uiController.OnReloadPacksClicked);
        }

        settingsRetro.SetActive(false);

        // 8. Add cloned ColorButton ("Retro Settings" with retro.png) left-aligned in SettingsScreen/TopLayout
        if (topLayoutOrig != null)
        {
            BuildOpenRetroButton(topLayoutOrig, colorBtnTemplate, retroIcon, uiController);
        }

        // 9. Link references on VideoGameCaptureController and OpenCaptureCardSettingsButton
        if (vgc != null)
        {
            vgc.retroVideoPipeline = pipeline;
            EditorUtility.SetDirty(vgc);
        }

        OpenCaptureCardSettingsButton[] openButtons = Object.FindObjectsByType<OpenCaptureCardSettingsButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (OpenCaptureCardSettingsButton btn in openButtons)
        {
            btn.retroSettingsUI = uiController;
            EditorUtility.SetDirty(btn);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[VGC Retro Builder] Successfully built SettingsRetro UI, RetroSupportButton, and RetroBezelOverlay in SampleScene.unity.");
    }

    private static void BuildBezelOverlay(Scene scene, RetroVideoPipeline pipeline)
    {
        GameObject captureCanvas = FindObjectInScene(scene, "CaptureCanvas");
        if (captureCanvas == null)
        {
            Debug.LogWarning("[VGC Retro Builder] CaptureCanvas not found; skipping RetroBezelOverlay.");
            return;
        }

        Transform existing = captureCanvas.transform.Find("RetroBezelOverlay");
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }

        Transform outputTf = captureCanvas.transform.Find("OutputFromCapureCard");
        int targetSiblingIdx = outputTf != null ? outputTf.GetSiblingIndex() + 1 : 1;

        GameObject bezelGo = new GameObject("RetroBezelOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(AspectRatioFitter));
        bezelGo.transform.SetParent(captureCanvas.transform, false);
        bezelGo.transform.SetSiblingIndex(targetSiblingIdx);

        RectTransform rt = bezelGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;

        RawImage rawImg = bezelGo.GetComponent<RawImage>();
        rawImg.color = Color.white;
        rawImg.raycastTarget = false;

        AspectRatioFitter fitter = bezelGo.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 16f / 9f;
        fitter.enabled = false;

        bezelGo.SetActive(false);

        pipeline.bezelOverlayImage = rawImg;
        pipeline.bezelAspectFitter = fitter;
    }

    private static void BuildOpenRetroButton(
        Transform topLayout,
        GameObject buttonTemplate,
        Sprite retroIcon,
        RetroSettingsUIController uiController)
    {
        GameObject btnContainer = CloneCircularButton(
            buttonTemplate,
            topLayout,
            "RetroSupportButton",
            "Retro\nSettings",
            retroIcon,
            uiController.OpenRetroSettings);

        if (btnContainer == null) return;

        // Match the exact left alignment and vertical centering of BottomLayout/ColorButton ("Video Adjustments")
        RectTransform rt = btnContainer.GetComponent<RectTransform>();
        RectTransform tplRt = buttonTemplate != null ? buttonTemplate.GetComponent<RectTransform>() : null;
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            float leftX = tplRt != null ? tplRt.anchoredPosition.x : 84.38f;
            rt.anchoredPosition = new Vector2(leftX, -80f);
        }
    }

    private static void BuildRetroHeaderBar(
        Transform topLayout,
        GameObject buttonTemplate,
        Sprite backIcon,
        RetroSettingsUIController uiController)
    {
        // Circular Back button on the left (matching ColorButton spacing & left alignment, no title text)
        GameObject backContainer = CloneCircularButton(
            buttonTemplate,
            topLayout,
            "BackButton",
            "Back",
            backIcon,
            uiController.CloseRetroSettings);

        if (backContainer != null)
        {
            RectTransform backRt = backContainer.GetComponent<RectTransform>();
            RectTransform tplRt = buttonTemplate != null ? buttonTemplate.GetComponent<RectTransform>() : null;
            if (backRt != null)
            {
                backRt.anchorMin = new Vector2(0f, 1f);
                backRt.anchorMax = new Vector2(0f, 1f);
                backRt.pivot = new Vector2(0.5f, 0.5f);
                float leftX = tplRt != null ? tplRt.anchoredPosition.x : 84.38f;
                backRt.anchoredPosition = new Vector2(leftX, -80f);
            }
        }
    }

    private static GameObject CloneCircularButton(
        GameObject template,
        Transform parent,
        string newName,
        string labelText,
        Sprite iconSprite,
        UnityEngine.Events.UnityAction callback)
    {
        if (template == null)
        {
            Debug.LogError($"[VGC Retro Builder] Circular button template 'VolUpButton' not found for '{newName}'.");
            return null;
        }

        GameObject clone = Object.Instantiate(template, parent);
        clone.name = newName;
        clone.SetActive(true);

        // Strip legacy volume script while preserving Button + ButtonClickAnimation styling
        VolUpButton[] volScripts = clone.GetComponentsInChildren<VolUpButton>(true);
        foreach (VolUpButton vs in volScripts)
        {
            Object.DestroyImmediate(vs);
        }

        Button btn = clone.GetComponentInChildren<Button>(true);
        if (btn != null)
        {
            int persistentCount = btn.onClick.GetPersistentEventCount();
            for (int i = persistentCount - 1; i >= 0; i--)
            {
                UnityEventTools.RemovePersistentListener(btn.onClick, i);
            }
            UnityEventTools.AddPersistentListener(btn.onClick, callback);
        }

        Transform logoTf = clone.transform.Find("Button/logo");
        if (logoTf != null && iconSprite != null)
        {
            Image logoImg = logoTf.GetComponent<Image>();
            if (logoImg != null)
            {
                logoImg.sprite = iconSprite;
            }
        }

        Transform textTf = clone.transform.Find("Text");
        if (textTf != null)
        {
            TMP_Text tmp = textTf.GetComponent<TMP_Text>();
            if (tmp != null)
            {
                tmp.text = labelText;
            }
        }

        return clone;
    }

    private static TMP_Dropdown ConfigureDropdownRow(
        Transform parentLayout,
        string sourceChildName,
        string newName,
        string badgeLabelText,
        string descriptionText,
        Sprite iconSprite,
        UnityEngine.Events.UnityAction<int> callback)
    {
        Transform rowTf = parentLayout.Find(sourceChildName);
        if (rowTf == null)
        {
            Debug.LogWarning($"[VGC Retro Builder] Dropdown template '{sourceChildName}' not found under 2Layout.");
            return null;
        }

        rowTf.name = newName;
        rowTf.gameObject.SetActive(true);

        TMP_Dropdown dropdown = rowTf.GetComponentInChildren<TMP_Dropdown>(true);
        if (dropdown != null)
        {
            // Clear cloned persistent listeners cleanly
            int persistentCount = dropdown.onValueChanged.GetPersistentEventCount();
            for (int i = persistentCount - 1; i >= 0; i--)
            {
                UnityEventTools.RemovePersistentListener(dropdown.onValueChanged, i);
            }

            UnityEventTools.AddPersistentListener(dropdown.onValueChanged, callback);

            // Replace cloned Editor placeholder caption so SettingsRetro looks clean in Scene View too
            dropdown.options.Clear();
            dropdown.options.Add(new TMP_Dropdown.OptionData(descriptionText));
            if (dropdown.captionText != null)
            {
                dropdown.captionText.text = descriptionText;
            }
            dropdown.SetValueWithoutNotify(0);
            dropdown.RefreshShownValue();
        }

        // Update badge icon and labels cleanly without disturbing layout transforms
        Transform iconContainer = rowTf.Find("TextLayout/Icon");
        if (iconContainer != null)
        {
            if (iconSprite != null)
            {
                Image[] iconImages = iconContainer.GetComponentsInChildren<Image>(true);
                // The child sprite icon (not the circular #FF4555 background) is typically the innermost white image
                foreach (Image img in iconImages)
                {
                    if (img.gameObject != iconContainer.gameObject && img.color.r > 0.9f && img.color.g > 0.9f && img.color.b > 0.9f)
                    {
                        img.sprite = iconSprite;
                        break;
                    }
                }
            }

            TMP_Text badgeText = iconContainer.GetComponentInChildren<TMP_Text>(true);
            if (badgeText != null)
            {
                badgeText.text = badgeLabelText;
            }
        }

        // Update the descriptive header text next to the dropdown (skipping the Dropdown's own caption/item texts)
        TMP_Text[] allTexts = rowTf.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text t in allTexts)
        {
            if (dropdown != null && t.transform.IsChildOf(dropdown.transform)) continue;
            if (iconContainer != null && t.transform.IsChildOf(iconContainer)) continue;
            t.text = descriptionText;
            break;
        }

        return dropdown;
    }

    private static void ConfigureFooterButton(
        Transform bottomLayout,
        string sourceChildName,
        string newName,
        string labelText,
        Sprite iconSprite,
        UnityEngine.Events.UnityAction callback)
    {
        Transform btnContainer = bottomLayout.Find(sourceChildName);
        if (btnContainer == null)
        {
            Debug.LogWarning($"[VGC Retro Builder] Footer button '{sourceChildName}' not found under BottomLayout.");
            return;
        }

        btnContainer.name = newName;
        btnContainer.gameObject.SetActive(true);

        Button btn = btnContainer.GetComponentInChildren<Button>(true);
        if (btn != null)
        {
            int persistentCount = btn.onClick.GetPersistentEventCount();
            for (int i = persistentCount - 1; i >= 0; i--)
            {
                UnityEventTools.RemovePersistentListener(btn.onClick, i);
            }
            UnityEventTools.AddPersistentListener(btn.onClick, callback);
        }

        Transform logoTf = btnContainer.Find("Button/logo");
        if (logoTf != null && iconSprite != null)
        {
            Image logoImg = logoTf.GetComponent<Image>();
            if (logoImg != null)
            {
                logoImg.sprite = iconSprite;
            }
        }

        Transform textTf = btnContainer.Find("Text");
        if (textTf != null)
        {
            TMP_Text tmp = textTf.GetComponent<TMP_Text>();
            if (tmp != null)
            {
                tmp.text = labelText;
            }
        }
    }

    private static void StripLegacyScripts(GameObject root)
    {
        Type[] typesToRemove =
        {
            typeof(ResolutionSettings),
            typeof(ColorRangeDropdown),
            typeof(DropdownFPS),
            typeof(AspectRatioDropdown),
            typeof(CustomSettingsManager),
            typeof(DropdownOutputTypeFMOD),
            typeof(SampelRate),
            typeof(DebugButton)
        };

        foreach (Type t in typesToRemove)
        {
            Component[] comps = root.GetComponentsInChildren(t, true);
            foreach (Component c in comps)
            {
                Object.DestroyImmediate(c);
            }
        }
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }
    }

    private static T GetOrAddComponent<T>(GameObject go) where T : Component
    {
        T comp = go.GetComponent<T>();
        return comp != null ? comp : go.AddComponent<T>();
    }

    private static GameObject FindObjectInScene(Scene scene, string targetName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform found = FindTransformRecursive(root.transform, targetName);
            if (found != null)
            {
                return found.gameObject;
            }
        }
        return null;
    }

    private static Transform FindTransformRecursive(Transform current, string targetName)
    {
        if (current.name == targetName) return current;
        for (int i = 0; i < current.childCount; i++)
        {
            Transform result = FindTransformRecursive(current.GetChild(i), targetName);
            if (result != null) return result;
        }
        return null;
    }
}
