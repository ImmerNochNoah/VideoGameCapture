using System.Collections.Generic;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// Range conversion and the three picture adjustments. All four feed the capture
    /// shader's uniforms; none of them changes what the card sends.
    /// </summary>
    public sealed class PicturePage : SettingsPage
    {
        VgcDropdown _range;
        VgcSlider _brightness, _contrast, _saturation;

        protected override void Build(VisualElement p)
        {
            var range = Group(p, "COLOR RANGE");
            _range = VgcDropdown.Create(
                Setting(range, "Range conversion", "Set this if blacks look grey or crushed."), null,
                new List<string>
                {
                    "Off (pass-through)",
                    "Limited → Full (fixes a washed-out, grey picture)",
                    "Full → Limited (fixes crushed blacks)",
                }, S.rangeMode, i =>
                {
                    S.rangeMode = i;
                    Save();
                });
            Hint(p, "If blacks look grey, your console outputs limited range: pick \"Limited → Full\" (or set the console to Full/RGB).");

            var adjust = Group(p, "ADJUSTMENTS");
            _brightness = VgcSlider.Create(WideSetting(adjust, "Brightness"), null, -1f, 1f, S.brightness, 0f, "0.00",
                v => { S.brightness = v; Save(); });
            _contrast = VgcSlider.Create(WideSetting(adjust, "Contrast"), null, 0f, 2f, S.contrast, 1f, "0.00",
                v => { S.contrast = v; Save(); });
            _saturation = VgcSlider.Create(WideSetting(adjust, "Saturation"), null, 0f, 2f, S.saturation, 1f, "0.00",
                v => { S.saturation = v; Save(); });

            TextButton(Row(p), "Reset picture", () =>
            {
                S.ResetPicture();
                Save();
                // ResetPicture has already written the settings, so the controls only need
                // to catch up with them.
                _range.SetValueWithoutNotify(_range.choices[S.rangeMode]);
                _brightness.value = S.brightness;
                _contrast.value = S.contrast;
                _saturation.value = S.saturation;
            });
        }
    }
}
