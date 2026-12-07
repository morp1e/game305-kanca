using System;
using System.IO;
using System.Linq;
using Game.Level;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Level
{
    public static class ThemeTileFactory
    {
        const string ThemeDirectory = "Assets/_Project/Data/Levels/Themes/";
        const string TileDirectory = ThemeDirectory + "Tiles/";

        [MenuItem("Tools/Necrosword/Content/Tema Karolarini Kur", true)]
        static bool CanBuildSelected() => Selection.activeObject is TextAsset;

        [MenuItem("Tools/Necrosword/Content/Tema Karolarini Kur")]
        static void BuildSelected()
        {
            string path = AssetDatabase.GetAssetPath(Selection.activeObject);
            string name = Path.GetFileName(path);
            if (!name.EndsWith(".theme.json", StringComparison.Ordinal))
            {
                Debug.LogWarning("Tema Karolarini Kur için .theme.json seçin.");
                return;
            }
            ThemeImporter.Import(name.Substring(0, name.Length - ".theme.json".Length));
        }

        public static void BuildFromAvailableThemes()
        {
            string[] paths = Directory.GetFiles(ThemeDirectory, "*.theme.json");
            Array.Sort(paths, StringComparer.Ordinal);
            foreach (string path in paths)
            {
                string fileName = Path.GetFileName(path);
                string themeId = fileName.Substring(0, fileName.Length - ".theme.json".Length);
                ThemeImporter.Import(themeId);
            }
        }

        internal static void CreateSurfaceAssets(LevelThemeData theme, string assetFolder = null)
        {
            string folder = string.IsNullOrWhiteSpace(assetFolder) ? TileDirectory + theme.Id : assetFolder.TrimEnd('/');
            EnsureFolder(folder);
            foreach (var pair in theme.Surfaces)
            {
                LevelThemeSurface surface = pair.Value;
                LevelThemeSheet sheet = theme.Sheets[surface.Sheet];
                string texturePath = sheet.Path;
                Sprite[] allSprites = AssetDatabase.LoadAllAssetsAtPath(texturePath).OfType<Sprite>().ToArray();
                int columns = TextureWidth(texturePath) / sheet.TileSize;
                var sprites = new Sprite[columns * (TextureHeight(texturePath) / sheet.TileSize)];
                foreach (Sprite sprite in allSprites)
                {
                    string suffix = sprite.name.Substring(sprite.name.LastIndexOf('_') + 1);
                    string[] parts = sprite.name.Split('_');
                    if (parts.Length < 3 || !int.TryParse(parts[parts.Length - 2], out int column) || !int.TryParse(suffix, out int row)) continue;
                    int index = row * columns + column;
                    if (index >= 0 && index < sprites.Length) sprites[index] = sprite;
                }
                string assetPath = folder + "/" + theme.Id + "_" + pair.Key + ".asset";
                CreateSurfaceAsset(assetPath, surface, sprites, columns);
            }
            AssetDatabase.SaveAssets();
        }

        public static ThemeTile CreateSurfaceAsset(string assetPath, LevelThemeSurface surface, Sprite[] sheetSprites, int sheetColumns)
        {
            if (string.IsNullOrWhiteSpace(assetPath) || !assetPath.StartsWith("Assets/", StringComparison.Ordinal)
                || !assetPath.EndsWith(".asset", StringComparison.Ordinal))
                throw new ArgumentException("Tema karo asset yolu Assets/ altında .asset ile bitmeli.", nameof(assetPath));
            if (surface == null) throw new ArgumentNullException(nameof(surface));

            string folder = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            EnsureFolder(folder);
            ThemeTile tile = AssetDatabase.LoadAssetAtPath<ThemeTile>(assetPath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<ThemeTile>();
                tile.name = Path.GetFileNameWithoutExtension(assetPath);
                AssetDatabase.CreateAsset(tile, assetPath);
            }

            tile.Configure(surface, sheetSprites, sheetColumns);
            EditorUtility.SetDirty(tile);
            return tile;
        }

        static int TextureWidth(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            importer.GetSourceTextureWidthAndHeight(out int width, out _);
            return width;
        }

        static int TextureHeight(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            importer.GetSourceTextureWidthAndHeight(out _, out int height);
            return height;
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
