using System.Collections;
using System.Reflection;
using Game.Input;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

namespace Game.Tests
{
    public sealed class ThemeTileCompositePlayModeTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject floor;
        GameObject player;
        PlayerMovementTuning tuning;
        Tile tile;

        static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, Private).SetValue(target, value);

        [UnityTest]
        public IEnumerator DynamicPlayerCrossesFortyPlusMergedTileCellsWithoutVerticalKick()
        {
            floor = new GameObject("Ground", typeof(Grid));
            var mapObject = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer));
            mapObject.layer = LayerMask.NameToLayer("Ground");
            mapObject.transform.SetParent(floor.transform, false);
            Tilemap map = mapObject.GetComponent<Tilemap>();
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.colliderType = Tile.ColliderType.Grid;
            for (int x = 0; x < 64; x++) map.SetTile(new Vector3Int(x, -1, 0), tile);
            TilemapCollider2D tilemapCollider = mapObject.AddComponent<TilemapCollider2D>();
            tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
            CompositeCollider2D composite = mapObject.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.generationType = CompositeCollider2D.GenerationType.Synchronous;
            (mapObject.GetComponent<Rigidbody2D>() ?? mapObject.AddComponent<Rigidbody2D>()).bodyType = RigidbodyType2D.Static;
            Physics2D.SyncTransforms();

            // GroundCheckDistance can mark a falling player grounded before a physics contact exists.
            // Start slightly inside the surface so this test exercises actual composite contact.
            PlayerMotor motor = BuildPlayer(new Vector2(1.5f, 0.9f));
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            for (int i = 0; i < 150 && !(motor.IsGrounded && body.IsTouching(composite)); i++)
                yield return new WaitForFixedUpdate();
            Assert.That(motor.IsGrounded, Is.True, "oyuncu karo zeminine inmedi");
            Assert.That(body.IsTouching(composite), Is.True, "oyuncu birleşik collider'a gerçekten basmalı");

            motor.ExternalControl = true;
            motor.Velocity = Vector2.right * 8f;
            float startX = motor.Position.x;

            for (int i = 0; i < 300 && motor.Position.x - startX < 42f; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(body.IsTouching(composite), Is.True, $"zemin teması {i}. adımda kayboldu");
                Assert.That(motor.Velocity.x, Is.GreaterThan(7.5f), $"karo dikişi {i}. adımda yatay hızı kesti");
                Assert.That(motor.Position.y, Is.EqualTo(0.95f).Within(0.08f), $"{i}. adımda dikey sıçrama");
            }

            Assert.That(composite.pathCount, Is.LessThan(3), "64 karo tek bir collider sınırı oluşturmalı");
            Assert.That(motor.Position.x - startX, Is.GreaterThanOrEqualTo(42f), "oyuncu 40+ karoyu geçmeli");
            Assert.That(motor.Velocity.y, Is.EqualTo(0f).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator DynamicPlayerSlidesAlongFortyPlusMergedWallCells()
        {
            floor = new GameObject("Grid", typeof(Grid));
            var mapObject = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer));
            mapObject.layer = LayerMask.NameToLayer("Ground");
            mapObject.transform.SetParent(floor.transform, false);
            Tilemap map = mapObject.GetComponent<Tilemap>();
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.colliderType = Tile.ColliderType.Grid;
            for (int y = 0; y < 50; y++) map.SetTile(new Vector3Int(0, y, 0), tile);
            TilemapCollider2D tilemapCollider = mapObject.AddComponent<TilemapCollider2D>();
            tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
            CompositeCollider2D composite = mapObject.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.generationType = CompositeCollider2D.GenerationType.Synchronous;
            (mapObject.GetComponent<Rigidbody2D>() ?? mapObject.AddComponent<Rigidbody2D>()).bodyType = RigidbodyType2D.Static;
            Physics2D.SyncTransforms();

            PlayerMotor motor = BuildPlayer(new Vector2(1.45f, 1.5f));
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            motor.ExternalControl = true;
            motor.Velocity = new Vector2(-2f, 8f);
            float startY = motor.Position.y;
            int touchingSteps = 0;
            for (int i = 0; i < 300 && motor.Position.y - startY < 42f; i++)
            {
                yield return new WaitForFixedUpdate();
                if (body.IsTouching(composite)) touchingSteps++;
                Assert.That(motor.Velocity.y, Is.GreaterThan(7.5f), $"duvar dikişi {i}. adımda dikey hızı kesti");
                Assert.That(motor.Position.x, Is.InRange(1.35f, 1.55f), $"oyuncu {i}. adımda duvardan ayrıldı");
            }

            Assert.That(composite.pathCount, Is.LessThan(3), "50 karo tek bir duvar sınırı oluşturmalı");
            Assert.That(motor.Position.y - startY, Is.GreaterThanOrEqualTo(42f), "oyuncu 40+ duvar karosunu geçmeli");
            Assert.That(touchingSteps, Is.GreaterThan(250), "oyuncu duvar boyunca temasını korumalı");
        }

        PlayerMotor BuildPlayer(Vector2 position)
        {
            player = new GameObject("Player") { layer = LayerMask.NameToLayer("Player") };
            player.SetActive(false);
            player.transform.position = position;
            player.AddComponent<Rigidbody2D>();
            player.AddComponent<CapsuleCollider2D>().size = new Vector2(0.8f, 1.9f);
            PlayerInputReader input = player.AddComponent<PlayerInputReader>();
            PlayerMotor motor = player.AddComponent<PlayerMotor>();
            tuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            SetField(motor, "tuning", tuning);
            SetField(motor, "input", input);
            player.SetActive(true);
            return motor;
        }

        [TearDown]
        public void Clean()
        {
            if (player != null) Object.Destroy(player);
            if (floor != null) Object.Destroy(floor);
            if (tuning != null) Object.Destroy(tuning);
            if (tile != null) Object.Destroy(tile);
        }
    }
}
