using System.IO;
using Game.Atmosphere;
using Game.CameraRig;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Editor.Level
{
    public static class AtmosphereBuilder
    {
        const string ThemeDirectory = "Assets/_Project/Data/Levels/Themes";

        public static void Build(Transform root, string themeId, RectInt cells)
        {
            string jsonPath = ThemeDirectory + "/" + themeId + ".atmosphere.json";
            if (!File.Exists(jsonPath))
            {
                Debug.LogWarning("Atmosfer tanımı bulunamadı: " + jsonPath);
                return;
            }

            string json = File.ReadAllText(jsonPath);
            if (!AtmosphereJson.TryParse(json, out AtmosphereDefinition definition, out string error))
            {
                Debug.LogWarning("Atmosfer tanımı okunamadı: " + jsonPath + " (" + error + ")");
                return;
            }

            if (!AtmosphereJson.TryParseColor(definition.ambientColor, out Color ambient))
            {
                Debug.LogWarning("Atmosfer ortam ışığı rengi geçersiz: " + jsonPath);
                return;
            }

            ApplyAmbient(ambient, definition.ambientIntensity);
            TorchPrefabFactory.Build(definition);
            Camera camera = Camera.main;
            ApplyCameraBackground(camera, definition.cameraBackground);
            Vector3 cameraStart = GetCameraStart(camera);
            for (int i = 0; i < definition.layers.Length; i++)
                BuildLayer(root, definition.layers[i], i, cells, camera, cameraStart);

            BuildDust(root, camera);
        }

        static void ApplyCameraBackground(Camera camera, string htmlColor)
        {
            if (camera == null || string.IsNullOrWhiteSpace(htmlColor)) return;
            if (!AtmosphereJson.TryParseColor(htmlColor, out Color color))
            {
                Debug.LogWarning("Atmosfer kamera arka plan rengi geçersiz: " + htmlColor);
                return;
            }
            camera.backgroundColor = color;
            camera.clearFlags = CameraClearFlags.SolidColor;
        }

        static Vector3 GetCameraStart(Camera camera)
        {
            if (camera == null) return Vector3.zero;
            CinemachineCamera[] virtualCameras = UnityEngine.Object.FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None);
            foreach (CinemachineCamera virtualCamera in virtualCameras)
            {
                if (virtualCamera.Follow == null) continue;
                Vector3 spawnPosition = virtualCamera.Follow.position;
                camera.transform.position = new Vector3(spawnPosition.x, spawnPosition.y, camera.transform.position.z);
                return camera.transform.position;
            }
            return camera.transform.position;
        }

        static void ApplyAmbient(Color color, float intensity)
        {
            Light2D global = null;
            Light2D[] lights = UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None);
            foreach (Light2D candidate in lights)
            {
                if (candidate.lightType != Light2D.LightType.Global) continue;
                global = candidate;
                break;
            }
            if (global == null)
            {
                global = new GameObject("Global Light 2D").AddComponent<Light2D>();
                global.lightType = Light2D.LightType.Global;
            }
            global.color = color;
            global.intensity = Mathf.Max(0f, intensity);
        }

        static void BuildLayer(Transform root, AtmosphereLayerDefinition data, int index, RectInt cells, Camera camera, Vector3 cameraStart)
        {
            if (data == null || string.IsNullOrWhiteSpace(data.path)) return;
            ConfigureLayerImporter(data.path, data.ppu, data.tileX);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(data.path);
            if (sprite == null)
            {
                Debug.LogWarning("Atmosfer katmanının sprite'ı bulunamadı: " + data.path);
                return;
            }

            GameObject layer = new GameObject("AtmosphereLayer_" + index);
            layer.transform.SetParent(root, false);
            layer.transform.position = AtmosphereMath.LayerPosition(cells, sprite.bounds.size.y, data.y, data.parallax, cameraStart.x);
            float parallaxY = data.hasParallaxY ? data.parallaxY : data.parallax;
            if (data.hasParallaxY)
                layer.transform.position = new Vector3(
                    layer.transform.position.x,
                    AtmosphereMath.LayerStartY(cells, sprite.bounds.size.y, data.y, cameraStart.y, true),
                    layer.transform.position.z);

            SpriteRenderer renderer = layer.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = data.sortingOrder;
            renderer.drawMode = data.tileX ? SpriteDrawMode.Tiled : SpriteDrawMode.Simple;
            renderer.tileMode = SpriteTileMode.Continuous;
            if (!string.IsNullOrWhiteSpace(data.tint))
            {
                if (!AtmosphereJson.TryParseColor(data.tint, out Color tint))
                {
                    Debug.LogWarning("Atmosfer katmanı rengi geçersiz: " + data.tint);
                    tint = Color.white;
                }
                renderer.color = tint;
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null)
                {
                    Debug.LogWarning("Arka plan için Sprite-Unlit-Default shader bulunamadı.");
                }
                else
                {
                    renderer.sharedMaterial = new Material(shader) { name = "AtmosphereLayerTint_" + index };
                }
            }
            if (data.tileX)
            {
                float halfWidth = camera != null
                    ? camera.orthographicSize * camera.aspect
                    : 15f;
                renderer.size = new Vector2(
                    AtmosphereMath.TiledLayerWidth(cells.width, halfWidth, data.parallax),
                    sprite.bounds.size.y);
            }

            layer.AddComponent<ParallaxLayer>();
            var serialized = new SerializedObject(layer.GetComponent<ParallaxLayer>());
            serialized.FindProperty("factor").vector2Value = new Vector2(Mathf.Clamp01(data.parallax), Mathf.Clamp01(parallaxY));
            serialized.FindProperty("targetCamera").objectReferenceValue = camera;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ConfigureLayerImporter(string path, float ppu, bool tileX)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool changed = importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Single
                || !Mathf.Approximately(importer.spritePixelsPerUnit, Mathf.Max(1f, ppu))
                || importer.filterMode != FilterMode.Point
                || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.mipmapEnabled
                || settings.spriteMeshType != SpriteMeshType.FullRect
                || importer.wrapMode != (tileX ? TextureWrapMode.Repeat : TextureWrapMode.Clamp);
            if (!changed) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = Mathf.Max(1f, ppu);
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = tileX ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        static void BuildDust(Transform root, Camera camera)
        {
            var go = new GameObject("AtmosphereDust", typeof(ParticleSystem));
            go.transform.SetParent(root, false);
            ParticleSystem system = go.GetComponent<ParticleSystem>();
            var main = system.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(12f, 20f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.06f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f);
            main.startColor = new Color(0.84f, 0.78f, 0.58f, 0.16f);
            main.maxParticles = 60;
            var emission = system.emission;
            emission.rateOverTime = 3f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 20f, 1f);
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.035f, 0.035f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.01f, 0.045f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 20;
            go.AddComponent<DustFollower>().Configure(camera != null ? camera.transform : null, 15f);
            if (camera != null) go.transform.position = camera.transform.position;
        }
    }
}
