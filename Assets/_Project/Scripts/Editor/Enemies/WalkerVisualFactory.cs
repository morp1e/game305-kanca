using System.Collections.Generic;
using System.IO;
using Game.Editor.Import;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Game.Editor.Enemies
{
    public static class WalkerVisualFactory
    {
        const string SheetPath = "Assets/_Project/Art/Enemies/Walker/walker-sheet.png";

        [MenuItem("Tools/Necrosword/Content/Visuals/Import Walker Art")]
        public static void Build()
        {
            string sidecarPath = SpriteSheetSidecar.ResolvePath(SheetPath);
            if (!File.Exists(SheetPath) || !SpriteSheetSidecar.TryParse(File.ReadAllText(sidecarPath),
                    out SpriteSheetSidecar sidecar))
            {
                throw new FileNotFoundException("Walker sprite sheet or sidecar is missing.", sidecarPath);
            }

            TextureImporter importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
            if (importer == null) throw new FileNotFoundException("Walker texture importer was not found.", SheetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = sidecar.ppu;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(sidecar.pivot[0], sidecar.pivot[1]);
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var existingIds = new Dictionary<string, GUID>();
            foreach (SpriteRect existing in provider.GetSpriteRects()) existingIds[existing.name] = existing.spriteID;

            importer.GetSourceTextureWidthAndHeight(out int textureWidth, out int textureHeight);
            var sprites = new List<SpriteRect>(sidecar.frames);
            for (int frame = 0; frame < sidecar.frames; frame++)
            {
                if (!PixelSpriteImporter.SpriteSheetGrid.TryGetFrameRect(textureWidth, textureHeight,
                        sidecar.frameWidth, sidecar.frameHeight, sidecar.columns, frame, out Rect rect))
                {
                    throw new InvalidDataException("Walker frame is outside the configured sprite grid: " + frame);
                }

                string name = "walker-sheet_" + frame;
                sprites.Add(new SpriteRect
                {
                    name = name,
                    rect = rect,
                    pivot = sidecar.PivotForFrame(frame, sidecar.pivot[0], sidecar.pivot[1]),
                    alignment = SpriteAlignment.Custom,
                    spriteID = existingIds.TryGetValue(name, out GUID spriteId) ? spriteId : GUID.Generate()
                });
            }

            provider.SetSpriteRects(sprites.ToArray());
            provider.Apply();
            AssetDatabase.ImportAsset(SheetPath, ImportAssetOptions.ForceUpdate);
            Debug.Log("Walker 23 frame sheet imported at 16 PPU with bottom-center pivots.");
        }
    }
}
