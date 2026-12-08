using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Idempotent Unity Editor utility that attaches LocalizedText components with the exact
/// localization keys to all static TMP_Text elements in SampleScene.unity.
/// Does NOT touch FirstLaunch.unity.
/// Run via top menu: VGC -> Wire SampleScene Localization
/// </summary>
public static class LocalizationSceneBuilder
{
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
    private const string RootPanelPath = "Main Camera/CaptureCanvas/GameCapturePanel";

    private readonly struct TextBinding
    {
        public readonly string RelativePath;
        public readonly string Key;
        public readonly bool EnableAutoSize;

        public TextBinding(string relativePath, string key, bool enableAutoSize = false)
        {
            RelativePath = relativePath;
            Key = key;
            EnableAutoSize = enableAutoSize;
        }
    }

    private static readonly TextBinding[] SampleSceneBindings =
    {
        // Main Settings Panel (NormalSettings)
        new TextBinding("MainSettingsLeft/NormalSettings/TopLayout/CloseButton/Text (1)", "main.close", true),
        new TextBinding("MainSettingsLeft/NormalSettings/TopLayout/FullScreenButton/Text", "main.screen_size", true),
        new TextBinding("MainSettingsLeft/NormalSettings/TopLayout/MuteButton/Text", "main.mute", true),
        new TextBinding("MainSettingsLeft/NormalSettings/2Layout/CaptureCardsMenu/TextLayout/Icon/Logo/InfoText (TMP)", "main.capture_card", true),
        new TextBinding("MainSettingsLeft/NormalSettings/2Layout/AudioCardsMenu/TextLayout/Icon/Logo/InfoText (TMP)", "main.audio_input", true),
        new TextBinding("MainSettingsLeft/NormalSettings/2Layout/AudioOutputCardsMenu/TextLayout/Icon/Logo/InfoText (TMP)", "main.audio_output", true),
        new TextBinding("MainSettingsLeft/NormalSettings/2Layout/OpenCaptureCardSettings/OpenCaptureCardSettingsButton/Text", "main.card_settings", true),
        new TextBinding("MainSettingsLeft/NormalSettings/2Layout/OpenCaptureCardSettings/ScreenshotButton/Text", "main.screenshot", true),
        new TextBinding("MainSettingsLeft/NormalSettings/4Layout/SoundSyncButton/Text", "main.sync_audio", true),
        new TextBinding("MainSettingsLeft/NormalSettings/4Layout/VolDownButton/Text", "main.volume_down", true),
        new TextBinding("MainSettingsLeft/NormalSettings/4Layout/VolUpButton/Text", "main.volume_up", true),

        // Overlay / Info Screens
        new TextBinding("Info/PauseScreen/2", "overlay.click_to_hear_sound", false),
        new TextBinding("Info/VolumeScreen/Bar+Text/2 (1)", "overlay.sound_volume", false),

        // Capture Card Settings Panel (SettingsScreen)
        new TextBinding("CaptureCardSettings/SettingsScreen/TopLayout/RetroSupportButton/Text", "settings.retro_settings", true),
        new TextBinding("CaptureCardSettings/SettingsScreen/2Layout/ResolutionCardsMenu/TextLayout/Icon/Logo/InfoText (TMP)", "settings.resolution", true),
        new TextBinding("CaptureCardSettings/SettingsScreen/2Layout/FpsCardsMenu/TextLayout/Icon/Logo/InfoText (TMP)", "settings.fps", true),
        new TextBinding("CaptureCardSettings/SettingsScreen/2Layout/AspectRatioMenu/TextLayout/Icon/Logo/InfoText (TMP)", "settings.aspect_ratio", true),
        new TextBinding("CaptureCardSettings/SettingsScreen/2Layout/ColorRangeMenu/TextLayout/Icon/Logo/InfoText (TMP)", "settings.color_range", true),
        new TextBinding("CaptureCardSettings/SettingsScreen/2Layout/OutputTypeMenu/TextLayout/Icon/Logo/InfoText (TMP)", "settings.output_type", true),
        new TextBinding("CaptureCardSettings/SettingsScreen/BottomLayout/AudioAdjustmentsButton/Text", "settings.audio_adjustments", true),
        new TextBinding("CaptureCardSettings/SettingsScreen/BottomLayout/ColorButton/Text", "settings.video_adjustments", true),
        new TextBinding("CaptureCardSettings/SettingsScreen/BottomLayout/SampelRateButton/Text", "settings.sample_rate", true),
        new TextBinding("CaptureCardSettings/SettingsScreen/BottomLayout/DebugButton/Text", "settings.fmod_debug", true),

        // Retro Settings Panel (SettingsRetro)
        new TextBinding("CaptureCardSettings/SettingsRetro/TopLayout/BackButton/Text", "retro.back", true),
        new TextBinding("CaptureCardSettings/SettingsRetro/2Layout/DeinterlaceMenu/TextLayout/Icon/Logo/InfoText (TMP)", "retro.deinterlace", true),
        new TextBinding("CaptureCardSettings/SettingsRetro/2Layout/FieldOrderMenu/TextLayout/Icon/Logo/InfoText (TMP)", "retro.field_order", true),
        new TextBinding("CaptureCardSettings/SettingsRetro/2Layout/ScalingFilterMenu/TextLayout/Icon/Logo/InfoText (TMP)", "retro.scaling", true),
        new TextBinding("CaptureCardSettings/SettingsRetro/2Layout/RetroPackMenu/TextLayout/Icon/Logo/InfoText (TMP)", "retro.retro_pack", true),
        new TextBinding("CaptureCardSettings/SettingsRetro/2Layout/OutputTypeMenu/TextLayout/Icon/Logo/InfoText (TMP)", "settings.output_type", true),
        new TextBinding("CaptureCardSettings/SettingsRetro/BottomLayout/OpenFolderButton/Text", "retro.open_packs_folder", true),
        new TextBinding("CaptureCardSettings/SettingsRetro/BottomLayout/ReloadPacksButton/Text", "retro.reload_packs", true),
        new TextBinding("CaptureCardSettings/SettingsRetro/BottomLayout/SampelRateButton/Text", "settings.sample_rate", true),
        new TextBinding("CaptureCardSettings/SettingsRetro/BottomLayout/DebugButton/Text", "settings.fmod_debug", true),

        // Audio Adjustments Panel
        new TextBinding("GroundSettings/AudioSettings/TopBar/Text", "audio_settings.title", false),
        new TextBinding("GroundSettings/AudioSettings/BottomGroup/LatencyObject/UiObject/Text", "audio_settings.latency", true),
        new TextBinding("GroundSettings/AudioSettings/BottomGroup/LatencyObject/Text (TMP)", "common.reset", true),
        new TextBinding("GroundSettings/AudioSettings/BottomGroup/BufferSizeObject/UiObject/Text", "audio_settings.buffer", true),
        new TextBinding("GroundSettings/AudioSettings/BottomGroup/BufferSizeObject/Text (TMP)", "common.reset", true),
        new TextBinding("GroundSettings/AudioSettings/BottomGroup/AudioIssueText/RateText", "audio_settings.warning", false),

        // Video / Color Adjustments Panel
        new TextBinding("GroundSettings/ColorSettings/TopBar/NewUpdateText", "video_settings.title", false),
        new TextBinding("GroundSettings/ColorSettings/ColorGroup/BrightnessObject/UiObject/Text", "video_settings.brightness", true),
        new TextBinding("GroundSettings/ColorSettings/ColorGroup/BrightnessObject/Text (TMP)", "common.reset", true),
        new TextBinding("GroundSettings/ColorSettings/ColorGroup/ContrastObject/UiObject/Text", "video_settings.contrast", true),
        new TextBinding("GroundSettings/ColorSettings/ColorGroup/ContrastObject/Text (TMP)", "common.reset", true),
        new TextBinding("GroundSettings/ColorSettings/ColorGroup/SaturationObject /UiObject/Text", "video_settings.saturation", true),
        new TextBinding("GroundSettings/ColorSettings/ColorGroup/SaturationObject /Text (TMP)", "common.reset", true),

        // Sample Rate & Auto Updater Popups
        new TextBinding("MiddleSettingsPopups/(MAIN) SampelRateSettings /TopBar/Text", "settings.sample_rate", false),
        new TextBinding("MiddleSettingsPopups/(MAIN) SampelRateSettings /BottomLayer/Information/SampelRateMenu/TextLayout/Icon/Logo/InfoText (TMP)", "settings.sample_rate", true),
        new TextBinding("MiddleSettingsPopups/AutoUpdater/TopBar/NewUpdateText", "update.title", false),
        new TextBinding("MiddleSettingsPopups/AutoUpdater/BottomLayer/Information/InfoText (TMP)", "update.body", false),
        new TextBinding("MiddleSettingsPopups/AutoUpdater/BottomLayer/Information/button_layout/Text (TMP)", "common.or", false),
        new TextBinding("MiddleSettingsPopups/AutoUpdater/BottomLayer/Information/NeverAskForUpdateAgain/NeverAskForUpdateAgainButton/Text (TMP)", "update.never_check", true),
        new TextBinding("MiddleSettingsPopups/AutoUpdater/BottomLayer/RateText", "update.rate_hint", false)
    };

