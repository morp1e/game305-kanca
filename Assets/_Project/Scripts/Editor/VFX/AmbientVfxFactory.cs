using System.Collections.Generic;
using Game.VFX.Ambient;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor.VFX
{
    public static class AmbientVfxFactory
    {
        const string AssetFolder = "Assets/_Project/Art/VFX/Ambient";
        const string ScenePath = "Assets/_Project/Scenes/Levels/Level_01.unity";
        const string RootName = "Ambient VFX (generated)";

        readonly struct Placement
        {
            public readonly AmbientVfxKind kind;
            public readonly Vector2 position;
            public readonly string label;

            public Placement(AmbientVfxKind kind, float x, float y, string label)
            {
                this.kind = kind;
                position = new Vector2(x, y);
                this.label = label;
            }
        }

        static readonly Placement[] placements =
        {
            new Placement(AmbientVfxKind.CameraDust, 0f, 0f, "Camera dust"),
            new Placement(AmbientVfxKind.BeamDust, 68f, 18f, "Nef stained glass beam"),
            new Placement(AmbientVfxKind.BeamDust, 129f, 17f, "Side chapel stained glass beam"),
            new Placement(AmbientVfxKind.CandleSmoke, 29f, 12.5f, "Narthex candle"),
            new Placement(AmbientVfxKind.CandleSmoke, 94f, 13f, "Nef candle"),
            new Placement(AmbientVfxKind.CandleSmoke, 136f, 13f, "Chapel candle"),
            new Placement(AmbientVfxKind.CandleSmoke, 190f, 5f, "Crypt candle"),
            new Placement(AmbientVfxKind.CryptFog, 169f, 4f, "Crypt low fog"),
            new Placement(AmbientVfxKind.TowerDust, 209f, 29f, "Bell tower falling stone dust"),
            new Placement(AmbientVfxKind.ArenaAshDepth, 276f, 30f, "Boss arena ash depth"),
            new Placement(AmbientVfxKind.ArenaAsh, 276f, 30f, "Boss arena ember foreground")
        };

        [MenuItem("Tools/Necrosword/Content/VFX/Kilise Ortam VFX Ayarlarini Kur")]
        public static void CreateAssets()
        {
            EnsureAssets();
            Debug.Log("[AmbientVfxFactory] Piksel sprite'ı ve altı ortam VFX profili hazır.");
        }

        [MenuItem("Tools/Necrosword/Content/VFX/Kilise Ortam Efektlerini Kur")]
        public static void BuildLevel01()
        {
            EnsureAssets();
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject oldRoot = GameObject.Find(RootName);
            if (oldRoot != null) Object.DestroyImmediate(oldRoot);

            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetFolder + "/ambient-pixel.png");
            var tunings = LoadTunings();
            foreach (Placement placement in placements)
            {
                AmbientVfxTuning tuning = tunings[placement.kind];
                var fieldObject = new GameObject(placement.label);
                fieldObject.transform.SetParent(root.transform, false);
                fieldObject.transform.position = placement.position;
                var field = fieldObject.AddComponent<AmbientVfxField>();
                field.Configure(tuning, sprite);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[AmbientVfxFactory] {placements.Length} ortam VFX alanı Level_01'e yerleştirildi.");
        }

        static void EnsureAssets()
        {
            if (!AssetDatabase.IsValidFolder(AssetFolder))
            {
                string parent = "Assets/_Project/Art/VFX";
                if (!AssetDatabase.IsValidFolder(parent)) AssetDatabase.CreateFolder("Assets/_Project/Art", "VFX");
                AssetDatabase.CreateFolder(parent, "Ambient");
            }

            EnsurePixelSprite();
            foreach (AmbientVfxKind kind in System.Enum.GetValues(typeof(AmbientVfxKind)))
                EnsureTuning(kind);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static void EnsurePixelSprite()
        {
            const string path = AssetFolder + "/ambient-pixel.png";
            if (!System.IO.File.Exists(path))
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                texture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
                texture.Apply();
                System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        static void EnsureTuning(AmbientVfxKind kind)
        {
            string path = AssetFolder + "/AmbientVfx_" + kind + ".asset";
            var tuning = AssetDatabase.LoadAssetAtPath<AmbientVfxTuning>(path);
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<AmbientVfxTuning>();
                AssetDatabase.CreateAsset(tuning, path);
                SetDefaults(tuning, kind);
            }
            else if (tuning.kind != kind)
            {
                tuning.kind = kind;
                EditorUtility.SetDirty(tuning);
            }
            if (kind == AmbientVfxKind.BeamDust && tuning.sizePixels < 2f)
            {
                tuning.sizePixels = 2f;
                tuning.tint.a = 0.42f;
                EditorUtility.SetDirty(tuning);
            }
            if (tuning.sortingOrder == 0)
            {
                tuning.sortingOrder = 6;
                EditorUtility.SetDirty(tuning);
            }
        }

        static void SetDefaults(AmbientVfxTuning tuning, AmbientVfxKind kind)
        {
            tuning.kind = kind;
            tuning.reducedRateMultiplier = 0.35f;
            switch (kind)
            {
                case AmbientVfxKind.CameraDust:
                    tuning.poolCapacity = 20; tuning.emissionRate = 2.2f; tuning.lifetime = 8f;
                    tuning.startSpeed = 0f; tuning.sizePixels = 1f; tuning.tint = new Color(0.82f, 0.78f, 0.67f, 0.34f);
                    tuning.emissionArea = new Vector2(16f, 9f); tuning.drift = new Vector2(0.08f, 0.06f); tuning.followCamera = true;
                    break;
                case AmbientVfxKind.BeamDust:
                    tuning.poolCapacity = 10; tuning.emissionRate = 1.2f; tuning.lifetime = 5f;
                    // Beam dust is atmospheric particulate, not a drawn light shaft. Keep each fleck square and at least 2 px.
                    tuning.startSpeed = 0f; tuning.sizePixels = 2f; tuning.tint = new Color(1f, 0.86f, 0.57f, 0.42f);
                    tuning.emissionArea = new Vector2(5f, 4f); tuning.drift = new Vector2(0.12f, -0.07f);
                    break;
                case AmbientVfxKind.CandleSmoke:
                    tuning.poolCapacity = 5; tuning.emissionRate = 0.7f; tuning.lifetime = 2.4f;
                    tuning.startSpeed = 0f; tuning.gravity = -0.02f; tuning.sizePixels = 1f; tuning.tint = new Color(0.65f, 0.65f, 0.69f, 0.45f);
                    tuning.emissionArea = new Vector2(0.2f, 0.1f); tuning.drift = new Vector2(0.02f, 0.24f);
                    break;
                case AmbientVfxKind.CryptFog:
                    tuning.poolCapacity = 14; tuning.emissionRate = 1f; tuning.lifetime = 9f;
                    tuning.startSpeed = 0f; tuning.sizePixels = 2f; tuning.tint = new Color(0.56f, 0.60f, 0.67f, 0.22f);
                    tuning.emissionArea = new Vector2(17f, 0.8f); tuning.drift = new Vector2(0.12f, 0.01f);
                    break;
                case AmbientVfxKind.TowerDust:
                    tuning.poolCapacity = 7; tuning.emissionRate = 0.8f; tuning.lifetime = 2.8f;
                    tuning.startSpeed = 0f; tuning.gravity = 0.025f; tuning.sizePixels = 1f; tuning.tint = new Color(0.73f, 0.67f, 0.57f, 0.55f);
                    tuning.emissionArea = new Vector2(3f, 2.5f); tuning.drift = new Vector2(0.03f, -0.22f);
                    break;
                case AmbientVfxKind.ArenaAsh:
                    tuning.poolCapacity = 10; tuning.emissionRate = 0.8f; tuning.lifetime = 4.5f;
                    tuning.startSpeed = 0f; tuning.sizePixels = 2f; tuning.tint = new Color(0.91f, 0.58f, 0.42f, 0.28f);
                    tuning.emissionArea = new Vector2(14f, 7f); tuning.drift = new Vector2(0.10f, -0.06f);
                    break;
                case AmbientVfxKind.ArenaAshDepth:
                    tuning.poolCapacity = 40; tuning.emissionRate = 4.5f; tuning.lifetime = 10f;
                    tuning.startSpeed = 0f; tuning.sizePixels = 1f; tuning.tint = new Color(0.68f, 0.62f, 0.67f, 0.14f);
                    tuning.emissionArea = new Vector2(16f, 8f); tuning.drift = new Vector2(0.035f, 0.018f);
                    tuning.sortingOrder = -10;
                    break;
            }
            EditorUtility.SetDirty(tuning);
        }

        static Dictionary<AmbientVfxKind, AmbientVfxTuning> LoadTunings()
        {
            var result = new Dictionary<AmbientVfxKind, AmbientVfxTuning>();
            foreach (AmbientVfxKind kind in System.Enum.GetValues(typeof(AmbientVfxKind)))
                result[kind] = AssetDatabase.LoadAssetAtPath<AmbientVfxTuning>(AssetFolder + "/AmbientVfx_" + kind + ".asset");
            return result;
        }
    }
}
