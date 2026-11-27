using Game.Level;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Tests.Level
{
    public sealed class BreakableWallRegistryPlayModeTests
    {
        GameObject levelRoot;

        [Test]
        public void BreakableWall_RemovesRegistryCellFromSiblingGridHierarchy()
        {
            levelRoot = new GameObject("Level");
            var gridObject = new GameObject("Grid", typeof(Grid), typeof(SolidCellRegistry));
            gridObject.transform.SetParent(levelRoot.transform, false);
            CreateTilemap(gridObject.transform, "Ground");
            CreateTilemap(gridObject.transform, "NonHookable");

            var entities = new GameObject("Entities");
            entities.transform.SetParent(levelRoot.transform, false);
            var wallObject = new GameObject("BreakableWall", typeof(BoxCollider2D));
            wallObject.transform.SetParent(entities.transform, false);
            wallObject.transform.position = new Vector3(4.5f, 3.5f, 0f);
            BreakableWall wall = wallObject.AddComponent<BreakableWall>();

            Grid grid = gridObject.GetComponent<Grid>();
            SolidCellRegistry registry = gridObject.GetComponent<SolidCellRegistry>();
            Vector3Int cell = grid.WorldToCell(wall.transform.position);
            registry.Add(cell);

            Assert.That(wall.transform.parent.parent, Is.SameAs(levelRoot.transform));
            Assert.That(registry.Contains(cell), Is.True);

            wall.TakeHit(default);
            wall.TakeHit(default);
            wall.TakeHit(default);

            Assert.That(wall.IsBroken, Is.True);
            Assert.That(wall.GetComponent<Collider2D>().enabled, Is.False);
            Assert.That(registry.Contains(cell), Is.False);
        }

        [TearDown]
        public void Clean()
        {
            if (levelRoot != null) Object.DestroyImmediate(levelRoot);
        }

        static void CreateTilemap(Transform grid, string name)
        {
            var tilemap = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            tilemap.transform.SetParent(grid, false);
        }
    }
}
