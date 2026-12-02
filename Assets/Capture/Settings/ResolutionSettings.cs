using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ResolutionSettings : MonoBehaviour
{
    public TMP_Dropdown resolutionOptions;
    public TMP_Text resolutionText;

    public StartCapture StartCapture;
    public RectTransform outputTransform;

    public List<string> resolutions = new List<string>();

    private bool _initialized;

    void Start()
    {
        EnsureInitialized();
        if (StartCapture != null && StartCapture.requestedWidth > 0 && StartCapture.requestedHeight > 0)
        {
            SyncSelection(StartCapture.requestedWidth, StartCapture.requestedHeight);
        }
    }

    public void EnsureInitialized()
    {
        if (_initialized && resolutions.Count > 0)
        {
            return;
        }

        resolutions.Clear();
        resolutions.Add("1920x1080");
        resolutions.Add("3840x2160");
        resolutions.Add("2560x1440");
        resolutions.Add("1280x720");
        resolutions.Add("854x480");
        resolutions.Add("640x360");
        resolutions.Add("426x240");

        if (resolutionOptions != null)
        {
            resolutionOptions.options.Clear();
            foreach (string res in resolutions)
            {
                resolutionOptions.options.Add(new TMP_Dropdown.OptionData { text = res });
            }
            resolutionOptions.RefreshShownValue();
        }

        _initialized = true;
    }

    public void SyncSelection(int width, int height)
    {
        EnsureInitialized();
        string key = width + "x" + height;
        int idx = resolutions.IndexOf(key);

        if (resolutionOptions != null && idx >= 0)
        {
            resolutionOptions.SetValueWithoutNotify(idx);
            resolutionOptions.RefreshShownValue();
        }

        if (resolutionText != null)
        {
            resolutionText.text = width + " x " + height;
        }
    }

    public void HandleInputData(int val)
    {
        EnsureInitialized();
        if (val < 0 || val >= resolutions.Count) return;

        setResolutionByID(val);
    }

    private void setResolutionByID(int res)
    {
        string resolution = resolutions[res];
        string[] split = resolution.Split(' ', 'x');
        if (split.Length < 2) return;

        if (int.TryParse(split[0], out int wight) && int.TryParse(split[1], out int hight))
        {
            changeResolutionInPxl(wight, hight);
        }
    }

    public void changeResolutionInPxl(int wight, int hight)
    {
        if (StartCapture != null)
        {
            StartCapture.setResolution(wight, hight);
        }

        if (outputTransform != null)
        {
            outputTransform.sizeDelta = new Vector2(wight, hight);
        }

        if (resolutionText != null)
        {
            resolutionText.text = wight + " x " + hight;
        }
    }
}
