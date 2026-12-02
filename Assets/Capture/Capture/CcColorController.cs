using System;
using UnityEngine;

// CcColorController = CaptureCardColorController
public class CcColorController : MonoBehaviour
{
    public VideoGameCaptureController vgc;
    private Material captureMat;
    private bool _ownsMaterialInstance;
    private bool _hasExplicitValues;

    public int lastRangeMode = 0;
    public float lastBrightness = 0f;
    public float lastContrast = 1f;
    public float lastSaturation = 1f;

    public float lastCrtIntensity = 0f;
    public bool isCrtEnabled = false;

    private readonly string prefix = "ColorController:";

    private void Awake()
    {
        EnsureMaterialInstance();
    }

    private void Start()
    {
        EnsureMaterialInstance();
        if (!_hasExplicitValues)
        {
            ApplyAllCurrentValues();
        }
    }

    public void EnsureMaterialInstance()
    {
        if (_ownsMaterialInstance && captureMat != null)
        {
            return;
        }

        if (vgc != null && vgc.startCapture != null && vgc.startCapture.webCamImage != null)
        {
            Material sourceMaterial = vgc.startCapture.webCamImage.material;
            if (sourceMaterial != null)
            {
                captureMat = new Material(sourceMaterial)
                {
                    name = sourceMaterial.name + " (VGC Runtime)"
                };
                vgc.startCapture.webCamImage.material = captureMat;
                _ownsMaterialInstance = true;
            }
        }
    }

    public void ApplyColorSettings(int rangeMode, float brightness, float contrast, float saturation)
    {
        _hasExplicitValues = true;
        EnsureMaterialInstance();

        SetRangeMode(rangeMode);
        SetBrightness(brightness);
        SetContrast(contrast);
        SetSaturation(saturation);
    }

    private void ApplyAllCurrentValues()
    {
        if (captureMat == null) return;

        captureMat.SetFloat("_RangeMode", lastRangeMode);
        captureMat.SetFloat("_Brightness", lastBrightness);
        captureMat.SetFloat("_Contrast", lastContrast);
        captureMat.SetFloat("_Saturation", lastSaturation);
        captureMat.SetFloat("_CrtIntensity", lastCrtIntensity);

        if (isCrtEnabled)
        {
            captureMat.EnableKeyword("CRT_EFFECT_ON");
        }
        else
        {
            captureMat.DisableKeyword("CRT_EFFECT_ON");
        }
    }

    // Dropdown: 0 = None, 1 = Expand (16-235 -> 0-255), 2 = Compress
    public void SetRangeMode(int index)
    {
        _hasExplicitValues = true;
        lastRangeMode = Mathf.Clamp(index, 0, 2);
        EnsureMaterialInstance();
        if (captureMat != null)
        {
            captureMat.SetFloat("_RangeMode", lastRangeMode);
        }
    }

    // Slider: -1.0 - 1.0 (Default 0.0)
    public void SetBrightness(float value)
    {
        _hasExplicitValues = true;
        lastBrightness = Mathf.Clamp(value, -1f, 1f);
        EnsureMaterialInstance();
        if (captureMat != null)
        {
            captureMat.SetFloat("_Brightness", lastBrightness);
        }
        Debug.Log($"{prefix} brightness changed to {lastBrightness}");
    }

    // Slider: 0.0 - 2.0 (Default 1.0)
    public void SetContrast(float value)
    {
        _hasExplicitValues = true;
        lastContrast = Mathf.Clamp(value, 0f, 2f);
        EnsureMaterialInstance();
        if (captureMat != null)
        {
            captureMat.SetFloat("_Contrast", lastContrast);
        }
        Debug.Log($"{prefix} contrast changed to {lastContrast}");
    }

    // Slider: 0.0 - 2.0 (Default 1.0)
    public void SetSaturation(float value)
    {
        _hasExplicitValues = true;
        lastSaturation = Mathf.Clamp(value, 0f, 2f);
        EnsureMaterialInstance();
        if (captureMat != null)
        {
            captureMat.SetFloat("_Saturation", lastSaturation);
        }
        Debug.Log($"{prefix} saturation changed to {lastSaturation}");
    }

    public void SetCrtEnabled(bool enable)
    {
        isCrtEnabled = enable;
        EnsureMaterialInstance();
        if (captureMat != null)
        {
            if (enable)
            {
                captureMat.EnableKeyword("CRT_EFFECT_ON");
            }
            else
            {
                captureMat.DisableKeyword("CRT_EFFECT_ON");
            }
        }
        Debug.Log($"{prefix} CRT effect enabled: {enable}");
    }

    public void SetCrtIntensity(float value)
    {
        lastCrtIntensity = Mathf.Clamp01(value);
        EnsureMaterialInstance();
        if (captureMat != null)
        {
            captureMat.SetFloat("_CrtIntensity", lastCrtIntensity);
        }
        Debug.Log($"{prefix} CRT intensity changed to {lastCrtIntensity}");
    }

    public void ResetToDefault()
    {
        SetRangeMode(0);
        SetBrightness(0f);
        SetContrast(1f);
        SetSaturation(1f);
    }

    public float getFloatValueFromShader(string name)
    {
        EnsureMaterialInstance();
        if (captureMat != null && captureMat.HasProperty(name))
        {
            return captureMat.GetFloat(name);
        }

        return name switch
        {
            "_Brightness" => lastBrightness,
            "_Contrast" => lastContrast,
            "_Saturation" => lastSaturation,
            "_RangeMode" => lastRangeMode,
            "_CrtIntensity" => lastCrtIntensity,
            _ => 0f
        };
    }

    private void OnDestroy()
    {
        if (_ownsMaterialInstance && captureMat != null)
        {
            Destroy(captureMat);
            captureMat = null;
            _ownsMaterialInstance = false;
        }
    }
}
