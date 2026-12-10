using UnityEditor;
using UnityEngine;

namespace VGC.EditorTools
{
    /// <summary>
    /// Import settings for the interface textures, applied on import so they are not something
    /// a contributor has to remember to tick.
    ///
    /// Icons are authored at 48x48 and drawn at 24px, so they are 1:1 on a 200% display and
    /// downsample cleanly on a 100% one. Mipmaps are the reason the old icon set looked soft at
    /// small sizes: with mipmaps on, UI Toolkit samples a blurred level. Compression is off
    /// because block compression leaves visible fringes on 2px strokes over a dark panel.
    /// </summary>
    sealed class UiAssetImport : AssetPostprocessor
    {
        const string IconFolder = "Assets/VGC/UI/Icons/";
        const string BrandFolder = "Assets/VGC/UI/Brand/";

        void OnPreprocessTexture()
        {
            bool isIcon = assetPath.StartsWith(IconFolder);
            bool isBrand = assetPath.StartsWith(BrandFolder);
            if (!isIcon && !isBrand) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.sRGBTexture = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = isIcon ? 64 : 1024;
        }
    }
}
