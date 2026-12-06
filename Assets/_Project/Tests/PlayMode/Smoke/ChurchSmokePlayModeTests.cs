#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Boss;
using Game.CameraRig;
using Game.Core;
using Game.Enemies;
using Game.Flow;
using Game.Level;
using Game.Player;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

namespace Game.Tests.Smoke
{
    [Category("Smoke")]
    public sealed class ChurchSmokePlayModeTests
    {
        const string LevelPath = "Assets/_Project/Scenes/Levels/Level_01.unity";
        readonly List<string> errors = new List<string>();

        [UnitySetUp]
        public IEnumerator CaptureConsoleErrors()
        {
            errors.Clear();
            Application.logMessageReceived += CaptureError;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator StopCapturingConsoleErrors()
        {
            Application.logMessageReceived -= CaptureError;
            yield return null;
        }

        void CaptureError(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add(type + ": " + message);
        }

        [UnityTest]
        public IEnumerator RealLevel_CheckpointsGroundCameraAndTiles()
        {
            yield return LoadLevel();
            PlayerMotor player = RequirePlayer();
            RespawnController respawn = player.GetComponent<RespawnController>();
            Assert.That(respawn, Is.Not.Null);
            Checkpoint[] checkpoints = UnityEngine.Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None);
            Assert.That(checkpoints.Length, Is.GreaterThan(0), "Bölümde checkpoint bulunamadı.");
            Array.Sort(checkpoints, (left, right) =>
            {
                int xOrder = left.transform.position.x.CompareTo(right.transform.position.x);
                return xOrder != 0 ? xOrder : left.transform.position.y.CompareTo(right.transform.position.y);
            });
            EnemyBrain[] enemies = UnityEngine.Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None);
            foreach (EnemyBrain enemy in enemies) enemy.transform.root.gameObject.SetActive(false);
            LevelBounds levelBounds = UnityEngine.Object.FindAnyObjectByType<LevelBounds>();
            Camera camera = Camera.main;
            Assert.That(levelBounds, Is.Not.Null);
            Assert.That(camera, Is.Not.Null);

            foreach (Checkpoint checkpoint in checkpoints)
            {
                player.ExternalControl = false;
                player.Velocity = Vector2.zero;
                player.GetComponent<Rigidbody2D>().position = checkpoint.transform.position + Vector3.up * 1.5f;
                player.transform.position = checkpoint.transform.position + Vector3.up * 1.5f;
                Physics2D.SyncTransforms();
                int groundWaitSteps = Mathf.CeilToInt(3f / Time.fixedDeltaTime);
                for (int step = 0; step < groundWaitSteps && !respawn.IsDead; step++)
                {
                    yield return new WaitForFixedUpdate();
                    if (player.IsGrounded) break;
                }
                Assert.That(respawn.IsDead, Is.False, checkpoint.name + " noktasında oyuncu öldü.");
                Assert.That(player.Position.y, Is.GreaterThan(checkpoint.transform.position.y - 2f),
                    $"{checkpoint.name} noktasında oyuncu düştü. {GroundFailureContext(checkpoint, player, respawn)}");
                Assert.That(player.IsGrounded, Is.True, GroundFailureContext(checkpoint, player, respawn));
                float killHeight = ReadPrivateField<float>(respawn, "killHeight");
                Assert.That(player.Position.y, Is.GreaterThan(killHeight), checkpoint.name + " noktasında killHeight altına indi.");
                Assert.That(levelBounds.Collider.OverlapPoint(camera.transform.position), Is.True,
                    $"{checkpoint.name} kamerası bölüm sınırı dışında: camera={camera.transform.position}, bounds={levelBounds.Collider.bounds}.");
            }

