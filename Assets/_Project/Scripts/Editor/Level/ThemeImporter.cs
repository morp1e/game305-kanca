using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Level;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Editor.Level
{
    public static class ThemeImporter
    {
        const string ThemeFolder = "Assets/_Project/Data/Levels/Themes/";
        const string TileFolder = ThemeFolder + "Tiles/";

        public static LevelThemeData Import(string themeId, string assetFolder = null)
        {
            if (!IsSafeName(themeId))
                throw new FormatException("Tema kimliği dosya adı olarak kullanılamaz.");
            string jsonPath = ThemeFolder + themeId + ".theme.json";
            if (!File.Exists(jsonPath)) throw new FileNotFoundException("Tema JSON dosyası bulunamadı: " + jsonPath);
            var theme = LevelThemeJsonParser.Parse(File.ReadAllText(jsonPath));
            if (!string.Equals(theme.Id, themeId, StringComparison.Ordinal)) throw new FormatException($"Tema kimliği dosya adıyla uyuşmuyor: {theme.Id}.");
            string outputFolder = string.IsNullOrWhiteSpace(assetFolder) ? TileFolder + theme.Id : assetFolder.TrimEnd('/');

            var coordinates = CollectCoordinates(theme);
            foreach (var sheet in theme.Sheets)
            {
                string path = sheet.Value.Path;
                if (!IsSafeName(sheet.Key) || string.IsNullOrWhiteSpace(path) || !path.StartsWith("Assets/", StringComparison.Ordinal) || path.Contains(".."))
                    throw new FormatException($"'{sheet.Key}' sayfa yolu Assets/ altında olmalı.");
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new FileNotFoundException("Tema sayfası bulunamadı: " + path);
                bool changed = ConfigureSheet(importer, sheet.Value.TileSize, theme.PixelsPerUnit);
                if (changed) importer.SaveAndReimport();
                CreateTiles(theme, sheet.Key, path, coordinates[sheet.Key], outputFolder);
            }
            ThemeTileFactory.CreateSurfaceAssets(theme, outputFolder);
            AssetDatabase.SaveAssets();
            return theme;
        }

        public static Tile GetTile(string themeId, string sheetName, LevelThemeTile coordinate, string assetFolder = null)
        {
            string path = TilePath(themeId, sheetName, coordinate, assetFolder);
            return AssetDatabase.LoadAssetAtPath<Tile>(path);
        }

        static bool ConfigureSheet(TextureImporter importer, int tileSize, int pixelsPerUnit)
        {
            if (tileSize <= 0 || pixelsPerUnit <= 0) throw new FormatException("tileSize ve pixelsPerUnit pozitif olmalı.");
            bool changed = importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Multiple
                || !Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit)
                || importer.filterMode != FilterMode.Point
                || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.mipmapEnabled;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width <= 0 || height <= 0) throw new FileNotFoundException("Tema PNG okunamadı: " + importer.assetPath);
            int columns = width / tileSize;
            int rows = height / tileSize;
            if (columns * tileSize != width || rows * tileSize != height)
                throw new FormatException($"Tema sayfası boyutu tileSize ile bölünmüyor: {importer.assetPath}.");
            string baseName = Path.GetFileNameWithoutExtension(importer.assetPath);
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var existing = provider.GetSpriteRects().ToDictionary(rect => rect.name, rect => rect.spriteID);
            var sprites = new SpriteRect[columns * rows];
            for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
            {
                int index = row * columns + column;
                string spriteName = $"{baseName}_{column}_{row}";
                sprites[index] = new SpriteRect
                {
                    name = spriteName,
                    spriteID = existing.TryGetValue(spriteName, out var id) ? id : GUID.Generate(),
                    rect = new Rect(column * tileSize, height - (row + 1) * tileSize, tileSize, tileSize),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(.5f, .5f)
                };
            }
            provider.SetSpriteRects(sprites);
            provider.Apply();
            return changed;
        }

        static Dictionary<string, HashSet<LevelThemeTile>> CollectCoordinates(LevelThemeData theme)
        {
            var coordinates = new Dictionary<string, HashSet<LevelThemeTile>>();
            foreach (var sheet in theme.Sheets.Keys) coordinates.Add(sheet, new HashSet<LevelThemeTile>());
            foreach (var surface in theme.Surfaces.Values)
            {
                Add(surface.Sheet, surface.Fill);
                Add(surface.Sheet, surface.FillPattern);
                foreach (var rule in surface.Rules.Values) Add(surface.Sheet, rule);
                foreach (var rule in surface.RulePatterns.Values) Add(surface.Sheet, rule);
            }
            return coordinates;

            void Add(string sheet, IEnumerable<LevelThemeTile> tiles)
            {
                foreach (var tile in tiles)
                {
                    if (tile.Column < 0 || tile.Row < 0) throw new FormatException("Karo koordinatı negatif olamaz.");
                    coordinates[sheet].Add(tile);
                }
            }
        }

        static void CreateTiles(LevelThemeData theme, string sheetName, string texturePath,
            HashSet<LevelThemeTile> coordinates, string outputFolder)
        {
            string baseName = Path.GetFileNameWithoutExtension(texturePath);
            var sprites = AssetDatabase.LoadAllAssetsAtPath(texturePath).OfType<Sprite>().ToDictionary(sprite => sprite.name, sprite => sprite);
            EnsureFolder(outputFolder);
            foreach (var coordinate in coordinates)
            {
                string spriteName = $"{baseName}_{coordinate.Column}_{coordinate.Row}";
                if (!sprites.TryGetValue(spriteName, out var sprite)) throw new FormatException($"Sayfada karo yok: {sheetName} [{coordinate.Column},{coordinate.Row}].");
                string assetPath = TilePath(theme.Id, sheetName, coordinate, outputFolder);
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.name = $"{theme.Id}_{coordinate.Column}_{coordinate.Row}";
                    AssetDatabase.CreateAsset(tile, assetPath);
                }
                tile.sprite = sprite;
                EditorUtility.SetDirty(tile);
            }
        }

        public static ThemeTile GetSurfaceTile(string themeId, string surfaceName, string assetFolder = null)
        {
            string folder = string.IsNullOrWhiteSpace(assetFolder) ? TileFolder + themeId : assetFolder.TrimEnd('/');
            return AssetDatabase.LoadAssetAtPath<ThemeTile>($"{folder}/{themeId}_{surfaceName}.asset");
        }

        static string TilePath(string themeId, string sheetName, LevelThemeTile coordinate, string assetFolder = null)
        {
            string folder = string.IsNullOrWhiteSpace(assetFolder) ? TileFolder + themeId : assetFolder.TrimEnd('/');
            return $"{folder}/{themeId}_{sheetName}_{coordinate.Column}_{coordinate.Row}.asset";
        }

        static bool IsSafeName(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            foreach (char character in value)
                if (!(character >= 'a' && character <= 'z') && !(character >= 'A' && character <= 'Z') &&
                    !(character >= '0' && character <= '9') && character != '_' && character != '-') return false;
            return true;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
