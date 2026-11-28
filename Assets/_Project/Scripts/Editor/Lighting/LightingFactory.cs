using System;
using System.Collections.Generic;
using System.IO;
using Game.Atmosphere;
using Game.Editor.Level;
using Game.Lighting;
using Game.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Game.Editor.Lighting
{
    public static class LightingFactory
    {
        const string DataDirectory = "Assets/_Project/Data/Lighting";
        const string ProfilePath = DataDirectory + "/ChurchLightingProfile.asset";
        const string LitMaterialPath = DataDirectory + "/ChurchSpriteLit.mat";
        const string CathedralBackgroundPath = "Assets/ThirdParty/GothicVania/church/environment/derived/backgrounds-cathedral-base-tall.png";
        const string LevelPath = "Assets/_Project/Scenes/Levels/Level_01.unity";
        const string SandboxPath = "Assets/_Project/Scenes/Sandbox/Sandbox_QA.unity";
        const int MaxLevelTorchLights = 7;
        const int WindowCountPerBackgroundTile = 4;

        // Rim: John'un baş-omuz kenarını ayıran soğuk, küçük, üstte bir ışık. Merkezde ve 0.035'te seçilmiyordu;
        // bloom yok, yarıçap gövdeyi doldurmaz, bu yüzden John soluklaşmaz.
        const float PlayerRimIntensity = 0.12f;
        const float PlayerRimRadius = 1.3f;
        static readonly Vector2 PlayerRimOffset = new Vector2(-0.45f, 2.0f);

        [MenuItem("Tools/Kanca/Kilise Isiklarini Kur")]
        public static void BuildAll()
        {
            EnsureData();
            BuildScene(LevelPath, true);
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
                Zone("narteks", 0f, 46f, new Color(0.72f, 0.76f, 1f), 0.68f),
                Zone("nef", 46f, 106f, new Color(0.65f, 0.69f, 0.95f), 0.62f),
                Zone("yan_sapel", 106f, 142f, new Color(0.76f, 0.66f, 0.92f), 0.61f),
                Zone("kripta", 142f, 198f, new Color(0.48f, 0.47f, 0.76f), 0.3f),
                Zone("kule", 198f, 220f, new Color(0.72f, 0.78f, 1f), 0.72f),
                Zone("ust_galeri", 220f, 256f, new Color(0.65f, 0.66f, 0.9f), 0.58f),
                Zone("apsis", 256f, 300f, new Color(0.68f, 0.61f, 0.8f), 0.52f)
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
            global.intensity = 0.68f;
            global.color = new Color(0.72f, 0.76f, 1f, 1f);
            global.shadowsEnabled = false;

            Transform player = FindPlayer();
            if (player == null) throw new InvalidOperationException("Sahnede PlayerMotor bulunamadı: " + path);

            GameObject rig = new GameObject("LightingRig");
            LightingDirector director = rig.AddComponent<LightingDirector>();
            director.Configure(AssetDatabase.LoadAssetAtPath<ChurchLightingProfile>(ProfilePath), global, player);
            if (isLevel)
            {
                ConfigureTorchLights();
                CreateWindowBeams(rig.transform);
                ConvertGameplayUnlitSprites();
            }
            else
            {
                CreateSandboxLights(rig.transform);
                ConvertGameplayUnlitSprites();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            int beams = CountFreeformBeams();
            Debug.Log("[LightingFactory] Kaydedildi: " + path + "; point lights=" + CountPointLights() + "; freeform beams=" + beams);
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
                        light.intensity = 0.72f;
                        light.pointLightOuterRadius = 3.3f;
                        light.blendStyleIndex = 1;
                        light.shadowsEnabled = false;
                    }
                }
                if (enabled) flicker.Configure(0.72f, 3.3f, Mathf.RoundToInt(transform.position.x * 17f));
            }
            Debug.Log("[LightingFactory] Meşaleler: toplam=" + torches.Count + ", açık=" + selected.Count + ", kapalı=" + (torches.Count - selected.Count));
        }

        static void CreateWindowBeams(Transform root)
        {
            Sprite cathedralBackground = AssetDatabase.LoadAssetAtPath<Sprite>(CathedralBackgroundPath);
            if (cathedralBackground == null) throw new InvalidOperationException("Katedral arka planı bulunamadı: " + CathedralBackgroundPath);
            float repeatWidth = cathedralBackground.bounds.size.x;
            float windowSpacing = repeatWidth / WindowCountPerBackgroundTile;
            float firstWindowCenter = windowSpacing * 0.5f;
            // Align each beam to the repeated background window grid, then validate its
            // full footprint against the actual Level_01 map cells.
            float[] sectionCenters = { 84f, 124f, 164f, 204f, 188f, 276f };
            float[] positions = new float[sectionCenters.Length];
            for (int i = 0; i < sectionCenters.Length; i++)
                positions[i] = LightingMath.NearestRepeatedAnchor(sectionCenters[i], repeatWidth, firstWindowCenter, windowSpacing);
            Color[] colors =
            {
                new Color(0.32f, 0.55f, 1f), new Color(0.64f, 0.35f, 0.92f),
                new Color(0.36f, 0.52f, 1f), new Color(0.54f, 0.66f, 1f),
                new Color(0.52f, 0.4f, 0.94f), new Color(0.62f, 0.48f, 0.9f)
            };
            float[] heights = { 29f, 20f, 30f, 34f, 42f, 42f };
            LevelMapData map = LevelMapParser.Parse(File.ReadAllText("Assets/_Project/Data/Levels/Level_01.txt"));
            int created = 0;
            for (int i = 0; i < positions.Length; i++)
            {
                if (!HasOpenBeamPath(map, Mathf.RoundToInt(positions[i]), Mathf.RoundToInt(heights[i])))
                {
                    Debug.LogWarning("[LightingFactory] Vitray huzmesi haritada açık bir koridor bulamadı: " + positions[i]);
                    continue;
                }
                GameObject beam = new GameObject("VitrailLight_" + (i + 1));
                beam.transform.SetParent(root, false);
                beam.transform.position = new Vector3(positions[i], heights[i], 0f);
                Light2D light = beam.AddComponent<Light2D>();
                light.lightType = Light2D.LightType.Freeform;
                light.blendStyleIndex = 1;
                light.color = colors[i];
                light.intensity = 0.07f;
                light.shapeLightFalloffSize = 0.35f;
                light.shadowsEnabled = false;
                light.SetShapePath(new[]
                {
                    new Vector3(-0.35f, 0f), new Vector3(0.35f, 0f),
                    new Vector3(1.2f, -7f), new Vector3(-1.2f, -7f)
                });
                created++;
            }
            Debug.Log("[LightingFactory] Vitray huzmeleri: açık koridor=" + created + "/" + positions.Length);
        }

        static bool HasOpenBeamPath(LevelMapData map, int x, int topY)
        {
            // Beam polygon expands to about 2.4 cells at its foot. Keep a one-cell
            // margin on both sides and require the full vertical path to be empty.
            for (int y = topY; y >= topY - 7; y--)
            for (int cellX = x - 2; cellX <= x + 2; cellX++)
            {
                char cell = LevelMapParser.GetCell(map, cellX, y);
                if (cell != ' ' && cell != '.') return false;
            }
            return true;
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

        static int CountFreeformBeams()
        {
            int count = 0;
            foreach (Light2D light in UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
                if (light.enabled && light.lightType == Light2D.LightType.Freeform) count++;
            return count;
        }
    }
}
