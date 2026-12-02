using UnityEditor;
using UnityEngine;

namespace VGC.EditorTools
{
    /// <summary>
    /// Points FMOD for Unity at the prebuilt banks in FMOD_VGC/Build/Desktop (Single Platform Build),
    /// so the project works without FMOD Studio installed. Run from the menu, or headless:
    ///   Unity -batchmode -projectPath . -executeMethod VGC.EditorTools.FmodProjectSetup.Configure -quit
    /// </summary>
    public static class FmodProjectSetup
    {
        const string BankFolder = "FMOD_VGC/Build/Desktop";

        [MenuItem("VGC/Configure FMOD Banks")]
        public static void Configure()
        {
            var settings = FMODUnity.Settings.Instance;
            settings.HasSourceProject = false;
            settings.HasPlatforms = false;
            settings.SourceProjectPath = "";
            settings.SourceBankPath = BankFolder;
            settings.ImportType = FMODUnity.ImportType.StreamingAssets;
            EditorUtility.SetDirty(settings);

            FMODUnity.EventManager.RefreshBanks();
            AssetDatabase.SaveAssets();
            Debug.Log($"[VGC] FMOD configured: banks from {BankFolder}, settings at {AssetDatabase.GetAssetPath(settings)}");
        }
    }
}
