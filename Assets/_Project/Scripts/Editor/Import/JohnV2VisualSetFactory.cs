using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Visual;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Import
{
    /// <summary>Builds John's 96px v2 atlas through Unity's texture and asset APIs.</summary>
    public static class JohnV2VisualSetFactory
    {
        const string Root = "Assets/_Project/Art/Characters/John/v2";
        const string SheetPath = Root + "/john-v2-sheet.png";
        const string SlicePath = SheetPath + ".slice.json";
        const string SetPath = "Assets/_Project/Data/Visual/JohnVisualSet_v2.asset";
        const string LegacySetPath = "Assets/_Project/Data/Visual/Player.asset";
        const string LegacySheetPath = "Assets/_Project/Art/Characters/John/john-sheet.png";
        const int Cell = 96;
        const int Columns = 8;
        const float PivotY = 0.5f / Cell;

        sealed class ClipData
        {
            public string name;
            public int[] frames;
            public float fps;
            public bool loop;
        }

        [MenuItem("Tools/Kanca/John v2 Görsel Setini Üret")]
        public static void Build()
        {
            var pixels = new List<Color32[]>();
            var clips = new List<ClipData>();
            AddSource(pixels, clips, "idle", "idle/john-idle-strip.png", 6, 8f, true);
            AddSource(pixels, clips, "run_start", "run/john-run_start-strip.png", 2, 12f, false);
            AddSource(pixels, clips, "run", "run/john-run-strip.png", 6, 12f, true);
            AddSource(pixels, clips, "jump", "jump-fall-land/john-jump-strip.png", 3, 12f, false, 0);
            AddSource(pixels, clips, "fall", "jump-fall-land/john-jump-strip.png", 2, 12f, true, 3);
            AddSource(pixels, clips, "land", "jump-fall-land/john-jump-strip.png", 2, 12f, false, 5);
            AddSource(pixels, clips, "wall_slide", "wall_slide/john-wallslide-strip.png", 4, 12f, true);
            AddSource(pixels, clips, "hurt", "hurt/john-hurt-strip.png", 3, 12f, false);
            AddSource(pixels, clips, "death", "death/john-death-strip.png", 7, 12f, false);

            Texture2D oldSheet = ReadPng(LegacySheetPath);
            try
            {
                for (int i = 0; i < 41; i++)
                {
                    var frame = new Color32[Cell * Cell];
                    // Copy the old 64px image at native pixel size. Its legacy boundary pivot is retained.
                    for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                        frame[(y * Cell) + 16 + x] = oldSheet.GetPixel(i * 64 + x, y);
                    pixels.Add(frame);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(oldSheet); }

            int legacyStart = pixels.Count - 41;
            SpriteAnimSet oldSet = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(LegacySetPath);
            if (oldSet == null) throw new InvalidOperationException("Legacy Player.asset is missing.");
            foreach (SpriteAnimClip oldClip in oldSet.clips)
            {
                if (oldClip == null || clips.Any(c => c.name == oldClip.name)) continue;
                int[] indexes = oldClip.frames.Select(sprite => ParseSuffix(sprite.name)).ToArray();
                clips.Add(new ClipData { name = oldClip.name, frames = indexes.Select(i => legacyStart + i).ToArray(),
                    fps = oldClip.fps, loop = oldClip.loop });
            }
            if (!clips.Any(c => c.name == "air"))
                clips.Add(new ClipData { name = "air", frames = new[] { legacyStart + 12, legacyStart + 24 }, fps = 12f, loop = true });

            int rows = Mathf.CeilToInt(pixels.Count / (float)Columns);
            var atlas = new Texture2D(Columns * Cell, rows * Cell, TextureFormat.RGBA32, false);
            atlas.filterMode = FilterMode.Point;
            atlas.wrapMode = TextureWrapMode.Clamp;
            atlas.SetPixels32(new Color32[atlas.width * atlas.height]);
            for (int i = 0; i < pixels.Count; i++)
            {
                int x0 = (i % Columns) * Cell;
                int y0 = (rows - 1 - i / Columns) * Cell;
                atlas.SetPixels32(x0, y0, Cell, Cell, pixels[i]);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(SheetPath));
            File.WriteAllBytes(SheetPath, atlas.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(atlas);
            WriteSidecar(pixels.Count, rows);
            AssetDatabase.ImportAsset(SheetPath, ImportAssetOptions.ForceUpdate);

            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>()
                .OrderBy(sprite => ParseSuffix(sprite.name)).ToArray();
            if (sprites.Length != pixels.Count) throw new InvalidOperationException($"Expected {pixels.Count} sprites, got {sprites.Length}.");
            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<SpriteAnimSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }
            set.visualOffset = Vector2.zero;
            set.visualScale = 1f;
            set.spritesFaceLeft = false;
            set.clips = clips.Select(clip => new SpriteAnimClip
            {
                name = clip.name,
                frames = clip.frames.Select(i => sprites[i]).ToArray(),
                fps = clip.fps,
                loop = clip.loop,
                eventFrame = -1
            }).ToArray();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"John v2 visuals built: {sprites.Length} 96px cells, {set.clips.Length} clips. Assign {SetPath} on Player/SpriteAnimPlayer to switch; restore Player.asset to roll back.");
        }

        static void AddSource(List<Color32[]> atlas, List<ClipData> clips, string name, string relative, int count,
            float fps, bool loop, int start = 0)
        {
            Texture2D source = ReadPng(Root + "/source/" + relative);
            try
            {
                if (source.height != Cell || source.width < (start + count) * Cell)
                    throw new InvalidDataException($"Unexpected strip size: {relative} {source.width}x{source.height}");
                Color32[] sourcePixels = source.GetPixels32();
                int first = atlas.Count;
                for (int i = 0; i < count; i++)
                {
                    var frame = new Color32[Cell * Cell];
                    for (int y = 0; y < Cell; y++)
                    for (int x = 0; x < Cell; x++)
                        frame[y * Cell + x] = sourcePixels[y * source.width + (start + i) * Cell + x];
                    atlas.Add(frame);
                }
                clips.Add(new ClipData { name = name, frames = Enumerable.Range(first, count).ToArray(), fps = fps, loop = loop });
            }
            finally { UnityEngine.Object.DestroyImmediate(source); }
        }

        static Texture2D ReadPng(string assetPath)
        {
            string full = Path.GetFullPath(assetPath);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(full), false))
                throw new InvalidDataException("Invalid PNG: " + assetPath);
            return texture;
        }

        static int ParseSuffix(string name)
        {
            int index = name.LastIndexOf('_');
            return index >= 0 && int.TryParse(name.Substring(index + 1), out int value) ? value : -1;
        }

        static void WriteSidecar(int frames, int rows)
        {
            int legacyStart = frames - 41;
            string pivots = string.Join(",", Enumerable.Range(legacyStart, 41)
                .Select(index => $"{{\"frame\":{index},\"pivot\":[0.5,0]}}"));
            File.WriteAllText(SlicePath,
                $"{{\n  \"ppu\":16,\n  \"frameWidth\":96,\n  \"frameHeight\":96,\n  \"frames\":{frames},\n  \"columns\":{Columns},\n  \"pivot\":[0.5,{PivotY.ToString(System.Globalization.CultureInfo.InvariantCulture)}],\n  \"framePivots\":[{pivots}]\n}}\n");
        }
    }
}
