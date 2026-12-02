using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

public class DropdownFPS : MonoBehaviour
{
    public TMP_Dropdown fpsOptions;
    public StartCapture StartCapture;
    public List<string> fps = new List<string>();

    private bool _initialized;

    void Start()
    {
        EnsureInitialized();
        if (StartCapture != null && StartCapture.targetFPSFloat > 0f)
        {
            SyncSelection(StartCapture.targetFPSFloat);
        }
    }

    public void EnsureInitialized()
    {
        if (_initialized && fps.Count > 0)
        {
            return;
        }

        fps.Clear();
        fps.Add("60");
        fps.Add("59.94");
        fps.Add("50");
        fps.Add("48");
        fps.Add("30");
        fps.Add("24");
        fps.Add("20");
        fps.Add("10");

        if (fpsOptions != null)
        {
            fpsOptions.options.Clear();
            foreach (string entry in fps)
            {
                fpsOptions.options.Add(new TMP_Dropdown.OptionData { text = entry });
            }
            fpsOptions.RefreshShownValue();
        }

        _initialized = true;
    }

    public void SyncSelection(float targetFps)
    {
        EnsureInitialized();
        if (fpsOptions == null) return;

        int matchedIndex = 0;
        float bestDiff = float.MaxValue;

        for (int i = 0; i < fps.Count; i++)
        {
            if (float.TryParse(fps[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
            {
                float diff = Mathf.Abs(parsed - targetFps);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    matchedIndex = i;
                }
            }
        }

        fpsOptions.SetValueWithoutNotify(matchedIndex);
        fpsOptions.RefreshShownValue();
    }

    public void HandleInputData(int val)
    {
        EnsureInitialized();
        if (val < 0 || val >= fps.Count || StartCapture == null) return;

        if (float.TryParse(fps[val], NumberStyles.Float, CultureInfo.InvariantCulture, out float newFPS))
        {
            StartCapture.setFpsFloat(newFPS);
        }
    }
}