    [MenuItem("VGC/Wire SampleScene Localization")]
    public static void WireSampleSceneLocalization()
    {
        if (!System.IO.File.Exists(SampleScenePath))
        {
            Debug.LogError($"[VGC Localization Builder] Scene not found at {SampleScenePath}");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
        Transform rootPanel = FindTransformByPath(scene, RootPanelPath);
        if (rootPanel == null)
        {
            Debug.LogError($"[VGC Localization Builder] Could not find '{RootPanelPath}' in SampleScene.unity.");
            return;
        }

        int wiredCount = 0;
        var missingPaths = new List<string>();

        for (int i = 0; i < SampleSceneBindings.Length; i++)
        {
            TextBinding binding = SampleSceneBindings[i];
            Transform target = FindChildFlexible(rootPanel, binding.RelativePath);
            if (target == null)
            {
                missingPaths.Add(binding.RelativePath);
                continue;
            }

            TMP_Text tmp = target.GetComponent<TMP_Text>();
            if (tmp == null)
            {
                Debug.LogWarning($"[VGC Localization Builder] Object '{binding.RelativePath}' has no TMP_Text component.");
                continue;
            }

            LocalizedText loc = target.GetComponent<LocalizedText>();
            if (loc == null)
            {
                loc = target.gameObject.AddComponent<LocalizedText>();
            }

            loc.localizationKey = binding.Key;
            loc.enableAutoSize = binding.EnableAutoSize;
            EditorUtility.SetDirty(loc);
            wiredCount++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        if (missingPaths.Count > 0)
        {
            Debug.LogWarning($"[VGC Localization Builder] Wired {wiredCount} TMP_Text objects. {missingPaths.Count} path(s) were not found:\n- " + string.Join("\n- ", missingPaths));
        }
        else
        {
            Debug.Log($"[VGC Localization Builder] Successfully wired all {wiredCount} TMP_Text objects in SampleScene.unity!");
        }
    }

    private static Transform FindTransformByPath(Scene scene, string fullPath)
    {
        string[] segments = fullPath.Split('/');
        if (segments.Length == 0) return null;

        GameObject[] roots = scene.GetRootGameObjects();
        Transform current = null;
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == segments[0])
            {
                current = roots[i].transform;
                break;
            }
        }

        if (current == null) return null;

        for (int s = 1; s < segments.Length; s++)
        {
            current = FindDirectChildFlexible(current, segments[s]);
            if (current == null) return null;
        }

        return current;
    }

    private static Transform FindChildFlexible(Transform root, string relativePath)
    {
        string[] segments = relativePath.Split('/');
        Transform current = root;

        for (int s = 0; s < segments.Length; s++)
        {
            current = FindDirectChildFlexible(current, segments[s]);
            if (current == null)
            {
                return null;
            }
        }

        return current;
    }

    private static Transform FindDirectChildFlexible(Transform parent, string segment)
    {
        Transform exact = parent.Find(segment);
        if (exact != null) return exact;

        string trimmed = segment.Trim();
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == segment || child.name.Trim() == trimmed)
            {
                return child;
            }
        }

        return null;
    }
}