            Tilemap ground = GameObject.Find("Grid")?.transform.Find("Ground")?.GetComponent<Tilemap>();
            Assert.That(ground, Is.Not.Null, "Ground Tilemap bulunamadı.");
            CompositeCollider2D composite = ground.GetComponent<CompositeCollider2D>();
            Assert.That(composite, Is.Not.Null);
            Assert.That(composite.shapeCount, Is.GreaterThan(0), "Ground composite şekli üretmedi.");
            int tiles = 0;
            int sprites = 0;
            foreach (Vector3Int cell in ground.cellBounds.allPositionsWithin)
            {
                if (ground.GetTile(cell) == null) continue;
                tiles++;
                if (ground.GetSprite(cell) != null) sprites++;
            }
            Assert.That(tiles, Is.GreaterThan(0));
            Assert.That(sprites, Is.EqualTo(tiles), "Play modunda zemin karo sprite'ları eksik.");
            AssertNoConsoleErrors();
        }

        static string GroundFailureContext(Checkpoint checkpoint, PlayerMotor player, RespawnController respawn)
        {
            Bounds playerBounds = player.BodyCollider.bounds;
            Vector2 rayOrigin = new Vector2(playerBounds.center.x, playerBounds.min.y - 0.02f);
            RaycastHit2D[] hits = Physics2D.RaycastAll(rayOrigin, Vector2.down, 10f);
            RaycastHit2D nearestSolid = default;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == null || hits[i].collider.isTrigger) continue;
                if (nearestSolid.collider == null || hits[i].distance < nearestSolid.distance) nearestSolid = hits[i];
            }
            string below = nearestSolid.collider != null
                ? $"{nearestSolid.collider.name} (layer={LayerMask.LayerToName(nearestSolid.collider.gameObject.layer)}, distance={nearestSolid.distance:F3})"
                : "<none>";
            return $"checkpoint={checkpoint.transform.position}, currentCheckpoint={respawn.CurrentCheckpoint}, player={player.Position}, below={below}.";
        }

        [UnityTest]
        public IEnumerator EveryPlacedEnemySpeciesAwakensWithoutErrorsForFiveSeconds()
        {
            yield return LoadLevel();
            PlayerMotor player = RequirePlayer();
            Type[] required = { typeof(WalkerBrain), typeof(SpitterBrain), typeof(FlyerBrain), typeof(BruteBrain) };
            foreach (Type type in required)
            {
                var brain = UnityEngine.Object.FindAnyObjectByType(type) as EnemyBrain;
                Assert.That(brain, Is.Not.Null, type.Name + " Level_01 sahnesinde yok.");
                player.ExternalControl = true;
                player.Velocity = Vector2.zero;
                Vector2 target = brain.transform.position + Vector3.left * 4f;
                player.GetComponent<Rigidbody2D>().position = target;
                player.transform.position = target;
                float until = Time.realtimeSinceStartup + 5f;
                while (Time.realtimeSinceStartup < until) yield return null;
                Assert.That(brain.gameObject.activeInHierarchy, Is.True, type.Name + " 5 saniyede etkin kalmadı.");
                AssertNoConsoleErrors();
            }
        }

        [UnityTest]
        public IEnumerator BossArenaStartsAttacksAndResetsAfterPlayerDeath()
        {
            yield return LoadLevel();
            PlayerMotor player = RequirePlayer();
            BossArena arena = UnityEngine.Object.FindAnyObjectByType<BossArena>();
            Assert.That(arena, Is.Not.Null, "Level_01 boss arenası yok.");
            BossBrain boss = arena.GetComponentInChildren<BossBrain>(true);
            Assert.That(boss, Is.Not.Null);
            player.ExternalControl = true;
            player.Velocity = Vector2.zero;
            Collider2D entry = ReadPrivateField<Collider2D>(arena, "entryTrigger");
            Assert.That(entry, Is.Not.Null, "Arena giriş trigger'ı atanmamış.");
            Vector2 arenaPosition = entry.bounds.center;
            player.GetComponent<Rigidbody2D>().position = arenaPosition;
            player.transform.position = arenaPosition;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            float startDeadline = Time.realtimeSinceStartup + 3f;
            while (boss.State == BossState.Dormant && Time.realtimeSinceStartup < startDeadline) yield return null;
            Assert.That(boss.State, Is.Not.EqualTo(BossState.Dormant), "Arena tetiklenince dövüş başlamadı.");
            Vector2 attackTarget = boss.transform.position + Vector3.left * 4f;
            player.GetComponent<Rigidbody2D>().position = attackTarget;
            player.transform.position = attackTarget;
            Physics2D.SyncTransforms();

            float attackDeadline = Time.realtimeSinceStartup + 10f;
            while (boss.State != BossState.Active && Time.realtimeSinceStartup < attackDeadline) yield return null;
            Assert.That(boss.State, Is.EqualTo(BossState.Active), "Boss 10 saniyede saldırı başlatmadı.");
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            Assert.That(health, Is.Not.Null);
            health.TakeHit(new Game.Combat.HitInfo(999f, Vector2.left, 0f, health));
            RespawnController respawn = player.GetComponent<RespawnController>();
            float resetDeadline = Time.realtimeSinceStartup + 3f;
            while ((!respawn.IsDead || boss.State != BossState.Dormant) && Time.realtimeSinceStartup < resetDeadline) yield return null;
            Assert.That(boss.State, Is.EqualTo(BossState.Dormant), "Oyuncu ölünce arena boss'u sıfırlanmadı.");
            AssertNoConsoleErrors();
        }

        [UnityTest]
        public IEnumerator TitleLevelEndFlowAndThreeHundredFrameBaseline()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Menus/Title.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            SceneFlow flow = SceneFlow.Ensure();
            flow.StartGame();
            yield return WaitForScene("Level_01", 8f);
            while (flow.IsLoading) yield return null;
            PlayerMotor player = RequirePlayer();
            var frameTimes = new List<float>(300);
            for (int i = 0; i < 300; i++)
            {
                frameTimes.Add(Time.unscaledDeltaTime);
                yield return null;
            }
            float averageMs = 1000f * Average(frameTimes);
            Debug.Log($"SMOKE_PERF Level_01 frames=300 averageFrameMs={averageMs:F3} mode=batch-nographics (not representative)");

            GameEvent gameWon = ReadPrivateField<GameEvent>(flow, "gameWon");
            Assert.That(gameWon, Is.Not.Null, "SceneFlow oyun bitti kanalı atanmamış.");
            gameWon.Raise();
            yield return WaitForScene("End", 8f);
            AssertNoConsoleErrors();
        }

        [UnityTest]
        public IEnumerator GroundSpritesAndShapesRemainValidOnRepeatedPlayModeEntry()
        {
            yield return LoadLevel();
            yield return null;
            Tilemap ground = GameObject.Find("Grid")?.transform.Find("Ground")?.GetComponent<Tilemap>();
            Assert.That(ground, Is.Not.Null);
            Assert.That(ground.GetComponent<CompositeCollider2D>().shapeCount, Is.GreaterThan(0));
            foreach (Vector3Int cell in ground.cellBounds.allPositionsWithin)
                if (ground.GetTile(cell) != null) Assert.That(ground.GetSprite(cell), Is.Not.Null, $"Sprite eksik: {cell}");
            AssertNoConsoleErrors();
        }

        IEnumerator LoadLevel()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(LevelPath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        static PlayerMotor RequirePlayer()
        {
            PlayerMotor player = UnityEngine.Object.FindAnyObjectByType<PlayerMotor>();
            Assert.That(player, Is.Not.Null, "Level_01 PlayerMotor bulunamadı.");
            return player;
        }

        static IEnumerator WaitForScene(string sceneName, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (SceneManager.GetActiveScene().name != sceneName && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(sceneName), $"{sceneName} sahnesi zamanında yüklenmedi.");
        }

        static T ReadPrivateField<T>(object source, string name)
        {
            FieldInfo field = source.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name + " test yapılandırma alanı bulunamadı.");
            return (T)field.GetValue(source);
        }

        static float Average(List<float> values)
        {
            float total = 0f;
            foreach (float value in values) total += value;
            return values.Count == 0 ? 0f : total / values.Count;
        }

        void AssertNoConsoleErrors()
        {
            Assert.That(errors, Is.Empty, "Unity Console hata/exception kayıtları: " + string.Join(" | ", errors));
        }
    }
}
#endif
