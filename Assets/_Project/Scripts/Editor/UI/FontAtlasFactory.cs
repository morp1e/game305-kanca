using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Game.Editor.UI
{
    /// <summary>Pixelify Sans için piksel boyutuna göre örneklenmiş statik TMP atlasları üretir.</summary>
    public static class FontAtlasFactory
    {
        const string SourcePath = "Assets/TextMesh Pro/Fonts/PixelifySans.ttf";
        const string UiFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/Pixelify Sans Bitmap.asset";
        const string SignFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/Pixelify Sans Bitmap 8px.asset";
        const string Characters = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
                                  "ÇĞİÖŞÜçğıöşüâîûÂÎÛ€“”‘’…";

        [MenuItem("Tools/Kanca/Turkce Piksel Font Atlaslarini Kur")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            Font source = AssetDatabase.LoadAssetAtPath<Font>(SourcePath);
            if (source == null)
                throw new InvalidOperationException("Pixelify Sans kaynak fontu bulunamadı: " + SourcePath);

            TMP_FontAsset uiFont = EnsureFontAsset(source, UiFontPath, 16, 512);
            EnsureFontAsset(source, SignFontPath, 8, 256);

            TMP_Settings settings = TMP_Settings.instance;
            if (settings == null)
                throw new InvalidOperationException("TMP Settings asseti bulunamadı.");
            TMP_Settings.defaultFontAsset = uiFont;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }

        static TMP_FontAsset EnsureFontAsset(Font source, string path, int pixelSize, int atlasSize)
        {
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null) return existing;

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(source, pixelSize, 1,
                GlyphRenderMode.RASTER_HINTED, atlasSize, atlasSize, AtlasPopulationMode.Dynamic, false);
            if (asset == null)
                throw new InvalidOperationException("Pixelify Sans atlası üretilemedi: " + path);

            asset.name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (!asset.TryAddCharacters(Characters, out string missing) || !string.IsNullOrEmpty(missing))
            {
                UnityEngine.Object.DestroyImmediate(asset);
                throw new InvalidOperationException("Pixelify Sans atlasında eksik glifler var: " + missing);
            }
            asset.atlasPopulationMode = AtlasPopulationMode.Static;

            AssetDatabase.CreateAsset(asset, path);
            foreach (Texture2D texture in asset.atlasTextures)
                if (texture != null) AssetDatabase.AddObjectToAsset(texture, asset);
            if (asset.material != null) AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
