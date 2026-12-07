using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Visual;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Game.Editor.Enemies
{
    public static class BruteArtFactory
    {
        const string Art = "Assets/_Project/Art/Enemies/Brute/Warrior";
        const string SetPath = "Assets/_Project/Data/Visual/Brute.asset";
        const int FrameSize = 96;

        static readonly ClipDefinition[] Clips =
        {
            new ClipDefinition("idle", 6, 8f, true, -1),
            new ClipDefinition("walk", 6, 12f, true, -1),
            new ClipDefinition("windup", 7, 12f, false, -1),
            new ClipDefinition("attack", 3, 12f, false, 1),
            new ClipDefinition("recover", 5, 12f, false, -1),
            new ClipDefinition("hurt", 3, 12f, false, -1),
            new ClipDefinition("death", 8, 12f, false, -1)
        };

        [MenuItem("Tools/Necrosword/Content/Enemies/Brute/Görsel Setini Kur")]
        public static void Build()
        {
            foreach (ClipDefinition clip in Clips)
            {
                string path = SpritePath(clip.name);
                if (!ConfigureSheet(path, clip.frameCount))
                    throw new InvalidOperationException("Warrior sprite şeridi kurulamadı: " + path);
            }

            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<SpriteAnimSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }

            set.clips = Clips.Select(CreateClip).ToArray();
            set.visualOffset = Vector2.zero;
            set.visualScale = 1f;
            set.spritesFaceLeft = false;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log("Brute görsel seti Warrior'ın 38 karesine, 16 PPU alt-orta pivota bağlandı.");
        }

        static SpriteAnimClip CreateClip(ClipDefinition definition)
        {
            string path = SpritePath(definition.name);
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            var frames = new Sprite[definition.frameCount];
            for (int i = 0; i < frames.Length; i++)
            {
                string expectedName = Path.GetFileNameWithoutExtension(path) + "_" + i;
                frames[i] = sprites.FirstOrDefault(sprite => sprite.name == expectedName);
                if (frames[i] == null)
                    throw new InvalidOperationException("Sprite karesi bulunamadı: " + expectedName);
            }

            return new SpriteAnimClip
            {
                name = definition.name,
                frames = frames,
                fps = definition.fps,
                loop = definition.loop,
                eventFrame = definition.eventFrame
            };
        }

        static bool ConfigureSheet(string path, int frameCount)
        {
            if (!File.Exists(path)) return false;
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return false;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = Mathf.NextPowerOfTwo(FrameSize * frameCount);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(.5f, 0f);
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return false;
            importer.GetSourceTextureWidthAndHeight(out int textureWidth, out int textureHeight);
            if (textureWidth != FrameSize * frameCount || textureHeight != FrameSize) return false;

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var existingIds = new Dictionary<string, GUID>();
            foreach (SpriteRect existing in provider.GetSpriteRects())
                existingIds[existing.name] = existing.spriteID;

            var rects = new SpriteRect[frameCount];
            string baseName = Path.GetFileNameWithoutExtension(path);
            for (int i = 0; i < frameCount; i++)
            {
                string spriteName = baseName + "_" + i;
                rects[i] = new SpriteRect
                {
                    name = spriteName,
                    rect = new Rect(i * FrameSize, 0, FrameSize, FrameSize),
                    pivot = new Vector2(.5f, 0f),
                    alignment = SpriteAlignment.Custom,
                    spriteID = existingIds.TryGetValue(spriteName, out GUID spriteId) ? spriteId : GUID.Generate()
                };
            }

            provider.SetSpriteRects(rects);
            provider.Apply();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count() == frameCount;
        }

        static string SpritePath(string tag) => Art + "/warrior-" + tag + ".png";

        readonly struct ClipDefinition
        {
            public readonly string name;
            public readonly int frameCount;
            public readonly float fps;
            public readonly bool loop;
            public readonly int eventFrame;

            public ClipDefinition(string name, int frameCount, float fps, bool loop, int eventFrame)
            {
                this.name = name;
                this.frameCount = frameCount;
                this.fps = fps;
                this.loop = loop;
                this.eventFrame = eventFrame;
            }
        }
    }
}
