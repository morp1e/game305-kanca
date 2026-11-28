using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Editor.Import;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Game.Editor.Brute
{
    public static class BruteArtFactory
    {
        const string Art = "Assets/_Project/Art/Enemies/Brute";
        static readonly string[] Sheets =
        {
            Art + "/brute-sheet.png",
            Art + "/brute-model-sheet.png"
        };

        [MenuItem("Tools/Kanca/Brute/Görsel Setini Kur")]
        public static void Build()
        {
            foreach (string path in Sheets)
            {
                if (!ConfigureSheet(path))
                    throw new InvalidOperationException("Brute sprite sheet kurulamadı: " + path);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Brute görsel sheet'leri 16 PPU, alt-orta pivot ve tam kare dilimleriyle kuruldu.");
        }

        static bool ConfigureSheet(string path)
        {
            string sidecarPath = SpriteSheetSidecar.ResolvePath(path);
            if (!File.Exists(path) || !File.Exists(sidecarPath)
                || !SpriteSheetSidecar.TryParse(File.ReadAllText(sidecarPath), out SpriteSheetSidecar sidecar))
                return false;

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return false;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = sidecar.ppu;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = PixelSpriteImporter.RequiredMaxTextureSize(
                sidecar.frameWidth * sidecar.frames, sidecar.frameHeight);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(sidecar.pivot[0], sidecar.pivot[1]);
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return false;
            importer.GetSourceTextureWidthAndHeight(out int textureWidth, out int textureHeight);
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var existingIds = new Dictionary<string, GUID>();
            foreach (SpriteRect existing in provider.GetSpriteRects())
                existingIds[existing.name] = existing.spriteID;

            int columns = PixelSpriteImporter.SpriteSheetGrid.CalculateColumns(
                textureWidth, sidecar.frameWidth, sidecar.columns);
            string baseName = Path.GetFileNameWithoutExtension(path);
            var spriteRects = new List<SpriteRect>(sidecar.frames);
            for (int frame = 0; frame < sidecar.frames; frame++)
            {
                if (!PixelSpriteImporter.SpriteSheetGrid.TryGetFrameRect(textureWidth, textureHeight,
                    sidecar.frameWidth, sidecar.frameHeight, columns, frame, out Rect rect))
                    return false;

                string spriteName = baseName + "_" + frame;
                spriteRects.Add(new SpriteRect
                {
                    name = spriteName,
                    rect = rect,
                    pivot = sidecar.PivotForFrame(frame, sidecar.pivot[0], sidecar.pivot[1]),
                    alignment = SpriteAlignment.Custom,
                    spriteID = existingIds.TryGetValue(spriteName, out GUID spriteId) ? spriteId : GUID.Generate()
                });
            }

            provider.SetSpriteRects(spriteRects.ToArray());
            provider.Apply();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count() == sidecar.frames;
        }
    }
}
