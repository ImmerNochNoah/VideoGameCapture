using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Manages the Minecraft-style RetroPacks folder next to Settings.json.
/// Seeds built-in default packs + README on first run, scans folder and standalone JSON packs,
/// and loads optional PNG Color LUT (256x16) and Bezel overlay textures.
/// </summary>
public class RetroPackManager : MonoBehaviour
{
    public const string RetroPacksFolderName = "RetroPacks";
    public const string NonePackId = "None";

    public string PacksFolderPath { get; private set; }
    public IReadOnlyList<RetroPackEntry> AvailablePacks => _packs;

    private readonly List<RetroPackEntry> _packs = new List<RetroPackEntry>();
    private bool _initialized;

    public void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        string baseDir = VgcConfigPath.ResolveWritableApplicationPath();
        PacksFolderPath = Path.Combine(baseDir, RetroPacksFolderName);

        EnsureFolderAndDefaultPacks();
        ReloadPacks();
        _initialized = true;
    }

    public void EnsureFolderAndDefaultPacks()
    {
        if (string.IsNullOrEmpty(PacksFolderPath))
        {
            string baseDir = VgcConfigPath.ResolveWritableApplicationPath();
            PacksFolderPath = Path.Combine(baseDir, RetroPacksFolderName);
        }

        try
        {
            if (!Directory.Exists(PacksFolderPath))
            {
                Directory.CreateDirectory(PacksFolderPath);
                Debug.Log($"[VGC Retro] Created RetroPacks folder: {PacksFolderPath}");
            }

            string readmePath = Path.Combine(PacksFolderPath, "README.txt");
            if (!File.Exists(readmePath))
            {
                File.WriteAllText(readmePath, BuildReadmeContent(), new UTF8Encoding(false));
            }

            SeedDefaultPack("Sony_Trinitron_CRT", new RetroPackPreset
            {
                name = "Sony Trinitron CRT",
                author = "VGC Built-In",
                description = "Aperture-grille CRT with gentle curvature, warm scanlines and subtle halation.",
                curvature = 0.26f,
                cornerRadius = 0.025f,
                vignette = 0.32f,
                scanlineStrength = 0.42f,
                scanlineDensity = 240f,
                maskType = (int)CrtMaskType.ApertureGrille,
                maskStrength = 0.24f,
                chromaShift = 0.0014f,
                compositeBleed = 0.10f,
                halation = 0.16f,
                noise = 0.01f
            });

            SeedDefaultPack("90s_Composite_TV", new RetroPackPreset
            {
                name = "90s Composite TV",
                author = "VGC Built-In",
                description = "Classic living-room CRT television over composite video with slot mask and chroma bleed.",
                curvature = 0.42f,
                cornerRadius = 0.045f,
                vignette = 0.45f,
                scanlineStrength = 0.50f,
                scanlineDensity = 240f,
                maskType = (int)CrtMaskType.SlotMask,
                maskStrength = 0.32f,
                chromaShift = 0.0028f,
                compositeBleed = 0.42f,
                halation = 0.22f,
                noise = 0.025f
            });

            SeedDefaultPack("Sharp_Pixel_Arcade", new RetroPackPreset
            {
                name = "Sharp Pixel Arcade",
                author = "VGC Built-In",
                description = "Flat arcade monitor with crisp scanlines and shadow mask without heavy distortion.",
                curvature = 0.0f,
                cornerRadius = 0.0f,
                vignette = 0.12f,
                scanlineStrength = 0.32f,
                scanlineDensity = 240f,
                maskType = (int)CrtMaskType.ShadowMask,
                maskStrength = 0.18f,
                chromaShift = 0.0f,
                compositeBleed = 0.0f,
                halation = 0.08f,
                noise = 0.0f
            });

            SeedGameBoyDmgPack();

            SeedDefaultPack("VHS_Camcorder", new RetroPackPreset
            {
                name = "VHS Camcorder",
                author = "VGC Built-In",
                description = "Analog VHS tape look with horizontal chroma smear, grain and soft RGB convergence.",
                curvature = 0.08f,
                cornerRadius = 0.0f,
                vignette = 0.38f,
                scanlineStrength = 0.22f,
                scanlineDensity = 320f,
                maskType = (int)CrtMaskType.None,
                maskStrength = 0.0f,
                chromaShift = 0.0045f,
                compositeBleed = 0.65f,
                halation = 0.18f,
                noise = 0.065f
            });
        }
        catch (Exception ex)
        {
            Debug.LogError($"[VGC Retro] Failed to initialize RetroPacks folder: {ex.Message}");
        }
    }

    public void ReloadPacks()
    {
        if (string.IsNullOrEmpty(PacksFolderPath))
        {
            string baseDir = VgcConfigPath.ResolveWritableApplicationPath();
            PacksFolderPath = Path.Combine(baseDir, RetroPacksFolderName);
        }

        _packs.Clear();
        _packs.Add(RetroPackEntry.CreateNone());

        if (!Directory.Exists(PacksFolderPath))
        {
            return;
        }

        var discovered = new List<RetroPackEntry>();
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { NonePackId };

        // 1. Folder-based packs: RetroPacks/<FolderName>/pack.json
        try
        {
            string[] subDirs = Directory.GetDirectories(PacksFolderPath);
            foreach (string dir in subDirs)
            {
                string packJsonPath = Path.Combine(dir, "pack.json");
                if (!File.Exists(packJsonPath))
                {
                    continue;
                }

                string folderId = Path.GetFileName(dir);
                if (TryLoadPackFile(packJsonPath, folderId, dir, out RetroPackEntry entry) && seenIds.Add(entry.Id))
                {
                    discovered.Add(entry);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VGC Retro] Error scanning RetroPacks subdirectories: {ex.Message}");
        }

        // 2. Standalone JSON presets: RetroPacks/<PresetName>.json
        try
        {
            string[] jsonFiles = Directory.GetFiles(PacksFolderPath, "*.json", SearchOption.TopDirectoryOnly);
            foreach (string jsonPath in jsonFiles)
            {
                string fileId = Path.GetFileNameWithoutExtension(jsonPath);
                if (TryLoadPackFile(jsonPath, fileId, PacksFolderPath, out RetroPackEntry entry) && seenIds.Add(entry.Id))
                {
                    discovered.Add(entry);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VGC Retro] Error scanning standalone RetroPacks JSON files: {ex.Message}");
        }

        discovered.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));
        _packs.AddRange(discovered);

        Debug.Log($"[VGC Retro] Loaded {discovered.Count} retro pack(s) from {PacksFolderPath}");
    }

    public RetroPackEntry FindPackById(string packId)
    {
        if (!_initialized)
        {
            Initialize();
        }

        if (string.IsNullOrEmpty(packId) || packId.Equals(NonePackId, StringComparison.OrdinalIgnoreCase))
        {
            return _packs[0];
        }

        for (int i = 0; i < _packs.Count; i++)
        {
            if (_packs[i].Id.Equals(packId, StringComparison.OrdinalIgnoreCase) ||
                _packs[i].DisplayName.Equals(packId, StringComparison.OrdinalIgnoreCase))
            {
                return _packs[i];
            }
        }

        return _packs[0];
    }

    public int GetPackIndex(string packId)
    {
        if (!_initialized)
        {
            Initialize();
        }

        if (string.IsNullOrEmpty(packId) || packId.Equals(NonePackId, StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        for (int i = 0; i < _packs.Count; i++)
        {
            if (_packs[i].Id.Equals(packId, StringComparison.OrdinalIgnoreCase) ||
                _packs[i].DisplayName.Equals(packId, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return 0;
    }

    public void LoadPackTextures(RetroPackEntry entry, out Texture2D lutTexture, out Texture2D bezelTexture)
    {
        lutTexture = null;
        bezelTexture = null;

        if (entry == null || entry.IsNone || entry.Preset == null || string.IsNullOrEmpty(entry.BaseDirectory))
        {
            return;
        }

        if (!string.IsNullOrEmpty(entry.Preset.lutFile))
        {
            lutTexture = LoadTextureSafe(entry.BaseDirectory, entry.Preset.lutFile, "LUT");
        }

        if (!string.IsNullOrEmpty(entry.Preset.bezelFile))
        {
            bezelTexture = LoadTextureSafe(entry.BaseDirectory, entry.Preset.bezelFile, "Bezel");
        }
    }

    public void OpenPacksFolderInExplorer()
    {
        EnsureFolderAndDefaultPacks();

        try
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{PacksFolderPath}\"",
                UseShellExecute = true
            });
#else
            Application.OpenURL("file://" + PacksFolderPath);
#endif
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VGC Retro] Failed to open RetroPacks folder with explorer ({ex.Message}). Trying OpenURL fallback.");
            Application.OpenURL("file://" + PacksFolderPath);
        }
    }

    private static bool TryLoadPackFile(string jsonPath, string fallbackId, string baseDir, out RetroPackEntry entry)
    {
        entry = null;
        try
        {
            string rawJson = File.ReadAllText(jsonPath, Encoding.UTF8);
            RetroPackPreset preset = JsonUtility.FromJson<RetroPackPreset>(rawJson);
            if (preset == null)
            {
                return false;
            }

            string displayName = string.IsNullOrWhiteSpace(preset.name) ? fallbackId : preset.name.Trim();
            entry = new RetroPackEntry
            {
                Id = fallbackId,
                DisplayName = displayName,
                BaseDirectory = baseDir,
                Preset = preset,
                IsNone = false
            };
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VGC Retro] Skipped invalid pack '{jsonPath}': {ex.Message}");
            return false;
        }
    }

    private static Texture2D LoadTextureSafe(string baseDir, string relativeFile, string label)
    {
        try
        {
            string fullPath = Path.GetFullPath(Path.Combine(baseDir, relativeFile));
            string normalizedBase = Path.GetFullPath(baseDir);

            // Prevent path traversal outside the pack directory
            if (!fullPath.StartsWith(normalizedBase, StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning($"[VGC Retro] Rejected {label} path outside pack folder: '{relativeFile}'");
                return null;
            }

            if (!File.Exists(fullPath))
            {
                Debug.LogWarning($"[VGC Retro] {label} file not found: '{fullPath}'");
                return null;
            }

            byte[] bytes = File.ReadAllBytes(fullPath);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            if (!tex.LoadImage(bytes, false))
            {
                Destroy(tex);
                Debug.LogWarning($"[VGC Retro] Failed to decode {label} PNG: '{fullPath}'");
                return null;
            }

            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.name = $"Retro_{label}_{Path.GetFileName(fullPath)}";
            return tex;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VGC Retro] Error loading {label} '{relativeFile}': {ex.Message}");
            return null;
        }
    }

    private void SeedDefaultPack(string folderName, RetroPackPreset preset)
    {
        string packDir = Path.Combine(PacksFolderPath, folderName);
        string packJson = Path.Combine(packDir, "pack.json");
        if (File.Exists(packJson))
        {
            return;
        }

        Directory.CreateDirectory(packDir);
        string json = JsonUtility.ToJson(preset, true);
        File.WriteAllText(packJson, json, new UTF8Encoding(false));
    }

    private void SeedGameBoyDmgPack()
    {
        string packDir = Path.Combine(PacksFolderPath, "GameBoy_DMG_LCD");
        string packJson = Path.Combine(packDir, "pack.json");
        string lutPath = Path.Combine(packDir, "lut.png");

        if (!File.Exists(packJson))
        {
            Directory.CreateDirectory(packDir);
            var preset = new RetroPackPreset
            {
                name = "GameBoy DMG LCD",
                author = "VGC Built-In",
                description = "Classic 4-shade olive-green DMG palette with handheld dot-matrix LCD pixel grid.",
                curvature = 0.0f,
                cornerRadius = 0.0f,
                vignette = 0.18f,
                scanlineStrength = 0.0f,
                scanlineDensity = 144f,
                maskType = (int)CrtMaskType.None,
                maskStrength = 0.0f,
                chromaShift = 0.0f,
                compositeBleed = 0.0f,
                halation = 0.0f,
                noise = 0.01f,
                lcdGrid = 0.72f,
                pixelScale = 144f,
                lutFile = "lut.png",
                lutStrength = 1.0f
            };
            File.WriteAllText(packJson, JsonUtility.ToJson(preset, true), new UTF8Encoding(false));
        }

        if (!File.Exists(lutPath))
        {
            GenerateGameBoyDmgLutPng(lutPath);
        }
    }

    private static void GenerateGameBoyDmgLutPng(string outputPath)
    {
        // Standard 256x16 2D Color LUT strip (16 blue slices of 16x16 R/G tiles)
        Color[] palette =
        {
            new Color(0.059f, 0.220f, 0.059f, 1f), // #0F380F darkest olive
            new Color(0.188f, 0.384f, 0.188f, 1f), // #306230 dark olive
            new Color(0.545f, 0.675f, 0.059f, 1f), // #8BAC0F light olive
            new Color(0.608f, 0.737f, 0.059f, 1f)  // #9BBC0F brightest olive
        };

        Texture2D lut = new Texture2D(256, 16, TextureFormat.RGBA32, false, false);
        try
        {
            for (int b = 0; b < 16; b++)
            {
                float bf = b / 15f;
                for (int g = 0; g < 16; g++)
                {
                    float gf = g / 15f;
                    for (int r = 0; r < 16; r++)
                    {
                        float rf = r / 15f;
                        float luma = 0.2126f * rf + 0.7152f * gf + 0.0722f * bf;
                        int idx = Mathf.Clamp(Mathf.FloorToInt(luma * palette.Length), 0, palette.Length - 1);
                        lut.SetPixel(b * 16 + r, g, palette[idx]);
                    }
                }
            }

            lut.Apply(false, false);
            byte[] pngBytes = lut.EncodeToPNG();
            File.WriteAllBytes(outputPath, pngBytes);
        }
        finally
        {
            Destroy(lut);
        }
    }

    private static string BuildReadmeContent()
    {
        return
@"VideoGameCapture (VGC) - RetroPacks Folder
==========================================

How to install a community Retro Pack:
1. Drop a pack folder containing 'pack.json' (and optional 'lut.png' / 'bezel.png')
   OR drop a standalone '.json' preset file directly into this folder.
2. In VGC, open Settings -> Retro Settings -> click 'Reload Packs'.
3. Pick your new pack from the 'Retro Pack' dropdown!

Optional PNG assets inside a pack folder:
- lutFile:   A 256x16 PNG Color LUT strip (16x16x16, standard Unity/OBS strip format).
             See GameBoy_DMG_LCD/lut.png for a ready-to-use example.
- bezelFile: A transparent PNG TV/Monitor frame (e.g. 1920x1080) overlaid on top of the capture feed.

Mask Types ('maskType' in pack.json):
- 0 = None
- 1 = Aperture Grille (Sony Trinitron vertical stripes)
- 2 = Shadow Mask (classic triad dots)
- 3 = Slot Mask (90s consumer TV brick pattern)
";
    }
}
