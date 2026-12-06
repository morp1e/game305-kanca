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
        const int NativeRasterSize = 16;
        const string Characters = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
                                  "ÇĞİÖŞÜçğıöşüâîûÂÎÛ€“”‘’…";

        [MenuItem("Tools/Kanca/Turkce Piksel Font Atlaslarini Kur")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            Font source = AssetDatabase.LoadAssetAtPath<Font>(SourcePath);
            if (source == null)
                throw new InvalidOperationException("Pixelify Sans kaynak fontu bulunamadı: " + SourcePath);

            TMP_FontAsset uiFont = EnsureFontAsset(source, UiFontPath, NativeRasterSize, 1024);
            EnsureFontAsset(source, SignFontPath, 8, 512);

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
            if (existing != null && IsCurrentRasterAsset(existing, pixelSize))
            {
                SetPointFiltering(existing);
                return existing;
            }
            if (existing != null)
            {
                if (!AssetDatabase.DeleteAsset(path))
                    throw new InvalidOperationException("Pixelify Sans atlası yenilenemedi: " + path);
                AssetDatabase.Refresh();
            }

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(source, pixelSize, 2,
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
            SetPointFiltering(asset);

            AssetDatabase.CreateAsset(asset, path);
            foreach (Texture2D texture in asset.atlasTextures)
                if (texture != null) AssetDatabase.AddObjectToAsset(texture, asset);
            if (asset.material != null) AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        static bool IsCurrentRasterAsset(TMP_FontAsset asset, int pixelSize)
        {
            if (asset.faceInfo.pointSize != pixelSize || asset.atlasRenderMode != GlyphRenderMode.RASTER_HINTED ||
                asset.atlasPopulationMode != AtlasPopulationMode.Static)
                return false;
            foreach (char character in Characters)
                if (!asset.characterLookupTable.ContainsKey(character)) return false;
            foreach (Texture2D texture in asset.atlasTextures)
                if (texture != null && (texture.filterMode != FilterMode.Point || texture.mipmapCount != 1)) return false;
            return true;
        }

        static void SetPointFiltering(TMP_FontAsset asset)
        {
            foreach (Texture2D texture in asset.atlasTextures)
            {
                if (texture == null) continue;
                texture.filterMode = FilterMode.Point;
                texture.anisoLevel = 0;
                texture.mipMapBias = 0f;
                EditorUtility.SetDirty(texture);
            }
            EditorUtility.SetDirty(asset);
        }
    }
}
