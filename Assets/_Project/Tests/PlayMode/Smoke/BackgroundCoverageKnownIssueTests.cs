#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
    [Category("KnownIssue")]
    public sealed class BackgroundCoverageKnownIssueTests
    {
        const string LevelPath = "Assets/_Project/Scenes/Levels/Level_01.unity";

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
            float[] positions = { 8f, 60f, 125f, 210f, 280f };
            var gaps = new List<string>();
            foreach (float x in positions)
            {
                player.ExternalControl = true;
                player.GetComponent<Rigidbody2D>().position = new Vector2(x, player.Position.y);
                player.transform.position = new Vector2(x, player.Position.y);
                yield return new WaitForSeconds(.2f);
                float bottom = camera.transform.position.y - camera.orthographicSize;
                float top = camera.transform.position.y + camera.orthographicSize;
                foreach (ParallaxLayer layer in layers)
                {
                    SpriteRenderer renderer = layer.GetComponent<SpriteRenderer>();
                    if (renderer == null)
                    {
                        gaps.Add($"{layer.name} SpriteRenderer eksik x={x}.");
                        continue;
                    }
                    if (renderer.bounds.min.y > bottom + .1f)
                        gaps.Add($"{layer.name} alt sınırı x={x} noktasında açık: {renderer.bounds.min.y:F2} > {bottom:F2}.");
                    if (renderer.bounds.max.y < top - .1f)
                        gaps.Add($"{layer.name} üst sınırı x={x} noktasında açık: {renderer.bounds.max.y:F2} < {top:F2}.");
                }
            }
            Assert.That(gaps, Is.Empty, string.Join(" | ", gaps));
        }
    }
}
#endif
