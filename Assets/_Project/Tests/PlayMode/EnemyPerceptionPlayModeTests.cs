using System.Collections;
using Game.Enemies;
using Game.Player;
using Game.Input;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public class EnemyPerceptionPlayModeTests
    {
        GameObject observer;
        GameObject playerObject;
        GameObject wall;
        EnemyDefinition definition;
        EnemyPerception perception;
        PlayerHealth player;
        PlayerMovementTuning movementTuning;
        PlayerHealthTuning healthTuning;

        [UnityTest]
        public IEnumerator OcclusionDirectionReactionAndLossUseConfiguredHysteresis()
        {
            observer = new GameObject("PerceptionObserver");
            playerObject = new GameObject("PerceptionPlayer") { layer = LayerMask.NameToLayer("Player") };
            playerObject.SetActive(false);
            playerObject.AddComponent<Rigidbody2D>().gravityScale = 0f;
            playerObject.AddComponent<BoxCollider2D>();
            PlayerInputReader input = playerObject.AddComponent<PlayerInputReader>();
            PlayerMotor motor = playerObject.AddComponent<PlayerMotor>();
            movementTuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            SetField(motor, "tuning", movementTuning);
            SetField(motor, "input", input);
            healthTuning = ScriptableObject.CreateInstance<PlayerHealthTuning>();
            player = playerObject.AddComponent<PlayerHealth>();
            SetField(player, "tuning", healthTuning);
            playerObject.SetActive(true);
            motor.ExternalControl = true;
            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            definition.groundLayers = LayerMask.GetMask("Ground");
            definition.detectionRadius = 5f;
            definition.rearDetectionRadius = 2f;
            definition.loseTargetRadius = 7f;
            definition.reactionDelay = .04f;
            definition.loseGrace = .1f;
            definition.memoryDuration = 2f;
            perception = new EnemyPerception();
            perception.Reset(observer.transform.position);
            playerObject.transform.position = new Vector2(4f, 0f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            wall = new GameObject("SightBlocker") { layer = LayerMask.NameToLayer("Ground") };
            wall.transform.position = new Vector2(2f, 0f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(.2f, 3f);
            Physics2D.SyncTransforms();

            yield return new WaitForFixedUpdate();
            Assert.That(perception.Tick(observer.transform, player, definition, 1, Time.fixedDeltaTime), Is.False,
                "Ground collider oyuncunun arkasındaki görüş hattını kesmeli");
            Object.DestroyImmediate(wall);
            wall = null;
            Physics2D.SyncTransforms();
            for (int i = 0; i < 10; i++)
            {
                yield return new WaitForFixedUpdate();
                perception.Tick(observer.transform, player, definition, 1, Time.fixedDeltaTime);
            }
            Assert.That(perception.HasTarget, Is.True,
                $"tepki gecikmesi sonunda hedef algılanmalı; sight={perception.HasSight}, blocked={perception.SightBlocked}, memory={perception.HasMemory}, end={perception.SightEnd}, mask={definition.groundLayers.value}");
            Assert.That(perception.LastSeenPosition, Is.EqualTo(new Vector2(4f, 0f)));

            for (int i = 0; i < 10; i++)
            {
                playerObject.transform.position = new Vector2(i % 2 == 0 ? 4.9f : 5.1f, 0f);
                playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
                Physics2D.SyncTransforms();
                yield return new WaitForFixedUpdate();
                perception.Tick(observer.transform, player, definition, 1, Time.fixedDeltaTime);
                Assert.That(perception.HasTarget, Is.True, "algılama sınırı çevresindeki oyuncu durum titremesi üretmemeli");
            }

            playerObject.transform.position = new Vector2(6f, 0f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            Assert.That(perception.Tick(observer.transform, player, definition, 1, Time.fixedDeltaTime), Is.True,
                "algılama yarıçapı ile bırakma yarıçapı arasındaki histerezis hedefi korumalı");
            Assert.That(perception.LastSeenPosition, Is.EqualTo(new Vector2(6f, 0f)));

            playerObject.transform.position = new Vector2(8f, 0f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            Physics2D.SyncTransforms();
            for (int i = 0; i < 10; i++)
            {
                yield return new WaitForFixedUpdate();
                perception.Tick(observer.transform, player, definition, 1, Time.fixedDeltaTime);
            }
            Assert.That(perception.HasTarget, Is.False, "loseGrace bitince hedef bırakılmalı");
            Assert.That(perception.HasMemory, Is.True, "hafıza süresi dolana dek son görülen konum korunmalı");
            Assert.That(perception.LastSeenPosition, Is.EqualTo(new Vector2(6f, 0f)));

            playerObject.transform.position = new Vector2(-3f, 0f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            Physics2D.SyncTransforms();
            for (int i = 0; i < 10; i++)
            {
                yield return new WaitForFixedUpdate();
                perception.Tick(observer.transform, player, definition, 1, Time.fixedDeltaTime);
            }
            Assert.That(perception.HasTarget, Is.False, "arkadaki hedef kısa rearDetectionRadius ile sınırlanmalı");
            definition.memoryDuration = .1f;
            for (int i = 0; i < 10; i++)
            {
                yield return new WaitForFixedUpdate();
                perception.Tick(observer.transform, player, definition, 1, Time.fixedDeltaTime);
            }
            Assert.That(perception.HasMemory, Is.False, "memoryDuration geçince son görülen konum unutulmalı");
        }

        [TearDown]
        public void TearDown()
        {
            if (wall != null) Object.DestroyImmediate(wall);
            if (observer != null) Object.DestroyImmediate(observer);
            if (playerObject != null) Object.DestroyImmediate(playerObject);
            if (definition != null) Object.DestroyImmediate(definition);
            if (movementTuning != null) Object.DestroyImmediate(movementTuning);
            if (healthTuning != null) Object.DestroyImmediate(healthTuning);
        }

        static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field.SetValue(target, value);
        }
    }
}
