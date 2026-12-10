using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace VGC.EditorTools
{
    /// <summary>
    /// Builds the SDF font assets and the PanelTextSettings the interface uses, and points
    /// VGCPanelSettings at them. Run from the menu, or headless:
    ///   Unity -batchmode -projectPath . -executeMethod VGC.EditorTools.FontAssetBuilder.Build -quit
    ///
    /// Until this ran, no stylesheet set -unity-font-definition and both PanelSettings had
    /// textSettings: {fileID: 0}, so every label in VGC rendered in Unity's built-in
    /// LiberationSans fallback. That is the single biggest reason the old UI looked generic.
    ///
    /// Padding is deliberate and not a default: USS has no box-shadow, so text sitting over
    /// bright video relies on text-shadow, and text-shadow only renders if the SDF atlas has
    /// spare pixels around each glyph to bleed into.
    /// </summary>
    public static class FontAssetBuilder
    {
        const string FontFolder = "Assets/VGC/UI/Fonts";
        const string SettingsPath = "Assets/VGC/Resources/VGC/UI/VgcTextSettings.asset";
        const string PanelSettingsPath = "Assets/VGC/Resources/VGC/UI/VGCPanelSettings.asset";

        // 90pt sampling with 9px padding is the usual SDF ratio: enough gradient for
        // text-shadow without wasting atlas space. Dynamic population keeps the atlas small
        // and still covers any glyph the UI asks for.
        const int SamplingPointSize = 90;
        const int AtlasPadding = 9;
        const int AtlasSize = 1024;

        // Inter Regular is the body face; the rest are referenced by name from USS.
        static readonly string[] Faces =
        {
            "Inter-Regular", "Inter-Medium", "Inter-SemiBold", "JetBrainsMono-Regular",
        };

        /// <summary>
        /// Checks that every asset the stylesheets name actually exists, and that the panel has
        /// text settings. A mistyped url() in USS does not fail the build: the text silently
        /// falls back to LiberationSans and the icon silently draws nothing, which is how the
        /// interface ended up with no typography in the first place. Run headless:
        ///   Unity -batchmode -projectPath . -executeMethod VGC.EditorTools.FontAssetBuilder.Validate -quit
        /// </summary>
        [MenuItem("VGC/Validate UI Assets")]
        public static void Validate()
        {
            int problems = 0;

            foreach (string face in Faces)
            {
                string path = $"{FontFolder}/{face}-SDF.asset";
                if (AssetDatabase.LoadAssetAtPath<FontAsset>(path) == null)
                {
                    Debug.LogError($"[VGC] Font asset missing: {path}");
                    problems++;
                }
            }

            var textSettings = AssetDatabase.LoadAssetAtPath<PanelTextSettings>(SettingsPath);
            if (textSettings == null)
            {
                Debug.LogError($"[VGC] Text settings missing: {SettingsPath}");
                problems++;
            }
            else if (textSettings.defaultFontAsset == null)
            {
                Debug.LogError("[VGC] Text settings has no default font asset");
                problems++;
            }

            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (panel == null)
            {
                Debug.LogError($"[VGC] Missing {PanelSettingsPath}");
                problems++;
            }
            else
            {
                if (panel.textSettings == null)
                {
                    Debug.LogError("[VGC] PanelSettings.textSettings is unset: all text would " +
                                   "render in the built-in fallback font");
                    problems++;
                }
                if (panel.scaleMode != PanelScaleMode.ConstantPixelSize)
                {
                    Debug.LogError($"[VGC] PanelSettings.scaleMode is {panel.scaleMode}, " +
                                   "expected ConstantPixelSize");
                    problems++;
                }
            }

            // Every url() the stylesheets reference, resolved as an asset.
            int images = 0;
            foreach (string sheet in new[] { "Assets/VGC/Resources/VGC/UI/Tokens.uss",
                                             "Assets/VGC/Resources/VGC/UI/Theme.uss" })
            {
                string text = System.IO.File.Exists(sheet) ? System.IO.File.ReadAllText(sheet) : null;
                if (text == null)
                {
                    Debug.LogError($"[VGC] Stylesheet missing: {sheet}");
                    problems++;
                    continue;
                }

                foreach (var m in System.Text.RegularExpressions.Regex.Matches(text, @"url\(""([^""]+)""\)"))
                {
                    string raw = ((System.Text.RegularExpressions.Match)m).Groups[1].Value;
                    string assetPath = raw.StartsWith("/") ? raw.Substring(1) : raw;
                    if (AssetDatabase.LoadAssetAtPath<Object>(assetPath) == null)
                    {
                        Debug.LogError($"[VGC] {System.IO.Path.GetFileName(sheet)} references a " +
                                       $"missing asset: {raw}");
                        problems++;
                    }
                    else images++;
                }
            }

            if (problems > 0)
            {
                Debug.LogError($"[VGC] UI asset validation: {problems} problem(s)");
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"[VGC] UI asset validation passed: {Faces.Length} font assets, " +
                      $"{images} stylesheet url() references resolved, panel is " +
                      $"{panel.scaleMode} with text settings set");
        }

        [MenuItem("VGC/Build Font Assets")]
        public static void Build()
        {
            var created = new List<FontAsset>();

            foreach (string face in Faces)
            {
                string ttf = $"{FontFolder}/{face}.ttf";
                var font = AssetDatabase.LoadAssetAtPath<Font>(ttf);
                if (font == null)
                {
                    Debug.LogError($"[VGC] Missing font file: {ttf}");
                    return;
                }

                string assetPath = $"{FontFolder}/{face}-SDF.asset";
                var existing = AssetDatabase.LoadAssetAtPath<FontAsset>(assetPath);
                if (existing != null)
                {
                    created.Add(existing);
                    continue;
                }

                var fontAsset = FontAsset.CreateFontAsset(
                    font, SamplingPointSize, AtlasPadding, GlyphRenderMode.SDFAA,
                    AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, enableMultiAtlasSupport: true);

                fontAsset.name = face + "-SDF";
                AssetDatabase.CreateAsset(fontAsset, assetPath);

                // The atlas texture and material are sub-assets, or they are lost on reload.
                if (fontAsset.atlasTextures != null)
                {
                    foreach (var tex in fontAsset.atlasTextures)
                    {
                        if (tex != null) AssetDatabase.AddObjectToAsset(tex, fontAsset);
                    }
                }
                if (fontAsset.material != null) AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

                created.Add(fontAsset);
            }

            // --- PanelTextSettings -------------------------------------------------------
            var textSettings = AssetDatabase.LoadAssetAtPath<PanelTextSettings>(SettingsPath);
            if (textSettings == null)
            {
                textSettings = ScriptableObject.CreateInstance<PanelTextSettings>();
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                AssetDatabase.CreateAsset(textSettings, SettingsPath);
            }

            textSettings.defaultFontAsset = created[0];
            textSettings.fallbackFontAssets = new List<FontAsset>(created);
            EditorUtility.SetDirty(textSettings);

            // --- point the panel at them -------------------------------------------------
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (panel == null)
            {
                Debug.LogError($"[VGC] Missing {PanelSettingsPath}");
                return;
            }

            panel.textSettings = textSettings;
            EditorUtility.SetDirty(panel);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[VGC] Font assets: {created.Count} faces, default '{created[0].name}', " +
                      $"{SamplingPointSize}pt sampling, {AtlasPadding}px padding, " +
                      $"text settings at {SettingsPath}");
        }
    }
}
