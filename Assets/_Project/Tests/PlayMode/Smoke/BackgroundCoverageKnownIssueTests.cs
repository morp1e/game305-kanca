#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Game.Atmosphere;
using Game.CameraRig;
using Game.Level;
using Game.Player;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests.Smoke
{
    [Category("Smoke")]
    public sealed class BackgroundCoverageKnownIssueTests
    {
        const string LevelPath = "Assets/_Project/Scenes/Levels/Level_01.unity";
        const string AtmospherePath = "Assets/_Project/Data/Levels/Themes/church.atmosphere.json";

        static PlayerMotor RequirePlayer()
        {
            PlayerMotor player = UnityEngine.Object.FindAnyObjectByType<PlayerMotor>();
            Assert.That(player, Is.Not.Null);
            return player;
        }

        static IEnumerator LoadLevel()
        {
            Assert.That(File.Exists(LevelPath), Is.True);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(LevelPath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator BackgroundLayersCoverCameraVerticallyAtFiveLevelPositions()
        {
            yield return LoadLevel();
            PlayerMotor player = RequirePlayer();
            Camera camera = Camera.main;
            ParallaxLayer[] layers = UnityEngine.Object.FindObjectsByType<ParallaxLayer>(FindObjectsSortMode.None);
            Assert.That(layers.Length, Is.GreaterThan(0), "Arka plan parallax katmanı bulunamadı.");
            Assert.That(File.Exists(AtmospherePath), Is.True, "Kilise atmosfer tanımı bulunamadı.");
            Assert.That(AtmosphereJson.TryParse(File.ReadAllText(AtmospherePath), out AtmosphereDefinition atmosphere, out string error),
                Is.True, error);
            Assert.That(atmosphere.layers.Length, Is.GreaterThan(0), "Kilise atmosfer katmanı bulunamadı.");
            Assert.That(atmosphere.regions, Has.Length.EqualTo(3), "Kilise bölge arka planları bulunamadı.");
            ParallaxLayer baseLayer = FindLayer(layers, 0);
            Assert.That(baseLayer, Is.Not.Null, "Arka plan taban katmanı bulunamadı.");

            Vector2[] positions =
            {
                new Vector2(8f, 12f),
                new Vector2(60f, 12f),
                new Vector2(125f, 10f),
                new Vector2(210f, 26f),
                new Vector2(280f, 31f)
            };
            var gaps = new List<string>();
            foreach (Vector2 position in positions)
            {
                player.ExternalControl = true;
                player.GetComponent<Rigidbody2D>().position = position;
                player.transform.position = position;
                yield return new WaitForSeconds(.2f);
                float bottom = camera.transform.position.y - camera.orthographicSize;
                float top = camera.transform.position.y + camera.orthographicSize;
                CheckCoverage(baseLayer, "taban", position, bottom, top, gaps);
                for (int i = 1; i < atmosphere.layers.Length; i++)
                {
                    AtmosphereLayerDefinition definition = atmosphere.layers[i];
                    if (definition == null || definition.decorative) continue;
                    ParallaxLayer layer = FindLayer(layers, i);
                    if (layer == null)
                    {
                        gaps.Add($"AtmosphereLayer_{i} eksik x={position.x} y={position.y}.");
                        continue;
                    }
                    CheckCoverage(layer, layer.name, position, bottom, top, gaps);
                }

                foreach (AtmosphereRegionDefinition region in atmosphere.regions)
                {
                    if (AtmosphereRegionBlend.CalculateWeight(position.x, region.startX, region.endX, region.fadeWidth) <= 0f)
                        continue;
                    for (int i = 0; i < region.layers.Length; i++)
                    {
                        ParallaxLayer layer = FindRegionLayer(layers, region.id, i);
                        if (layer == null)
                        {
                            gaps.Add($"AtmosphereRegion_{region.id}_{i} eksik x={position.x} y={position.y}.");
                            continue;
                        }
                        CheckCoverage(layer, layer.name, position, bottom, top, gaps);
                    }
                }
            }
            Assert.That(gaps, Is.Empty, string.Join(" | ", gaps));
        }

        static ParallaxLayer FindLayer(ParallaxLayer[] layers, int index)
        {
            string targetName = "AtmosphereLayer_" + index;
            foreach (ParallaxLayer layer in layers)
                if (layer.name == targetName) return layer;
            return null;
        }

        static ParallaxLayer FindRegionLayer(ParallaxLayer[] layers, string regionId, int index)
        {
            string targetName = "AtmosphereRegion_" + regionId + "_" + index;
            foreach (ParallaxLayer layer in layers)
                if (layer.name == targetName) return layer;
            return null;
        }

        static void CheckCoverage(ParallaxLayer layer, string label, Vector2 position,
            float bottom, float top, List<string> gaps)
        {
            SpriteRenderer renderer = layer.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                gaps.Add($"{label} SpriteRenderer eksik x={position.x} y={position.y}.");
                return;
            }
            if (renderer.bounds.min.y > bottom + .1f)
                gaps.Add($"{label} alt sınırı x={position.x} y={position.y} noktasında açık: {renderer.bounds.min.y:F2} > {bottom:F2}.");
            if (renderer.bounds.max.y < top - .1f)
                gaps.Add($"{label} üst sınırı x={position.x} y={position.y} noktasında açık: {renderer.bounds.max.y:F2} < {top:F2}.");
        }
    }
}
#endif
