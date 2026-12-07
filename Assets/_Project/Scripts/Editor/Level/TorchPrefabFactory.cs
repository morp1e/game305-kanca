using System;
using System.IO;
using System.Linq;
using Game.Atmosphere;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Editor.Level
{
    public static class TorchPrefabFactory
    {
        const string PrefabDirectory = "Assets/_Project/Prefabs/Environment";
        const string PrefabPath = PrefabDirectory + "/Torch.prefab";
        const string PlaceholderSpritePath = "Assets/_Project/Art/Pixel/_Greybox/greybox_square.png";

        [MenuItem("Tools/Necrosword/Content/Mesale Prefabi Kur")]
        public static void BuildFromAvailableTheme()
        {
            string[] files = Directory.Exists("Assets/_Project/Data/Levels/Themes")
                ? Directory.GetFiles("Assets/_Project/Data/Levels/Themes", "*.atmosphere.json")
                : Array.Empty<string>();
            Array.Sort(files, StringComparer.Ordinal);
            foreach (string file in files)
            {
                if (AtmosphereJson.TryParse(File.ReadAllText(file), out AtmosphereDefinition definition, out _)
                    && definition.torch != null)
                {
                    Build(definition);
                    return;
                }
            }

            Build(null);
        }

        internal static string Build(AtmosphereDefinition definition)
        {
            EnsureDirectory(PrefabDirectory);
            AtmosphereTorchDefinition data = definition != null ? definition.torch : null;
            Sprite[] frames = LoadFrames(data != null ? data.sprite : null);
            if (frames.Length == 0)
                frames = new[] { AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderSpritePath) };

            GameObject root = new GameObject("Torch");
            SpriteRenderer spriteRenderer = root.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = frames.FirstOrDefault();
            spriteRenderer.sortingOrder = 5;
            spriteRenderer.color = Color.white;

            var light = root.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = AtmosphereJson.TryParseColor(data != null ? data.color : "#A0A0A0", out Color lightColor)
                ? lightColor
                : Color.white;
            light.intensity = 1f;
            light.pointLightOuterRadius = data != null ? Mathf.Max(0.1f, data.radius) : 3f;

            FlickerSprite flicker = root.AddComponent<FlickerSprite>();
            flicker.Configure(frames, data != null ? data.fps : 1f);
            TorchFlicker torchFlicker = root.AddComponent<TorchFlicker>();
            torchFlicker.Configure(1f, data != null ? Mathf.Max(0.1f, data.radius) : 3f, StableSeed(definition != null ? definition.id : "placeholder"));

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.GetAssetPath(saved);
        }

        static Sprite[] LoadFrames(string sourcePath)
        {
            if (string.IsNullOrWhiteSpace(sourcePath)) return Array.Empty<Sprite>();
            if (AssetDatabase.IsValidFolder(sourcePath))
            {
                string[] pngs = Directory.GetFiles(sourcePath, "*.png");
                Array.Sort(pngs, StringComparer.Ordinal);
                return pngs.SelectMany(LoadSpritesFromFile).Where(sprite => sprite != null).ToArray();
            }
            return LoadSpritesFromFile(sourcePath).Where(sprite => sprite != null).ToArray();
        }

        static Sprite[] LoadSpritesFromFile(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                bool changed = importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single ||
                    !Mathf.Approximately(importer.spritePixelsPerUnit, 16f) ||
                    importer.filterMode != FilterMode.Point ||
                    importer.textureCompression != TextureImporterCompression.Uncompressed ||
                    importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Clamp ||
                    settings.spriteMeshType != SpriteMeshType.FullRect;
                if (changed)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 16f;
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.mipmapEnabled = false;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                }
            }
            Sprite direct = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (direct != null) return new[] { direct };
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
        }

        static int StableSeed(string value)
        {
            unchecked
            {
                int hash = 23;
                foreach (char character in value) hash = hash * 31 + character;
                return hash;
            }
        }

        static void EnsureDirectory(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) EnsureDirectory(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
