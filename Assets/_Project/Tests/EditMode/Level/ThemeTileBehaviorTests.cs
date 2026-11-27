using System.Collections.Generic;
using Game.Level;
using NUnit.Framework;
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
            Object.DestroyImmediate(gridObject);
            Object.DestroyImmediate(themeTile);
            foreach (Sprite sprite in sprites) Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
        }

        [Test]
        public void GetTileData_CombinesOwnMapSiblingMapAndRegistryNeighbors()
        {
            var cell = new Vector3Int(3, 3, 0);
            ground.SetTile(cell, themeTile);
            ground.SetTile(cell + Vector3Int.up, themeTile);
            nonHookable.SetTile(cell + Vector3Int.right, themeTile);
            gridObject.GetComponent<SolidCellRegistry>().Add(cell + Vector3Int.down);

            Assert.That(ground.GetSprite(cell), Is.SameAs(sprites[7]));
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
