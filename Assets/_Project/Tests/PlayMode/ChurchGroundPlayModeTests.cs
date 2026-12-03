#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Game.Level;
using Game.Player;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

namespace Game.Tests.Level
{
    public sealed class ChurchGroundPlayModeTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Levels/Level_01.unity";

        [UnityTest]
        public IEnumerator Level01JohnFeetLineMatchesPlayerColliderBottomWhenGrounded()
        {
            Assert.That(File.Exists(ScenePath), Is.True);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            PlayerMotor motor = null;
            for (int i = 0; i < 120; i++)
            {
                yield return new WaitForFixedUpdate();
                motor = Object.FindFirstObjectByType<PlayerMotor>();
                if (motor != null && motor.IsGrounded) break;
            }
            Assert.That(motor, Is.Not.Null, "Level_01 PlayerRig bulunamadı.");
            Assert.That(motor.IsGrounded, Is.True, "Level_01 oyuncusu zeminde durmadı.");
            CapsuleCollider2D collider = motor.GetComponent<CapsuleCollider2D>();
            SpriteRenderer body = motor.transform.Find("Visual")?.GetComponent<SpriteRenderer>();
            Assert.That(collider, Is.Not.Null);
            Assert.That(body, Is.Not.Null);
            Physics2D.SyncTransforms();
            float deltaPixels = Mathf.Abs(body.bounds.min.y - collider.bounds.min.y) * 16f;
            Debug.Log($"LEVEL01_JOHN_FEET grounded={motor.IsGrounded} player={motor.transform.position} " +
                      $"spriteBottom={body.bounds.min.y:F4} colliderBottom={collider.bounds.min.y:F4} deltaPx={deltaPixels:F3}");
            Assert.That(deltaPixels, Is.LessThanOrEqualTo(1f), "John'un piksel ayak satırı collider tabanından ayrıldı.");
        }

        [UnityTest]
        public IEnumerator Level01GroundKeepsSpritesAndCompositeAfterEnteringPlay()
        {
            Assert.That(File.Exists(ScenePath), Is.True, "Kurulmuş Level_01 sahnesi gerekli.");
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            GameObject grid = GameObject.Find("Grid");
            Assert.That(grid, Is.Not.Null);
            Assert.That(grid.GetComponent<SolidCellRegistry>(), Is.Not.Null);
            Tilemap ground = grid.transform.Find("Ground")?.GetComponent<Tilemap>();
            Assert.That(ground, Is.Not.Null);

            int tileCount = 0;
            int spriteCount = 0;
            foreach (Vector3Int cell in ground.cellBounds.allPositionsWithin)
            {
                if (ground.GetTile(cell) == null) continue;
                tileCount++;
                if (ground.GetSprite(cell) != null) spriteCount++;
            }
            Assert.That(tileCount, Is.GreaterThan(6000), "Kilise sahnesinin gerçek zemini yüklenmedi.");
            Assert.That(spriteCount, Is.EqualTo(tileCount), "Play sırasında ThemeTile sprite'ları kayboldu.");
            CompositeCollider2D composite = ground.GetComponent<CompositeCollider2D>();
            Assert.That(composite, Is.Not.Null);
            Assert.That(composite.shapeCount, Is.GreaterThan(0).And.LessThan(tileCount),
                "Play sırasında birleşik zemin collider'ı kayboldu.");
        }

        [UnityTearDown]
        public IEnumerator UnloadLevel()
        {
            Scene level = SceneManager.GetSceneByPath(ScenePath);
            if (!level.IsValid() || !level.isLoaded) yield break;
            SceneManager.SetActiveScene(SceneManager.CreateScene("AfterChurchGroundTest"));
            yield return SceneManager.UnloadSceneAsync(level);
        }
    }
}
#endif
