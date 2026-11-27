#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Game.Level;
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
