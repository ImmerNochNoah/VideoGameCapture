using System.Collections.Generic;
using UnityEngine;

namespace VGC
{
    /// <summary>
    /// Takes over the scene at startup. RuntimeInitializeOnLoadMethod(AfterSceneLoad) runs after
    /// Awake/OnEnable of scene objects but before any Start(), so disabling the legacy behaviours
    /// here means their Start/Update never run. The legacy scripts stay in the project only so the
    /// scene has no "missing script" entries; they can be removed in the Editor later.
    /// </summary>
    static class AppBootstrap
    {
        static readonly HashSet<string> LegacyBehaviours = new HashSet<string>
        {
            "VideoGameCaptureController", "StartCapture", "StartAudio", "AudioPureFMOD", "SaveSystem",
            "GitHubUpdateChecker", "UpdateBox", "ScreenshotManager", "VolumeBarManager", "VolumeBar",
            "CcColorController", "ColorSettingsManager", "AudioSettingsManager", "CustomSettingsManager",
            "ScreenAnimation", "SettingsAnimation", "Sounds", "DebugButton",
            "Dropdown", "DropdownAudio", "DropdownAudioFMOD", "DropdownOutputSourcesFMOD",
            "DropdownOutputTypeFMOD", "DropdownFPS", "ResolutionSettings", "AspectRatioDropdown",
            "ColorRangeDropdown", "SampelRate", "AudioRestartDropDown", "GroundSettingsManager",
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindObjectOfType<VgcApp>() != null) return;

            foreach (var mb in Object.FindObjectsOfType<MonoBehaviour>(true))
            {
                if (mb != null && LegacyBehaviours.Contains(mb.GetType().Name))
                    mb.enabled = false;
            }

            // Old UGUI canvases, the old main camera and unused Unity audio sources.
            foreach (var canvas in Object.FindObjectsOfType<Canvas>(true))
            {
                if (canvas.isRootCanvas) canvas.gameObject.SetActive(false);
            }
            foreach (var cam in Object.FindObjectsOfType<Camera>(true))
                cam.gameObject.SetActive(false);
            foreach (var src in Object.FindObjectsOfType<AudioSource>(true))
                src.enabled = false;
            foreach (var listener in Object.FindObjectsOfType<AudioListener>(true))
                listener.enabled = false;

            var root = new GameObject("VGC");
            Object.DontDestroyOnLoad(root);
            root.AddComponent<VgcApp>();
        }
    }
}
