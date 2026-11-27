using System.Collections.Generic;
using System.Linq;
using Game.Editor.Level;
using Game.Level;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Tests.EditMode.Level
{
    public sealed class ThemeTileBehaviorTests
    {
        GameObject gridObject;
        Tilemap ground;
        Tilemap nonHookable;
        ThemeTile themeTile;
        Sprite[] sprites;
        Texture2D texture;

        const string TempAssetFolder = "Assets/_Project/Tests/EditMode/Level/TempThemeTileRoundTrip";

        [SetUp]
        public void SetUp()
        {
            gridObject = new GameObject("Grid", typeof(Grid), typeof(SolidCellRegistry));
            ground = CreateTilemap("Ground");
            nonHookable = CreateTilemap("NonHookable");
            texture = new Texture2D(16, 16);
            sprites = new Sprite[16];
            for (int i = 0; i < sprites.Length; i++)
                sprites[i] = Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(.5f, .5f));
            themeTile = ScriptableObject.CreateInstance<ThemeTile>();

            var surface = new LevelThemeSurface();
            surface.Fill.Add(new LevelThemeTile(0, 0));
            for (int mask = 0; mask < 16; mask++)
                surface.Rules.Add(mask, new List<LevelThemeTile> { new LevelThemeTile(mask, 0) });
            themeTile.Configure(surface, sprites, 16);
        }

        [TearDown]
        public void TearDown()
        {
            if (gridObject != null) Object.DestroyImmediate(gridObject);
            if (themeTile != null && !EditorUtility.IsPersistent(themeTile)) Object.DestroyImmediate(themeTile);
            if (sprites != null)
                foreach (Sprite sprite in sprites)
                    if (sprite != null) Object.DestroyImmediate(sprite);
            if (texture != null) Object.DestroyImmediate(texture);
            if (AssetDatabase.IsValidFolder(TempAssetFolder))
            {
                AssetDatabase.DeleteAsset(TempAssetFolder);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
        }

        [Test]
        public void GetTileData_RoundTripsSerializedSurfaceAndSpriteReferencesThroughAssetDatabase()
        {
            if (AssetDatabase.IsValidFolder(TempAssetFolder)) AssetDatabase.DeleteAsset(TempAssetFolder);
            AssetDatabase.CreateFolder("Assets/_Project/Tests/EditMode/Level", "TempThemeTileRoundTrip");

            string texturePath = TempAssetFolder + "/round-trip-sheet.asset";
            var persistentTexture = new Texture2D(16, 8, TextureFormat.RGBA32, false);
            AssetDatabase.CreateAsset(persistentTexture, texturePath);
            for (int column = 0; column < 2; column++)
            {
                Sprite sprite = Sprite.Create(persistentTexture, new Rect(column * 8, 0, 8, 8), new Vector2(.5f, .5f), 8f);
                sprite.name = $"round-trip_{column}_0";
                AssetDatabase.AddObjectToAsset(sprite, persistentTexture);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);

            Sprite[] persistentSprites = AssetDatabase.LoadAllAssetsAtPath(texturePath)
                .OfType<Sprite>()
                .OrderBy(sprite => sprite.name, System.StringComparer.Ordinal)
                .ToArray();
            Assert.That(persistentSprites, Has.Length.EqualTo(2));

            var surface = new LevelThemeSurface();
            surface.Fill.Add(new LevelThemeTile(0, 0));
            surface.FillWeights.Add(1);
            surface.FillPattern.AddRange(new[]
            {
                new LevelThemeTile(0, 0), new LevelThemeTile(1, 0),
                new LevelThemeTile(0, 0), new LevelThemeTile(1, 0)
            });
            surface.FillPatternWidth = 2;
            surface.FillPatternHeight = 2;
            surface.Rules.Add(0, new List<LevelThemeTile> { new LevelThemeTile(1, 0) });
            surface.RuleWeights.Add(0, new List<int> { 1 });
            surface.RulePatterns.Add(1, new List<LevelThemeTile>
            {
                new LevelThemeTile(0, 0), new LevelThemeTile(1, 0)
            });
            surface.RulePatternSizes.Add(1, (2, 1));

            string tilePath = TempAssetFolder + "/round-trip-theme.asset";
            if (themeTile != null) Object.DestroyImmediate(themeTile);
            themeTile = ThemeTileFactory.CreateSurfaceAsset(tilePath, surface, persistentSprites, 2);
            AssetDatabase.SaveAssets();

            var beforeReload = new SerializedObject(themeTile);
            Assert.That(beforeReload.FindProperty("fill").arraySize, Is.EqualTo(1));
            Assert.That(beforeReload.FindProperty("fillWeights").arraySize, Is.EqualTo(1));
            Assert.That(beforeReload.FindProperty("fillPattern").arraySize, Is.EqualTo(4));
            Assert.That(beforeReload.FindProperty("sprites").arraySize, Is.EqualTo(2));
            Assert.That(beforeReload.FindProperty("sprites").GetArrayElementAtIndex(1).objectReferenceValue,
                Is.SameAs(persistentSprites[1]));
            Assert.That(beforeReload.FindProperty("rules").arraySize, Is.EqualTo(2));

            Resources.UnloadAsset(themeTile);
            AssetDatabase.ImportAsset(tilePath, ImportAssetOptions.ForceUpdate);
            themeTile = AssetDatabase.LoadAssetAtPath<ThemeTile>(tilePath);
            Assert.That(themeTile, Is.Not.Null);

            var afterReload = new SerializedObject(themeTile);
            Assert.That(afterReload.FindProperty("fill").arraySize, Is.EqualTo(1));
            Assert.That(afterReload.FindProperty("fillWeights").arraySize, Is.EqualTo(1));
            Assert.That(afterReload.FindProperty("fillPattern").arraySize, Is.EqualTo(4));
            Assert.That(afterReload.FindProperty("fillPatternWidth").intValue, Is.EqualTo(2));
            Assert.That(afterReload.FindProperty("fillPatternHeight").intValue, Is.EqualTo(2));
            Assert.That(afterReload.FindProperty("sprites").arraySize, Is.EqualTo(2));
            Assert.That(afterReload.FindProperty("columns").intValue, Is.EqualTo(2));
            SerializedProperty spriteReferences = afterReload.FindProperty("sprites");
            for (int index = 0; index < persistentSprites.Length; index++)
                Assert.That(spriteReferences.GetArrayElementAtIndex(index).objectReferenceValue,
                    Is.SameAs(persistentSprites[index]));
            Assert.That(afterReload.FindProperty("rules").arraySize, Is.EqualTo(2));

            bool hasRuleVariants = false;
            bool hasRulePattern = false;
            SerializedProperty rules = afterReload.FindProperty("rules");
            for (int index = 0; index < rules.arraySize; index++)
            {
                SerializedProperty rule = rules.GetArrayElementAtIndex(index);
                bool hasVariants = rule.FindPropertyRelative("variants").arraySize == 1
                    && rule.FindPropertyRelative("weights").arraySize == 1;
                bool hasPattern = rule.FindPropertyRelative("pattern").arraySize == 2
                    && rule.FindPropertyRelative("patternWidth").intValue == 2
                    && rule.FindPropertyRelative("patternHeight").intValue == 1;
                hasRuleVariants |= hasVariants;
                hasRulePattern |= hasPattern;
            }
            Assert.That(hasRuleVariants, Is.True);
            Assert.That(hasRulePattern, Is.True);

            var cell = new Vector3Int(3, 3, 0);
            ground.SetTile(cell, themeTile);
            Assert.DoesNotThrow(() => ground.GetSprite(cell));
            Assert.That(ground.GetSprite(cell), Is.SameAs(persistentSprites[1]));
        }

        [Test]
        public void GetTileData_CombinesOwnMapSiblingMapAndRegistryNeighbors()
        {
            var cell = new Vector3Int(3, 3, 0);
            ground.SetTile(cell, themeTile);
            ground.SetTile(cell + Vector3Int.up, themeTile);
            nonHookable.SetTile(cell + Vector3Int.right, themeTile);
            gridObject.GetComponent<SolidCellRegistry>().Add(cell + Vector3Int.down);

            ground.RefreshTile(cell);
            Assert.That(ground.GetSprite(cell), Is.SameAs(sprites[7]));
        }

        [Test]
        public void GetTileData_RebuildsCacheAfterSiblingMapAppears()
        {
            Object.DestroyImmediate(nonHookable.gameObject);
            nonHookable = null;
            var cell = new Vector3Int(3, 3, 0);
            ground.SetTile(cell, themeTile);
            Assert.That(ground.GetSprite(cell), Is.Null);

            nonHookable = CreateTilemap("NonHookable");
            ground.RefreshTile(cell);
            Assert.That(ground.GetSprite(cell), Is.SameAs(sprites[0]));
        }

        [Test]
        public void GetTileData_TreatsTilemapBoundaryAsEmpty()
        {
            var cell = new Vector3Int(0, 0, 0);
            ground.SetTile(cell, themeTile);

            Assert.That(ground.GetSprite(cell), Is.SameAs(sprites[0]));
        }

        [Test]
        public void RefreshTile_RefreshesSiblingTilemapNeighbors()
        {
            var cell = new Vector3Int(2, 2, 0);
            ground.SetTile(cell, themeTile);
            Sprite initial = ground.GetSprite(cell);

            nonHookable.SetTile(cell + Vector3Int.right, themeTile);

            Assert.That(initial, Is.SameAs(sprites[0]));
            Assert.That(ground.GetSprite(cell), Is.SameAs(sprites[2]));
        }

        [Test]
        public void GetTileData_UsesWorldAnchoredMacroPattern()
        {
            var surface = new LevelThemeSurface();
            surface.FillPattern.AddRange(new[]
            {
                new LevelThemeTile(0, 0), new LevelThemeTile(1, 0),
                new LevelThemeTile(2, 0), new LevelThemeTile(3, 0)
            });
            surface.FillPatternWidth = 2;
            surface.FillPatternHeight = 2;
            themeTile.Configure(surface, sprites, 16);
            var cell = new Vector3Int(5, 7, 0);
            ground.SetTile(cell, themeTile);

            Assert.That(ground.GetSprite(cell), Is.SameAs(sprites[3]));
        }

        [Test]
        public void GetTileData_UsesConfiguredVariantWeights()
        {
            var surface = new LevelThemeSurface();
            surface.Fill.Add(new LevelThemeTile(0, 0));
            surface.Rules.Add(0, new List<LevelThemeTile>
            {
                new LevelThemeTile(1, 0), new LevelThemeTile(2, 0)
            });
            surface.RuleWeights.Add(0, new List<int> { 3, 1 });
            themeTile.Configure(surface, sprites, 16);
            int expected = LevelThemeLogic.SelectWeightedVariant(10, 14, surface.RuleWeights[0]) + 1;
            var cell = new Vector3Int(10, 14, 0);
            ground.SetTile(cell, themeTile);

            Assert.That(ground.GetSprite(cell), Is.SameAs(sprites[expected]));
        }

        [Test]
        public void GetTileData_UsesStableUnweightedVariants()
        {
            var surface = new LevelThemeSurface();
            surface.Fill.Add(new LevelThemeTile(0, 0));
            surface.Rules.Add(0, new List<LevelThemeTile>
            {
                new LevelThemeTile(4, 0), new LevelThemeTile(5, 0),
                new LevelThemeTile(6, 0), new LevelThemeTile(7, 0)
            });
            themeTile.Configure(surface, sprites, 16);
            var cell = new Vector3Int(11, 17, 0);
            int expected = 4 + LevelThemeLogic.SelectVariant(cell.x, cell.y, 4);
            ground.SetTile(cell, themeTile);

            Assert.That(ground.GetSprite(cell), Is.SameAs(sprites[expected]));
        }

        Tilemap CreateTilemap(string name)
        {
            var child = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            child.transform.SetParent(gridObject.transform, false);
            return child.GetComponent<Tilemap>();
        }
    }
}
