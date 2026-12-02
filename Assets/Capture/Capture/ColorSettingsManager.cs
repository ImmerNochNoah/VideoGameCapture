using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ColorSettingsManager : MonoBehaviour
{
    public CcColorController cccController;
    public TMP_InputField saturationInput;
    public TMP_InputField brightnessInput;
    public TMP_InputField contrastInput;

    public Slider brightnessSlider;
    public Slider saturationSlider;
    public Slider contrastSlider;

    public ScreenAnimation sa;
    public ScreenAnimation leftSettings;
    public ScreenAnimation rightSettings;

    public void Start()
    {
        if (leftSettings != null) leftSettings.show(false);
        if (rightSettings != null) rightSettings.show(false);
        SyncUI();
    }

    public void SyncUI()
    {
        if (cccController == null) return;

        float brightness = cccController.lastBrightness;
        float saturation = cccController.lastSaturation;
        float contrast = cccController.lastContrast;

        if (brightnessSlider != null) brightnessSlider.SetValueWithoutNotify(brightness);
        if (saturationSlider != null) saturationSlider.SetValueWithoutNotify(saturation);
        if (contrastSlider != null) contrastSlider.SetValueWithoutNotify(contrast);

        if (brightnessInput != null) brightnessInput.SetTextWithoutNotify(brightness.ToString("0.##", CultureInfo.InvariantCulture));
        if (saturationInput != null) saturationInput.SetTextWithoutNotify(saturation.ToString("0.##", CultureInfo.InvariantCulture));
        if (contrastInput != null) contrastInput.SetTextWithoutNotify(contrast.ToString("0.##", CultureInfo.InvariantCulture));
    }

    public void SetBrightness(float value)
    {
        if (cccController == null) return;

        cccController.SetBrightness(value);
        float actual = cccController.lastBrightness;

        if (brightnessSlider != null) brightnessSlider.SetValueWithoutNotify(actual);
        if (brightnessInput != null) brightnessInput.SetTextWithoutNotify(actual.ToString("0.##", CultureInfo.InvariantCulture));
    }

    public void SetSaturation(float value)
    {
        if (cccController == null) return;

        cccController.SetSaturation(value);
        float actual = cccController.lastSaturation;

        if (saturationSlider != null) saturationSlider.SetValueWithoutNotify(actual);
        if (saturationInput != null) saturationInput.SetTextWithoutNotify(actual.ToString("0.##", CultureInfo.InvariantCulture));
    }

    public void SetContrast(float value)
    {
        if (cccController == null) return;

        cccController.SetContrast(value);
        float actual = cccController.lastContrast;

        if (contrastSlider != null) contrastSlider.SetValueWithoutNotify(actual);
        if (contrastInput != null) contrastInput.SetTextWithoutNotify(actual.ToString("0.##", CultureInfo.InvariantCulture));
    }

    public void OnBrightnessInputEndEdit(string rawInput)
    {
        if (cccController == null || cccController.vgc == null) return;
        float validatedValue = cccController.vgc.ValidateAndClamp(rawInput, -1f, 1.0f, 0.0f);
        SetBrightness(validatedValue);
    }

    public void OnSaturationInputEndEdit(string rawInput)
    {
        if (cccController == null || cccController.vgc == null) return;
        float validatedValue = cccController.vgc.ValidateAndClamp(rawInput, 0f, 2.0f, 1.0f);
        SetSaturation(validatedValue);
    }

    public void OnContrastInputEndEdit(string rawInput)
    {
        if (cccController == null || cccController.vgc == null) return;
        float validatedValue = cccController.vgc.ValidateAndClamp(rawInput, 0f, 2.0f, 1.0f);
        SetContrast(validatedValue);
    }

    public void SetDefaultBrightness()
    {
        SetBrightness(0f);
    }

    public void SetDefaultSaturation()
    {
        SetSaturation(1f);
    }

    public void SetDefaultContrast()
    {
        SetContrast(1f);
    }
}
