using System.Diagnostics;
using Game.Editor.Level;
using Game.Level;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Game.Tests.EditMode.Level
{
    public sealed class LevelBuildSmokeTests
    {
        [Test]
        public void BuildChurchFixture_CreatesCompositeTilemapsWithoutSavingScene()
        {
            const string map = "@name Smoke\n@theme church\nE W%~X#\nS######";

            LevelBuilder.BuildTextForSmokeTest(map);

            GameObject gridObject = GameObject.Find("Grid");
            Assert.That(gridObject, Is.Not.Null);
            Tilemap ground = gridObject.transform.Find("Ground").GetComponent<Tilemap>();
            Tilemap nonHookable = gridObject.transform.Find("NonHookable").GetComponent<Tilemap>();
            Tilemap decor = gridObject.transform.Find("Decor").GetComponent<Tilemap>();
            Assert.That(ground.GetTile(new Vector3Int(1, 0, 0)), Is.InstanceOf<ThemeTile>());
            Assert.That(nonHookable.GetTile(new Vector3Int(5, 1, 0)), Is.InstanceOf<ThemeTile>());
            Assert.That(decor.GetTile(new Vector3Int(4, 1, 0)), Is.InstanceOf<ThemeTile>());

            AssertComposite(ground, 6);
            AssertComposite(nonHookable, 1);
        }

        [Test]
        public void BuildRealLevel01_CompletesWithinTenSeconds()
        {
            var timer = Stopwatch.StartNew();
            Assert.DoesNotThrow(() => LevelBuilder.BuildAssetForSmokeTest("Assets/_Project/Data/Levels/Level_01.txt"));
            timer.Stop();

            Assert.That(timer.Elapsed.TotalSeconds, Is.LessThan(10d),
                $"Level_01 kurulum süresi {timer.Elapsed.TotalSeconds:F2} saniye.");
        }

        static void AssertComposite(Tilemap tilemap, int tileCount)
        {
            TilemapCollider2D tilemapCollider = tilemap.GetComponent<TilemapCollider2D>();
            CompositeCollider2D composite = tilemap.GetComponent<CompositeCollider2D>();
            Rigidbody2D body = tilemap.GetComponent<Rigidbody2D>();

            Assert.That(tilemapCollider, Is.Not.Null);
            Assert.That(tilemapCollider.compositeOperation, Is.EqualTo(Collider2D.CompositeOperation.Merge));
            Assert.That(composite, Is.Not.Null);
            Assert.That(composite.geometryType, Is.EqualTo(CompositeCollider2D.GeometryType.Polygons));
            Assert.That(body, Is.Not.Null);
            Assert.That(body.bodyType, Is.EqualTo(RigidbodyType2D.Static));
            Assert.That(composite.shapeCount, Is.LessThan(tileCount));
        }

        [TearDown]
        public void ClearTemporaryScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }
}
