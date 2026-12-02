using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class AspectRatioDropdown : MonoBehaviour
{
    public TMP_Dropdown aspectRatioOptions;

    public RectTransform outputTransform;
    public ResolutionSettings resolutionSettings;
    public string selectedAspectRatio = "16:9";
    public TMP_Text aspectRatioDropdownLabel;

    public List<string> aspectRatioList = new List<string>();

    private bool _initialized;

    void Start()
    {
        EnsureInitialized();
        SyncUI(selectedAspectRatio);
    }

    public void EnsureInitialized()
    {
        if (_initialized && aspectRatioList.Count > 0)
        {
            return;
        }

        aspectRatioList.Clear();
        aspectRatioList.Add("16:9");
        aspectRatioList.Add("4:3");

        if (aspectRatioOptions != null)
        {
            aspectRatioOptions.options.Clear();
            foreach (string ratio in aspectRatioList)
            {
                aspectRatioOptions.options.Add(new TMP_Dropdown.OptionData { text = ratio });
            }
        }

        _initialized = true;
    }

    public void HandleInputData(int val)
    {
        EnsureInitialized();
        if (val >= 0 && val < aspectRatioList.Count)
        {
            changeAspectRatio(aspectRatioList[val]);
        }
    }

    public void changeAspectRatio(string aspectRatio)
    {
        EnsureInitialized();

        // Normalize legacy "4:9" typo from older Settings.json files to "4:3"
        bool use43 = !string.IsNullOrEmpty(aspectRatio) && (aspectRatio.Equals("4:3") || aspectRatio.Equals("4:9"));

        StartCapture capture = resolutionSettings != null ? resolutionSettings.StartCapture : null;

        if (!use43)
        {
            selectedAspectRatio = "16:9";
            if (capture != null)
            {
                capture.SetNativeAspectFromWebcam(capture.webCameraTexture);
            }
        }
        else
        {
            selectedAspectRatio = "4:3";
            if (capture != null)
            {
                capture.SetAspect43();
            }
        }

        SyncUI(selectedAspectRatio);
    }

    public void ReapplyCurrentAspectRatio()
    {
        changeAspectRatio(selectedAspectRatio);
    }

    public void SyncUI(string aspectRatio)
    {
        EnsureInitialized();
        int idx = (aspectRatio == "4:3" || aspectRatio == "4:9") ? 1 : 0;

        if (aspectRatioOptions != null)
        {
            aspectRatioOptions.SetValueWithoutNotify(idx);
            aspectRatioOptions.RefreshShownValue();
        }

        if (aspectRatioDropdownLabel != null)
        {
            aspectRatioDropdownLabel.text = aspectRatioList[idx];
        }
    }
}
