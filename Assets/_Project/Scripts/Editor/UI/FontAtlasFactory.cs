using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Game.Editor.UI
{
    /// <summary>Jacquard and Jersey fonts, rasterized at clean integer multiples of their design grids.</summary>
    public static class FontAtlasFactory
    {
        public const string HeadPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/Jacquard 24 Bitmap.asset";
        public const string BodyPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/Jersey 10 Bitmap.asset";
        const string HeadSource = "Assets/TextMesh Pro/Fonts/Jacquard24/Jacquard24-Regular.ttf";
        const string BodySource = "Assets/TextMesh Pro/Fonts/Jersey10/Jersey10-Regular.ttf";
        public const string Characters = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "ÇĞİÖŞÜçğıöşüâîûÂÎÛ€“”‘’…";

        [MenuItem("Tools/Necrosword/Content/Piksel Font Atlaslarini Kur")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            var head = BuildFont(HeadSource, HeadPath, 129, 2048);
            var body = BuildFont(BodySource, BodyPath, 56, 2048);
            TMP_Settings.defaultFontAsset = body;
            EditorUtility.SetDirty(TMP_Settings.instance);
            AssetDatabase.SaveAssets();
            Debug.Log("Font atlasları hazır: Jacquard 24 @129 (43 px doğalın 3 katı), Jersey 10 @56 (18⅔ px doğalın 3 katı). " + head.name + ", " + body.name);
        }

        static TMP_FontAsset BuildFont(string sourcePath, string path, int sampling, int atlasSize)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null) throw new InvalidOperationException("Kaynak font bulunamadı: " + sourcePath);
            var current = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (current != null) AssetDatabase.DeleteAsset(path);
            var asset = TMP_FontAsset.CreateFontAsset(source, sampling, 2, GlyphRenderMode.RASTER_HINTED,
                atlasSize, atlasSize, AtlasPopulationMode.Dynamic, false);
            if (asset == null) throw new InvalidOperationException("Atlas üretilemedi: " + path);
            asset.name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (!asset.TryAddCharacters(Characters, out string missing) || !string.IsNullOrEmpty(missing))
            {
                UnityEngine.Object.DestroyImmediate(asset);
                throw new InvalidOperationException("Atlas glifleri eksik: " + missing);
            }
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            foreach (var texture in asset.atlasTextures)
                if (texture != null) { texture.filterMode = FilterMode.Point; texture.anisoLevel = 0; texture.mipMapBias = 0; }
            AssetDatabase.CreateAsset(asset, path);
            foreach (var texture in asset.atlasTextures) if (texture != null) AssetDatabase.AddObjectToAsset(texture, asset);
            if (asset.material != null) AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
