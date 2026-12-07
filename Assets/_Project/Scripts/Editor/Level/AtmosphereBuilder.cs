using System.IO;
using Game.Atmosphere;
using Game.CameraRig;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Game.Editor.Level
{
    public static class AtmosphereBuilder
    {
        const string ThemeDirectory = "Assets/_Project/Data/Levels/Themes";
        const string LevelPath = "Assets/_Project/Scenes/Levels/Level_01.unity";

        public static void RebuildLevel01Presentation()
        {
            var scene = EditorSceneManager.OpenScene(LevelPath, OpenSceneMode.Single);
            GameObject grid = GameObject.Find("Grid");
            if (grid == null) throw new System.InvalidOperationException("Level_01 Grid bulunamadı.");
            for (int i = grid.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = grid.transform.GetChild(i);
                if (child.name.StartsWith("AtmosphereLayer_") || child.name.StartsWith("AtmosphereRegion_") || child.name == "AtmosphereDust")
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
            Tilemap ground = grid.transform.Find("Ground")?.GetComponent<Tilemap>();
            if (ground == null) throw new System.InvalidOperationException("Level_01 Ground Tilemap bulunamadı.");
            BoundsInt bounds = ground.cellBounds;
            Build(grid.transform, "church", new RectInt(bounds.xMin, bounds.yMin, bounds.size.x, bounds.size.y));
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException("Level_01 atmosferi kaydedilemedi.");
        }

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
            {
                GameObject layer = BuildLayer(root, definition.layers[i], i, cells, camera, cameraStart);
                if (layer != null && definition.regions.Length > 0)
                    layer.AddComponent<AtmosphereRegionBlend>().ConfigureOutsideRegions(camera, definition.regions);
            }
            for (int regionIndex = 0; regionIndex < definition.regions.Length; regionIndex++)
            {
                AtmosphereRegionDefinition region = definition.regions[regionIndex];
                if (region == null || region.layers == null) continue;
                for (int layerIndex = 0; layerIndex < region.layers.Length; layerIndex++)
                    BuildLayer(root, region.layers[layerIndex], layerIndex, cells, camera, cameraStart, region);
            }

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

        static GameObject BuildLayer(Transform root, AtmosphereLayerDefinition data, int index, RectInt cells, Camera camera,
            Vector3 cameraStart, AtmosphereRegionDefinition region = null)
        {
            if (data == null || string.IsNullOrWhiteSpace(data.path)) return null;
            ConfigureLayerImporter(data.path, 16f, data.tileX, data.tileY);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(data.path);
            if (sprite == null)
            {
                Debug.LogWarning("Atmosfer katmanının sprite'ı bulunamadı: " + data.path);
                return null;
            }

            string layerName = region == null
                ? "AtmosphereLayer_" + index
                : "AtmosphereRegion_" + region.id + "_" + index;
            GameObject layer = new GameObject(layerName);
            layer.transform.SetParent(root, false);
            float pivotY = sprite.rect.height <= 0f ? 0.5f : sprite.pivot.y / sprite.rect.height;
            bool viewBottom = data.anchor == "viewBottom";
            layer.transform.position = AtmosphereMath.LayerPosition(cells, sprite.bounds.size.y, pivotY, data.y, data.parallax, cameraStart.x);
            float sectionWidth = cells.width;
            if (region != null)
            {
                float regionCenterX = (region.startX + region.endX) * 0.5f;
                Vector3 position = layer.transform.position;
                position.x = regionCenterX + Mathf.Clamp01(data.parallax) * (cameraStart.x - regionCenterX);
                layer.transform.position = position;
                sectionWidth = region.endX - region.startX;
            }
            if (viewBottom && camera != null)
            {
                float bottom = AtmosphereMath.LayerBottomY(cameraStart.y, camera.orthographicSize, data.y);
                layer.transform.position = new Vector3(layer.transform.position.x,
                    AtmosphereMath.LayerPivotY(bottom, sprite.bounds.size.y, pivotY), layer.transform.position.z);
            }
            float parallaxY = viewBottom ? 0f : data.hasParallaxY ? data.parallaxY : data.parallax;

            SpriteRenderer renderer = layer.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = data.sortingOrder;
            renderer.drawMode = data.tileX || data.tileY ? SpriteDrawMode.Tiled : SpriteDrawMode.Simple;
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
            float halfWidth = camera != null ? camera.orthographicSize * camera.aspect : 15f;
            float viewHeight = camera != null ? camera.orthographicSize * 2f : 16.875f;
            float renderWidth = data.tileX
                ? AtmosphereMath.TiledLayerWidth(sectionWidth, halfWidth, data.parallax)
                : sprite.bounds.size.x;
            float renderHeight = data.tileY ? Mathf.Max(sprite.bounds.size.y, viewHeight) : sprite.bounds.size.y;
            if (data.tileX || data.tileY) renderer.size = new Vector2(renderWidth, renderHeight);

            ParallaxLayer parallax = layer.AddComponent<ParallaxLayer>();
            parallax.Configure(camera, new Vector2(Mathf.Clamp01(data.parallax), Mathf.Clamp01(parallaxY)),
                viewBottom, data.y, pivotY, renderHeight, data.tileX, sectionWidth);
            if (region != null)
            {
                float previewAlpha = renderer.color.a;
                layer.AddComponent<AtmosphereRegionBlend>().Configure(camera,
                    region.startX, region.endX, region.fadeWidth);
                Color previewColor = renderer.color;
                previewColor.a = previewAlpha;
                renderer.color = previewColor;
            }
            return layer;
        }

        static void ConfigureLayerImporter(string path, float ppu, bool tileX, bool tileY = false)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool changed = AtmosphereMath.NeedsPixelImportChange(
                importer.spritePixelsPerUnit,
                importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single,
                importer.filterMode == FilterMode.Point,
                importer.textureCompression == TextureImporterCompression.Uncompressed,
                importer.mipmapEnabled,
                settings.spriteMeshType == SpriteMeshType.FullRect,
                importer.wrapMode == (tileX || tileY ? TextureWrapMode.Repeat : TextureWrapMode.Clamp));
            if (!changed) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = tileX || tileY ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = tileX || tileY ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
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
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 20;
            go.AddComponent<DustFollower>().Configure(camera != null ? camera.transform : null, 15f);
            if (camera != null) go.transform.position = camera.transform.position;
        }
    }
}
