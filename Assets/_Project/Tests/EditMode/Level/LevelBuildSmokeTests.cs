using System.Diagnostics;
using Game.Editor.Level;
using Game.Level;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Game.Tests.EditMode.Level
{
    public sealed class LevelBuildSmokeTests
    {
        const string TempAssetFolder = "Assets/_Project/Tests/EditMode/Level/TempLevelBuildSmoke";
        SceneSetup[] previousSceneSetup;

        [SetUp]
        public void CaptureSceneSetup()
        {
            previousSceneSetup = EditorSceneManager.GetSceneManagerSetup();
            if (AssetDatabase.IsValidFolder(TempAssetFolder)) AssetDatabase.DeleteAsset(TempAssetFolder);
        }

        [Test]
        public void BuildChurchFixture_CreatesCompositeTilemapsWithoutSavingScene()
        {
            const string map = "@name Smoke\n@theme church\nE W%~X#\nS######";

            LevelBuilder.BuildTextForSmokeTest(map, TempAssetFolder + "/church");

            GameObject gridObject = GameObject.Find("Grid");
            Assert.That(gridObject, Is.Not.Null);
            Tilemap ground = gridObject.transform.Find("Ground").GetComponent<Tilemap>();
            Tilemap nonHookable = gridObject.transform.Find("NonHookable").GetComponent<Tilemap>();
            Tilemap decor = gridObject.transform.Find("Decor").GetComponent<Tilemap>();
            Assert.That(ground.GetTile(new Vector3Int(1, 0, 0)), Is.InstanceOf<ThemeTile>());
            Assert.That(nonHookable.GetTile(new Vector3Int(5, 1, 0)), Is.InstanceOf<ThemeTile>());
            Assert.That(decor.GetTile(new Vector3Int(4, 1, 0)), Is.InstanceOf<ThemeTile>());

            AssertComposite(ground, true);
            AssertComposite(nonHookable, false);
        }

        [Test]
        public void BuildRealLevel01_CompletesWithinThirtySeconds()
        {
            var timer = Stopwatch.StartNew();
            Assert.DoesNotThrow(() => LevelBuilder.BuildAssetForSmokeTest(
                "Assets/_Project/Data/Levels/Level_01.txt", TempAssetFolder + "/church"));
            timer.Stop();

            // Önceki 24,6 sn ölçümü hata spam'i içeriyordu; import ve geometri için pay bırakılıyor.
            Assert.That(timer.Elapsed.TotalSeconds, Is.LessThan(30d),
                $"Level_01 kurulum süresi {timer.Elapsed.TotalSeconds:F2} saniye.");
        }

        [Test]
        public void ApplyLevelVisuals_AddsTowerSpritesWithoutChangingTilesOrCollider()
        {
            AssetDatabase.CreateFolder("Assets/_Project/Tests/EditMode/Level", "TempLevelBuildSmoke");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject grid = new GameObject("Grid", typeof(Grid));
            GameObject groundObject = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer));
            groundObject.transform.SetParent(grid.transform, false);
            GameObject surface = new GameObject("NonHookable", typeof(Tilemap), typeof(TilemapRenderer),
                typeof(TilemapCollider2D));
            surface.transform.SetParent(grid.transform, false);
            Tilemap tilemap = surface.GetComponent<Tilemap>();
            Tile tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, TempAssetFolder + "/tower-test-tile.asset");
            Tilemap ground = groundObject.GetComponent<Tilemap>();
            ground.SetTile(new Vector3Int(8, 0, 0), tile);
            ground.SetTile(new Vector3Int(79, 11, 0), tile);
            ground.SetTile(new Vector3Int(88, 11, 0), tile);
            Vector3Int cell = new Vector3Int(8, 12, 0);
            tilemap.SetTile(cell, tile);
            TilemapCollider2D collider = surface.GetComponent<TilemapCollider2D>();
            EditorSceneManager.SaveScene(scene, TempAssetFolder + "/tower-visual-test.unity");

            LevelPropFactory.ApplyLevelVisuals();

            Assert.That(tilemap.GetTile(cell), Is.SameAs(tile));
            Assert.That(surface.GetComponent<TilemapCollider2D>(), Is.SameAs(collider));
            Assert.That(collider.enabled, Is.True);
            Transform visuals = grid.transform.Find("LevelArtVisuals");
            Assert.That(visuals, Is.Not.Null);
            Assert.That(visuals.childCount, Is.EqualTo(4));
            SpriteRenderer renderer = visuals.GetChild(0).GetComponent<SpriteRenderer>();
            Assert.That(renderer, Is.Not.Null);
            Assert.That(renderer.sprite, Is.EqualTo(AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/_Project/Art/Environment/Level/church_tower_iron_top.png")));
            Assert.That(visuals.Find("HookableStoneMark"), Is.Not.Null);
            Assert.That(visuals.Find("HookableStoneMark").GetComponent<SpriteRenderer>().sprite,
                Is.EqualTo(AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/_Project/Art/Environment/Level/church_hookable_marker.png")));
            int chasmLipCount = 0;
            for (int i = 0; i < visuals.childCount; i++)
                if (visuals.GetChild(i).name == "FatalChasmLip") chasmLipCount++;
            Assert.That(chasmLipCount, Is.EqualTo(2));
        }

        static void AssertComposite(Tilemap tilemap, bool expectMerged)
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

            tilemapCollider.ProcessTilemapChanges();
            Physics2D.SyncTransforms();
            composite.GenerateGeometry();

            int tileCount = CountTiles(tilemap);
            Assert.That(tileCount, Is.GreaterThan(0));
            Assert.That(composite.shapeCount, Is.GreaterThan(0));
            if (expectMerged)
                Assert.That(composite.shapeCount, Is.LessThan(tileCount));
            else
                Assert.That(composite.shapeCount, Is.EqualTo(1));
        }

        static int CountTiles(Tilemap tilemap)
        {
            int count = 0;
            foreach (TileBase tile in tilemap.GetTilesBlock(tilemap.cellBounds))
                if (tile != null) count++;
            return count;
        }

        [TearDown]
        public void RestoreSceneAndDeleteTemporaryAssets()
        {
            try
            {
                if (previousSceneSetup != null && previousSceneSetup.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(previousSceneSetup);
                else
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
            finally
            {
                if (AssetDatabase.IsValidFolder(TempAssetFolder))
                {
                    AssetDatabase.DeleteAsset(TempAssetFolder);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                }
            }
        }
    }
}
