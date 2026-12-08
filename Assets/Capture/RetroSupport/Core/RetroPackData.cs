using System;

[Serializable]
public class RetroPackPreset
{
    public string name = "Custom Retro Pack";
    public string author = "Community";
    public string description = "";

    // CRT Geometry
    public float curvature = 0f;
    public float cornerRadius = 0f;
    public float vignette = 0f;

    // Scanlines & Phosphor Mask
    public float scanlineStrength = 0f;
    public float scanlineDensity = 240f;
    public int maskType = 0; // 0=None, 1=ApertureGrille, 2=ShadowMask, 3=SlotMask
    public float maskStrength = 0f;

    // Analog / Composite / Glow
    public float chromaShift = 0f;
    public float compositeBleed = 0f;
    public float halation = 0f;
    public float noise = 0f;

    // Handheld LCD / Pixel Grid
    public float lcdGrid = 0f;
    public float pixelScale = 0f; // 0 = native source resolution

    // Optional PNG Color LUT (256x16 strip)
    public string lutFile = "";
    public float lutStrength = 0f;

    // Optional PNG Bezel Overlay (e.g. 1920x1080 transparent TV frame)
    public string bezelFile = "";
    public float bezelOpacity = 1f;
    public bool bezelPreserveAspect = false;
}

public class RetroPackEntry
{
    public string Id;
    public string DisplayName;
    public string BaseDirectory;
    public RetroPackPreset Preset;
    public bool IsNone;

    public static RetroPackEntry CreateNone()
    {
        return new RetroPackEntry
        {
            Id = "None",
            DisplayName = "None",
            BaseDirectory = string.Empty,
            Preset = null,
            IsNone = true
        };
    }
}
