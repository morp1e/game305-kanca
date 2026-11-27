using System.Collections;
using System.Reflection;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using Game.Hook;
using Game.Input;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class BrutePlayModeTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject bruteObject;
        GameObject playerObject;
        GameObject floorObject;
        GameObject hookVisual;
        GameObject cameraObject;
        EnemyDefinition definition;
        GrappleHookTuning hookTuning;
        PlayerMovementTuning movementTuning;
        PlayerHealthTuning playerHealthTuning;
        GameEvent respawnEvent;
        BruteBrain brain;
        PlayerMotor motor;
        GrappleHook hook;

        static void SetField(object target, string name, object value)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, Private);
                if (field == null) continue;
                field.SetValue(target, value);
                return;
            }

            throw new System.MissingFieldException(target.GetType().Name, name);
        }

        void BuildBrute(float telegraph = .05f, float active = .1f, float recover = .1f, float cooldown = .2f)
        {
            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            definition.maxHealth = 5f;
            definition.gravityScale = 3f;
            definition.moveSpeed = 1.5f;
            definition.chaseSpeed = 1.5f;
            definition.detectionRadius = 8f;
            definition.loseTargetRadius = 10f;
            definition.noticeWaitDuration = .05f;
            definition.telegraphDuration = telegraph;
            definition.attackDuration = active;
            definition.recoverDuration = recover;
            definition.attackCooldown = cooldown;
            definition.attackRange = 2f;
            definition.attackBoxForward = 1f;
            definition.attackBoxSize = new Vector2(2f, 1.5f);
            definition.attackDamage = 1f;
            definition.shieldArcDegrees = 120f;
            definition.knockbackResistance = 1f;

            respawnEvent = ScriptableObject.CreateInstance<GameEvent>();
            bruteObject = new GameObject("Brute") { layer = LayerMask.NameToLayer("Enemy") };
            bruteObject.SetActive(false);
            bruteObject.AddComponent<Rigidbody2D>();
            bruteObject.AddComponent<BoxCollider2D>().size = new Vector2(1.3f, 2.4f);
            bruteObject.AddComponent<ContactDamage>();
            HookPullable pullable = bruteObject.AddComponent<HookPullable>();
            SetField(pullable, "weightClass", HookWeightClass.Heavy);
            brain = bruteObject.AddComponent<BruteBrain>();
            EnemyHealth health = bruteObject.GetComponent<EnemyHealth>();
            SetField(brain, "definition", definition);
            SetField(health, "definition", definition);
            SetField(health, "brain", brain);
            SetField(health, "playerRespawnEvent", respawnEvent);
            bruteObject.SetActive(true);
        }

        void BuildPlayerWithHook()
        {
            floorObject = new GameObject("Floor") { layer = LayerMask.NameToLayer("Ground") };
            floorObject.transform.position = new Vector2(0f, -1f);
            floorObject.AddComponent<BoxCollider2D>().size = new Vector2(30f, 1f);
            cameraObject = new GameObject("Camera");
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;

            playerObject = new GameObject("Player") { layer = LayerMask.NameToLayer("Player") };
            playerObject.SetActive(false);
            playerObject.AddComponent<Rigidbody2D>();
            playerObject.AddComponent<CapsuleCollider2D>().size = new Vector2(.8f, 1.8f);
            PlayerInputReader input = playerObject.AddComponent<PlayerInputReader>();
            motor = playerObject.AddComponent<PlayerMotor>();
            movementTuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            SetField(motor, "tuning", movementTuning);
            SetField(motor, "input", input);
            hook = playerObject.AddComponent<GrappleHook>();
            hookVisual = new GameObject("HookVisual");
            hookTuning = ScriptableObject.CreateInstance<GrappleHookTuning>();
            SetField(hook, "tuning", hookTuning);
            SetField(hook, "input", input);
            SetField(hook, "body", motor);
            SetField(hook, "hookVisual", hookVisual.transform);
            SetField(hook, "aimCamera", camera);
            playerObject.SetActive(true);
        }

        [UnityTest]
        public IEnumerator HeavyHookPullsPlayerTowardFactoryBrute()
        {
            Time.timeScale = 1f;
            BuildBrute();
            BuildPlayerWithHook();
            bruteObject.transform.position = new Vector2(4f, .2f);
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();

            Assert.That(bruteObject.layer, Is.EqualTo(LayerMask.NameToLayer("Enemy")));
            Assert.That(bruteObject.GetComponent<HookPullable>().WeightClass, Is.EqualTo(HookWeightClass.Heavy));
            Assert.That((hookTuning.pullableLayers.value & (1 << bruteObject.layer)), Is.Not.Zero,
                "Factory Enemy katmanı varsayılan ağır/hedef maskesinde olmalı");

            Vector2 start = motor.Position;
            PlayerInputReader input = playerObject.GetComponent<PlayerInputReader>();
            input.SetPointerWorldOverride(bruteObject.transform.position);
            typeof(GrappleHook).GetMethod("FireHook", Private).Invoke(hook, null);

            for (int i = 0; i < 20 && hook.State != HookState.Pulling; i++) yield return new WaitForFixedUpdate();
            Assert.That(hook.State, Is.EqualTo(HookState.Pulling), "kanca Brute collider'ına tutunmalı");
            Assert.That(hook.ActivePullable, Is.SameAs(bruteObject.GetComponent<HookPullable>()));
            yield return new WaitForFixedUpdate();
            Assert.That(motor.Position.x, Is.GreaterThan(start.x), "ağır hedef oyuncuyu kendine çekmeli");
        }

        [UnityTest]
        public IEnumerator NextTelegraphWaitsForRecoverAndAttackCooldown()
        {
            BuildBrute(.04f, .08f, .1f, .2f);
            BuildPlayerWithHook();
            PlayerHealth playerHealth = playerObject.AddComponent<PlayerHealth>();
            playerHealthTuning = ScriptableObject.CreateInstance<PlayerHealthTuning>();
            SetField(playerHealth, "tuning", playerHealthTuning);
            SetField(brain, "player", playerHealth);
            bruteObject.GetComponent<ContactDamage>().enabled = false;
            bruteObject.transform.position = new Vector2(0f, 1.2f);
            playerObject.transform.position = new Vector2(1.6f, .9f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            motor.ExternalControl = true;
            Physics2D.SyncTransforms();

            float recoverStarted = -1f;
            float secondTelegraph = -1f;
            int telegraphs = 0;
            brain.StateChanged += (previous, next) =>
            {
                if (next == EnemyState.Recover && recoverStarted < 0f) recoverStarted = Time.time;
                if (next == EnemyState.Telegraph && ++telegraphs == 2) secondTelegraph = Time.time;
            };

            float deadline = Time.time + 3f;
            while (secondTelegraph < 0f && Time.time < deadline) yield return new WaitForFixedUpdate();

            Assert.That(secondTelegraph, Is.GreaterThanOrEqualTo(recoverStarted + definition.recoverDuration + definition.attackCooldown - .03f),
                "ikinci telegraph Recover ve cooldown tamamlanmadan başlamamalı");
        }

        [Test]
        public void PlayerRespawnClearsBruteAttackAndCooldownState()
        {
            BuildBrute();
            definition.resetOnPlayerRespawn = true;
            EnemyHealth health = bruteObject.GetComponent<EnemyHealth>();
            SetField(brain, "attackHitboxRemaining", .1f);
            SetField(brain, "cooldownRemaining", 1.5f);
            typeof(EnemyBrain).GetMethod("ChangeState", Private).Invoke(brain, new object[] { EnemyState.Attack });

            respawnEvent.Raise();

            Assert.That(health.IsDead, Is.False);
            Assert.That(brain.CurrentState, Is.EqualTo(EnemyState.Patrol));
            Assert.That(GetPrivateFloat(brain, "attackHitboxRemaining"), Is.Zero);
            Assert.That(GetPrivateFloat(brain, "cooldownRemaining"), Is.Zero);
        }

        static float GetPrivateFloat(object target, string name)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, Private);
                if (field != null) return (float)field.GetValue(target);
            }

            throw new System.MissingFieldException(target.GetType().Name, name);
        }

        [TearDown]
        public void Clean()
        {
            foreach (GameObject obj in new[] { bruteObject, playerObject, floorObject, hookVisual, cameraObject })
                if (obj != null) Object.DestroyImmediate(obj);
            if (definition != null) Object.Destroy(definition);
            if (hookTuning != null) Object.Destroy(hookTuning);
            if (movementTuning != null) Object.Destroy(movementTuning);
            if (playerHealthTuning != null) Object.Destroy(playerHealthTuning);
            if (respawnEvent != null) Object.Destroy(respawnEvent);
            Time.timeScale = 1f;
        }
    }
}
