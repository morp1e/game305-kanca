using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Player;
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
        const string RigPrefabPath = "Assets/_Project/Prefabs/PlayerRig.prefab";
        const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        const string SocketPath = "Assets/_Project/Data/Visual/JohnV2SpriteSockets.asset";
        const int Cell = 96;
        const int Columns = 8;
        const float PivotY = 0.5f / Cell;

        sealed class ClipData
        {
            public string name;
            public int[] frames;
            public float fps;
            public bool loop;
            public int eventFrame = -1;
        }

        [MenuItem("Tools/Kanca/John v2 Görsel Setini Üret")]
        public static void Build()
        {
            var pixels = new List<Color32[]>();
            var clips = new List<ClipData>();
            AddSource(pixels, clips, "idle", "idle/john-idle-strip.png", 6, 8f, true);
            AddSource(pixels, clips, "run_start", "run/john-run-strip.png", 2, 12f, false, 0);
            AddSource(pixels, clips, "run", "run/john-run-strip.png", 8, 12f, true, 0);
            AddSource(pixels, clips, "jump", "jump-fall-land/john-jump-fall-land-strip.png", 3, 12f, false, 0);
            AddSource(pixels, clips, "fall", "jump-fall-land/john-jump-fall-land-strip.png", 2, 12f, true, 3);
            AddSource(pixels, clips, "land", "jump-fall-land/john-jump-fall-land-strip.png", 2, 12f, false, 5);
            AddSource(pixels, clips, "wall_slide", "wall_slide/john-wallslide-strip.png", 4, 12f, true);
            AddSource(pixels, clips, "hurt", "hurt/john-hurt-strip.png", 3, 12f, false);
            AddSource(pixels, clips, "death", "death/john-death-strip.png", 6, 12f, false);
            AddSource(pixels, clips, "attack_1", "attack_1/john-attack_1-strip.png", 7, 12f, false);
            clips.Single(clip => clip.name == "attack_1").eventFrame = 3;
            AddSource(pixels, clips, "pull_hold", "kanca/john-kanca-strip.png", 1, 12f, true, 0);
            AddSource(pixels, clips, "pull", "kanca/john-kanca-strip.png", 2, 12f, true, 1);
            AddSource(pixels, clips, "air", "kanca/john-kanca-strip.png", 2, 12f, true, 3);
            DuplicateClip(clips, "attack_1", "attack_2");
            DuplicateClip(clips, "attack_1", "attack_3");
            DuplicateClip(clips, "attack_1", "air_attack");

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
            BuildSocketSet();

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
                eventFrame = clip.eventFrame
            }).ToArray();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            AssignPrefab(RigPrefabPath, set);
            AssignPrefab(PlayerPrefabPath, set);
            AssetDatabase.SaveAssets();
            Debug.Log($"John v2 visuals built: {sprites.Length} 96px cells, {set.clips.Length} clips. Player and PlayerRig use v2; restore Player.asset on SpriteAnimPlayer to roll back.");
        }

        /// <summary>Rebinds the generated v2 assets after content builders recreate the player prefabs.</summary>
        public static void AssignExisting()
        {
            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            if (set == null) throw new InvalidOperationException("John v2 visual set is missing: " + SetPath);
            AssignPrefab(RigPrefabPath, set);
            AssignPrefab(PlayerPrefabPath, set);
        }

        static void DuplicateClip(List<ClipData> clips, string source, string destination)
        {
            ClipData original = clips.Single(clip => clip.name == source);
            clips.Add(new ClipData { name = destination, frames = original.frames, fps = original.fps, loop = original.loop });
            clips[clips.Count - 1].eventFrame = original.eventFrame;
        }

        static void AssignPrefab(string path, SpriteAnimSet set)
        {
            GameObject prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                SpriteAnimPlayer player = prefab.GetComponentInChildren<SpriteAnimPlayer>(true);
                if (player == null) throw new InvalidOperationException("SpriteAnimPlayer missing in " + path);
                SpriteSocketSet sockets = AssetDatabase.LoadAssetAtPath<SpriteSocketSet>(SocketPath);
                if (sockets == null) throw new InvalidOperationException("John v2 socket asset did not load: " + SocketPath);
                var serialized = new SerializedObject(player);
                serialized.FindProperty("set").objectReferenceValue = set;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PlayerArmRig[] armRigs = prefab.GetComponentsInChildren<PlayerArmRig>(true);
                PlayerAnimDriver[] drivers = prefab.GetComponentsInChildren<PlayerAnimDriver>(true);
                if (armRigs.Length == 0 || drivers.Length == 0)
                    throw new InvalidOperationException("PlayerArmRig/PlayerAnimDriver missing in " + path);
                foreach (PlayerArmRig armRig in armRigs) SetReference(armRig, "socketSet", sockets);
                foreach (PlayerAnimDriver driver in drivers) SetReference(driver, "socketSet", sockets);
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }

        static void SetReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null) throw new InvalidOperationException("Missing property " + propertyName);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        static void BuildSocketSet()
        {
            SpriteSocketSet set = AssetDatabase.LoadAssetAtPath<SpriteSocketSet>(SocketPath);
            if (set == null) { set = ScriptableObject.CreateInstance<SpriteSocketSet>(); AssetDatabase.CreateAsset(set, SocketPath); }
            var serialized = new SerializedObject(set);
            SerializedProperty frames = serialized.FindProperty("frames");
            // Socket measurements use atlas frame indices and top-left pixel-center coordinates.
            // The authored frame records are generated alongside the source validation JSON.
            string jsonPath = Root + "/sockets-v2.json";
            TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(jsonPath);
            if (json == null) throw new InvalidOperationException("Missing " + jsonPath);
            SocketFile parsed = JsonUtility.FromJson<SocketFile>(json.text);
            if (parsed?.frames == null || parsed.frames.Length != 48) throw new InvalidOperationException("Expected 48 v2 socket frames.");
            frames.arraySize = parsed.frames.Length;
            for (int i = 0; i < parsed.frames.Length; i++)
            {
                SerializedProperty target = frames.GetArrayElementAtIndex(i);
                target.FindPropertyRelative("index").intValue = parsed.frames[i].frame;
                target.FindPropertyRelative("shoulderPixel").vector2Value = parsed.frames[i].shoulder;
                target.FindPropertyRelative("hookHandPixel").vector2Value = parsed.frames[i].hook_hand;
                target.FindPropertyRelative("swordGripPixel").vector2Value = parsed.frames[i].sword_grip;
                SerializedProperty spriteLean = target.FindPropertyRelative("spriteLeanDegrees");
                if (spriteLean != null) spriteLean.floatValue = parsed.frames[i].spriteLeanDegrees;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(set); AssetDatabase.SaveAssets();
        }

        [Serializable] sealed class SocketFile { public SocketRecord[] frames; }
        [Serializable] sealed class SocketRecord { public int frame; public Vector2 shoulder; public Vector2 hook_hand; public Vector2 sword_grip; public float spriteLeanDegrees; }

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
