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

        [MenuItem("Tools/Kanca/Tema Karolarini Kur", true)]
        static bool CanBuildSelected() => Selection.activeObject is TextAsset;

        [MenuItem("Tools/Kanca/Tema Karolarini Kur")]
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

        internal static void CreateSurfaceAssets(LevelThemeData theme)
        {
            string folder = TileDirectory + theme.Id;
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
                ThemeTile tile = AssetDatabase.LoadAssetAtPath<ThemeTile>(assetPath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<ThemeTile>();
                    tile.name = theme.Id + "_" + pair.Key;
                    AssetDatabase.CreateAsset(tile, assetPath);
                }
                tile.Configure(surface, sprites, columns);
                EditorUtility.SetDirty(tile);
            }
            AssetDatabase.SaveAssets();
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
