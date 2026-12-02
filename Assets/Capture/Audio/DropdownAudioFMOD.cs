using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class DropdownAudioFMOD : MonoBehaviour
{
    public TMP_Dropdown captureCards;
    public VideoGameCaptureController vgc;

    private bool _initialized;

    void Start()
    {
        EnsureInitialized();
    }

    public void EnsureInitialized()
    {
        if (_initialized && captureCards != null && captureCards.options.Count > 0)
        {
            return;
        }
        RefreshDeviceList();
        _initialized = true;
    }

    public void HandleInputData(int val)
    {
        if (vgc == null || vgc.audioPureFMOD == null) return;

        Debug.Log($"[FMOD DROPDOWN AUDIO INPUT] Selected dropdown index: {val}");
        if (val <= 0)
        {
            Debug.Log("[FMOD DROPDOWN AUDIO INPUT] Stop Audio (No Audio Input)");
            vgc.audioPureFMOD.StopCapture();
            vgc.audioPureFMOD.lastUsedAudioSource = "No Audio Input";
            if (vgc.audioPureFMOD.audioInputdropdownLabel != null)
            {
                vgc.audioPureFMOD.audioInputdropdownLabel.text = "No Audio Input";
            }
        }
        else
        {
            // Since "No Audio Input" is at position 0, subtract 1 for the actual FMOD driver index
            int fmodIndex = val - 1;
            Debug.Log("[FMOD DROPDOWN AUDIO INPUT] Start FMOD recording with driver index: " + fmodIndex);
            vgc.audioPureFMOD.StartCaptureEngine(fmodIndex);
        }
    }

    public void RefreshDeviceList()
    {
        if (captureCards == null || !FMODUnity.RuntimeManager.IsInitialized) return;

        FMOD.System coreSystem = FMODUnity.RuntimeManager.CoreSystem;
        coreSystem.getRecordNumDrivers(out int numRecordDrivers, out _);

        List<string> options = new List<string> { "No Audio Input" };

        for (int i = 0; i < numRecordDrivers; i++)
        {
            if (coreSystem.getRecordDriverInfo(i, out string name, 256, out _, out _, out _, out _, out _) == FMOD.RESULT.OK)
            {
                options.Add(name);
            }
        }

        captureCards.ClearOptions();
        captureCards.AddOptions(options);

        string targetAudioInput = string.Empty;
        if (vgc != null)
        {
            if (vgc.audioPureFMOD != null && !string.IsNullOrEmpty(vgc.audioPureFMOD.lastUsedAudioSource))
            {
                targetAudioInput = vgc.audioPureFMOD.lastUsedAudioSource;
            }
            else if (vgc.saveSystem != null && vgc.saveSystem.getSetting() != null)
            {
                targetAudioInput = vgc.saveSystem.getSetting().audioInput;
            }
        }

        SyncSelection(targetAudioInput);
    }

    public void SyncSelection(string audioInputName)
    {
        if (captureCards == null) return;

        int dropdownIndex = 0;
        if (!string.IsNullOrEmpty(audioInputName) && audioInputName != "No Audio Input" && vgc != null && vgc.audioPureFMOD != null)
        {
            int fmodIndex = vgc.audioPureFMOD.getAudioSources().IndexOf(audioInputName);
            if (fmodIndex >= 0 && (fmodIndex + 1) < captureCards.options.Count)
            {
                dropdownIndex = fmodIndex + 1;
            }
        }

        captureCards.SetValueWithoutNotify(dropdownIndex);
        captureCards.RefreshShownValue();
    }
}
