using System;
using System.Collections.Generic;
using System.IO;
using Game.Atmosphere;
using Game.Lighting;
using Game.Player;
using Game.Editor.Level;
using Game.Editor.VFX;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Game.Editor.Lighting
{
    public static class LightingFactory
    {
        const string DataDirectory = "Assets/_Project/Data/Lighting";
        const string ProfilePath = DataDirectory + "/ChurchLightingProfile.asset";
        const string LitMaterialPath = DataDirectory + "/ChurchSpriteLit.mat";
        const string LevelPath = "Assets/_Project/Scenes/Levels/Level_01.unity";
        const string SandboxPath = "Assets/_Project/Scenes/Sandbox/Sandbox_QA.unity";
        const int MaxLevelTorchLights = 7;

        // John'un okunurluğu sahne ışığı ve sprite değer kontrastından gelir; oyuncuya ışık eklenmez.
        const float PlayerRimIntensity = 0f;
        const float PlayerRimRadius = 1.3f;
        static readonly Vector2 PlayerRimOffset = new Vector2(-0.45f, 2.0f);

        [MenuItem("Tools/Necrosword/Content/Kilise Isiklarini Kur")]
        public static void BuildAll()
        {
            AssetDatabase.DeleteAsset("Assets/_Project/Art/VFX/Ambient/torch-light-pool.png");
            EnsureData();
            BuildScene(LevelPath, true);
            AtmosphereBuilder.RebuildLevel01Presentation();
            AmbientVfxFactory.BuildLevel01();
            BuildScene(SandboxPath, false);
            AssetDatabase.SaveAssets();
            Debug.Log("[LightingFactory] Level_01 ve Sandbox_QA ışıkları kuruldu.");
        }

        static void EnsureData()
        {
            if (!AssetDatabase.IsValidFolder(DataDirectory))
                AssetDatabase.CreateFolder("Assets/_Project/Data", "Lighting");

            ChurchLightingProfile profile = AssetDatabase.LoadAssetAtPath<ChurchLightingProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<ChurchLightingProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }
            profile.transitionSpeed = 1.6f;
            profile.playerLightIntensity = PlayerRimIntensity;
            profile.playerLightRadius = PlayerRimRadius;
            profile.playerLightOffset = PlayerRimOffset;
            profile.zones = new[]
            {
                Zone("narteks", 0f, 46f, new Color(0.82f, 0.83f, 1f), 1.55f),
                Zone("nef", 46f, 106f, new Color(0.82f, 0.84f, 1f), 1.55f),
                Zone("yan_sapel", 106f, 142f, new Color(0.90f, 0.78f, 0.96f), 1.45f),
                Zone("kripta", 142f, 198f, new Color(0.63f, 0.88f, 0.91f), 1.30f),
                Zone("kule", 198f, 220f, new Color(0.74f, 0.86f, 1f), 1.6f),
                Zone("ust_galeri", 220f, 256f, new Color(0.78f, 0.80f, 1f), 1.5f),
                Zone("apsis", 256f, 300f, new Color(1f, 0.70f, 0.82f), 1.45f)
            };
            EditorUtility.SetDirty(profile);

            Material litMaterial = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
            Shader litShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (litShader == null) throw new InvalidOperationException("Sprite-Lit-Default shader bulunamadı.");
            if (litMaterial == null)
            {
                litMaterial = new Material(litShader) { name = "ChurchSpriteLit" };
                AssetDatabase.CreateAsset(litMaterial, LitMaterialPath);
            }
            else if (litMaterial.shader != litShader)
            {
                litMaterial.shader = litShader;
                EditorUtility.SetDirty(litMaterial);
            }
        }

        static LightingZone Zone(string id, float minX, float maxX, Color color, float intensity)
        {
            return new LightingZone { id = id, minimumX = minX, maximumX = maxX, color = color, intensity = intensity };
        }

        static void BuildScene(string path, bool isLevel)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            GameObject oldRig = GameObject.Find("LightingRig");
            if (oldRig != null) UnityEngine.Object.DestroyImmediate(oldRig);

            Light2D global = FindGlobalLight();
            if (global == null)
            {
                global = new GameObject("Global Light 2D").AddComponent<Light2D>();
                global.lightType = Light2D.LightType.Global;
            }
            global.intensity = 1.55f;
            global.color = new Color(0.82f, 0.84f, 1f, 1f);
            global.shadowsEnabled = false;

            Transform player = FindPlayer();
            if (player == null) throw new InvalidOperationException("Sahnede PlayerMotor bulunamadı: " + path);

            GameObject rig = new GameObject("LightingRig");
            LightingDirector director = rig.AddComponent<LightingDirector>();
            director.Configure(AssetDatabase.LoadAssetAtPath<ChurchLightingProfile>(ProfilePath), global, player);
            if (isLevel)
            {
                ApplyGameplayTileTint();
                ConfigureTorchLights();
                ConvertGameplayUnlitSprites();
            }
            else
            {
                CreateSandboxLights(rig.transform);
                ConvertGameplayUnlitSprites();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[LightingFactory] Kaydedildi: " + path + "; point lights=" + CountPointLights());
        }

        static void ApplyGameplayTileTint()
        {
            Tilemap ground = GameObject.Find("Grid/Ground")?.GetComponent<Tilemap>();
            Tilemap iron = GameObject.Find("Grid/NonHookable")?.GetComponent<Tilemap>();
            if (ground != null) ground.color = new Color(2.2f, 2.2f, 2.2f, 1f);
            if (iron != null) iron.color = new Color(1.5f, 1.5f, 1.5f, 1f);
        }

        static Light2D FindGlobalLight()
        {
            Light2D[] lights = UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None);
            foreach (Light2D light in lights)
                if (light.lightType == Light2D.LightType.Global) return light;
            return null;
        }

        static Transform FindPlayer()
        {
            PlayerMotor motor = UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();
            return motor != null ? motor.transform : null;
        }

        static void ConfigureTorchLights()
        {
            var torches = new List<Transform>();
            foreach (TorchFlicker torch in UnityEngine.Object.FindObjectsByType<TorchFlicker>(FindObjectsSortMode.None))
                torches.Add(torch.transform);
            torches.Sort((a, b) => a.position.x.CompareTo(b.position.x));
            var selected = new HashSet<TorchFlicker>();
            float[] anchors = { 25f, 68f, 125f, 168f, 208f, 238f, 278f };
            foreach (float anchor in anchors)
            {
                TorchFlicker closest = null;
                float closestDistance = float.MaxValue;
                foreach (Transform candidate in torches)
                {
                    TorchFlicker flicker = candidate.GetComponent<TorchFlicker>();
                    if (flicker == null || selected.Contains(flicker)) continue;
                    float distance = Mathf.Abs(candidate.position.x - anchor);
                    if (distance < closestDistance) { closest = flicker; closestDistance = distance; }
                }
                if (closest != null) selected.Add(closest);
            }
            foreach (Transform transform in torches)
            {
                Light2D light = transform.GetComponent<Light2D>();
                TorchFlicker flicker = transform.GetComponent<TorchFlicker>();
                bool enabled = flicker != null && selected.Contains(flicker);
                if (light != null)
                {
                    light.enabled = enabled;
                    if (enabled)
                    {
                        light.color = new Color(1f, 0.56f, 0.27f, 1f);
                        light.intensity = 0.85f;
                        light.pointLightOuterRadius = 4.0f;
                        light.blendStyleIndex = 1;
                        light.shadowsEnabled = false;
                    }
                }
                if (enabled)
                {
                    flicker.Configure(0.85f, 4.0f, Mathf.RoundToInt(transform.position.x * 17f));
                    EnsureTorchPool(transform);
                }
            }
            Debug.Log("[LightingFactory] Meşaleler: toplam=" + torches.Count + ", açık=" + selected.Count + ", kapalı=" + (torches.Count - selected.Count));
        }

        static void EnsureTorchPool(Transform torch)
        {
            const string path = "Assets/_Project/Art/VFX/Ambient/torch-light-pool-round.png";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                texture.filterMode = FilterMode.Point;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                    float dy = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = d < 0.28f ? 0.09f : d < 0.52f ? 0.055f : d < 0.78f ? 0.025f : 0f;
                    texture.SetPixel(x, y, new Color(1f, 0.53f, 0.22f, alpha));
                }
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spritePixelsPerUnit = 16f;
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            if (sprite == null) return;
            Transform existing = torch.Find("LightPool");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            var pool = new GameObject("LightPool");
            pool.transform.SetParent(torch, false);
            pool.transform.localPosition = new Vector3(0f, 0.15f, 0.1f);
            var renderer = pool.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = -10;
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader != null) renderer.sharedMaterial = new Material(shader) { name = "TorchPoolUnlit" };
        }

        /// <summary>Removes pixel-thin window lights while leaving ambient and torch values intact.</summary>
        public static void ApplyWindowBeamVisuals()
        {
            Scene scene = EditorSceneManager.OpenScene(LevelPath, OpenSceneMode.Single);
            Transform rig = GameObject.Find("LightingRig")?.transform;
            if (rig == null) throw new InvalidOperationException("Level_01 LightingRig bulunamadı.");
            for (int i = rig.childCount - 1; i >= 0; i--)
                if (rig.GetChild(i).name.StartsWith("VitrailLight_", StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(rig.GetChild(i).gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Level_01 vitray huzmeleri kaydedilemedi.");
        }

        static void CreateSandboxLights(Transform root)
        {
            float[] positions = { -9f, -3f, 3f, 9f };
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject candle = new GameObject("QA_CandleLight_" + (i + 1));
                candle.transform.SetParent(root, false);
                candle.transform.position = new Vector3(positions[i], 1.2f, 0f);
                Light2D light = candle.AddComponent<Light2D>();
                light.lightType = Light2D.LightType.Point;
                light.blendStyleIndex = 1;
                light.color = new Color(1f, 0.59f, 0.31f);
                light.intensity = 0.48f;
                light.pointLightOuterRadius = 4.2f;
                light.shadowsEnabled = false;
            }
        }

        static void ConvertGameplayUnlitSprites()
        {
            Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
            int converted = 0;
            var remaining = new List<string>();
            foreach (SpriteRenderer renderer in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                Material material = renderer.sharedMaterial;
                if (material == null || material.shader == null || !material.shader.name.Contains("Sprite-Unlit")) continue;
                if (renderer.name.StartsWith("AtmosphereLayer_", StringComparison.Ordinal))
                {
                    remaining.Add(renderer.name + " (arka plan, bilerek Unlit)");
                    continue;
                }
                renderer.sharedMaterial = lit;
                converted++;
            }
            Debug.Log("[LightingFactory] SpriteRenderer Unlit -> Lit: " + converted + "; bilerek Unlit kalanlar=" + string.Join(", ", remaining.ToArray()));
        }

        static int CountPointLights()
        {
            int count = 0;
            foreach (Light2D light in UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
                if (light.enabled && light.lightType == Light2D.LightType.Point) count++;
            return count;
        }

    }
}
