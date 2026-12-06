using System.Collections;
using System;
using System.Reflection;
using Game.Enemies;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public class EnemyAttackCoordinationPlayModeTests
    {
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        readonly GameObject[] enemies = new GameObject[3];
        GameObject playerObject;
        GameObject projectilePrefabObject;
        GameObject groundObject;
        EnemyDefinition definition;
        PlayerMovementTuning movementTuning;
        ProjectileDefinition projectileDefinition;

        static void SetField(object target, string name, object value)
        {
            for (System.Type type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, PrivateInstance);
                if (field == null) continue;
                field.SetValue(target, value);
                return;
            }

            throw new MissingFieldException(target.GetType().Name, name);
        }

        [UnityTest]
        public IEnumerator ThirdSpitterWaitsWhileTwoSpittersHoldAttackTokens()
        {
            Time.timeScale = 1f;
            EnemyAttackCoordinator.Reset();
            BuildPlayer();
            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            definition.reactionDelay = 0f;
            definition.gravityScale = 0f;
            definition.detectionRadius = 20f;
            definition.loseTargetRadius = 25f;
            definition.telegraphDuration = 5f;
            definition.moveSpeed = 0f;
            definition.attackTokenRetryInterval = .1f;

            SpitterBrain first = BuildSpitter(0);
            yield return new WaitForFixedUpdate();
            Assert.That(first.CurrentState, Is.EqualTo(EnemyState.Telegraph));

            SpitterBrain second = BuildSpitter(1);
            yield return new WaitForFixedUpdate();
            Assert.That(second.CurrentState, Is.EqualTo(EnemyState.Telegraph));

            SpitterBrain third = BuildSpitter(2);
            yield return new WaitForFixedUpdate();
            Assert.That(third.CurrentState, Is.EqualTo(EnemyState.Wait));
            Assert.That(EnemyAttackCoordinator.ActiveCount, Is.EqualTo(2));
            Assert.That(EnemyAttackCoordinator.WaitingCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator SpitterMovesFromNoticeThroughTelegraphAndFires()
        {
            Time.timeScale = 1f;
            EnemyAttackCoordinator.Reset();
            BuildPlayer();
            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            definition.reactionDelay = 0f;
            definition.gravityScale = 0f;
            definition.detectionRadius = 20f;
            definition.loseTargetRadius = 25f;
            definition.telegraphDuration = .04f;
            definition.attackCooldown = 1f;
            definition.moveSpeed = 0f;
            definition.projectile = projectileDefinition = ScriptableObject.CreateInstance<ProjectileDefinition>();
            SpitterBrain spitter = BuildSpitter(0);
            BuildProjectilePrefab(spitter);

            for (int i = 0; i < 10 && spitter.CurrentState != EnemyState.Recover; i++)
                yield return new WaitForFixedUpdate();

            Assert.That(spitter.CurrentState, Is.EqualTo(EnemyState.Recover));
            Projectile[] projectiles = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None);
            Assert.That(projectiles.Length, Is.GreaterThanOrEqualTo(2));
        }

        [UnityTest]
        public IEnumerator DisabledAttackPhaseReturnsToWaitAndCannotResumeWithoutToken()
        {
            Time.timeScale = 1f;
            EnemyAttackCoordinator.Reset();
            EnemyAttackCoordinator.MaxAttackers = 1;
            BuildPlayer();
            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            definition.reactionDelay = 0f;
            definition.gravityScale = 0f;
            definition.detectionRadius = 20f;
            definition.loseTargetRadius = 25f;
            definition.telegraphDuration = 5f;
            definition.moveSpeed = 0f;
            SpitterBrain spitter = BuildSpitter(0);
            yield return new WaitForFixedUpdate();
            Assert.That(spitter.CurrentState, Is.EqualTo(EnemyState.Telegraph));
            Assert.That(EnemyAttackCoordinator.ActiveCount, Is.EqualTo(1));

            spitter.enabled = false;

            Assert.That(spitter.CurrentState, Is.EqualTo(EnemyState.Wait));
            Assert.That(EnemyAttackCoordinator.ActiveCount, Is.EqualTo(0));
            object otherOwner = new object();
            Assert.That(EnemyAttackCoordinator.TryAcquire(otherOwner), Is.True);
            spitter.enabled = true;
            yield return new WaitForFixedUpdate();

            Assert.That(spitter.CurrentState, Is.EqualTo(EnemyState.Wait));
            Assert.That(EnemyAttackCoordinator.ActiveCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator LoweringMaximumMovesNewestAttackersToWait()
        {
            Time.timeScale = 1f;
            EnemyAttackCoordinator.Reset();
            EnemyAttackCoordinator.MaxAttackers = 3;
            BuildPlayer();
            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            definition.reactionDelay = 0f;
            definition.gravityScale = 0f;
            definition.detectionRadius = 20f;
            definition.loseTargetRadius = 25f;
            definition.telegraphDuration = 5f;
            definition.moveSpeed = 0f;

            SpitterBrain first = BuildSpitter(0);
            yield return new WaitForFixedUpdate();
            SpitterBrain second = BuildSpitter(1);
            yield return new WaitForFixedUpdate();
            SpitterBrain third = BuildSpitter(2);
            yield return new WaitForFixedUpdate();
            Assert.That(EnemyAttackCoordinator.ActiveCount, Is.EqualTo(3));

            EnemyAttackCoordinator.MaxAttackers = 1;

            Assert.That(EnemyAttackCoordinator.ActiveCount, Is.EqualTo(1));
            Assert.That(first.CurrentState, Is.EqualTo(EnemyState.Telegraph));
            Assert.That(second.CurrentState, Is.EqualTo(EnemyState.Wait));
            Assert.That(third.CurrentState, Is.EqualTo(EnemyState.Wait));
        }

        [UnityTest]
        public IEnumerator SpitterDoesNotFleeWhileWaitingForAnAttackToken()
        {
            Time.timeScale = 1f;
            EnemyAttackCoordinator.Reset();
            EnemyAttackCoordinator.MaxAttackers = 1;
            object tokenOwner = new object();
            Assert.That(EnemyAttackCoordinator.TryAcquire(tokenOwner), Is.True);
            BuildPlayer();
            playerObject.transform.position = new Vector2(10f, 3f);
            groundObject = new GameObject("Ground")
            {
                layer = LayerMask.NameToLayer("Ground")
            };
            groundObject.transform.position = new Vector2(0f, -.5f);
            groundObject.AddComponent<BoxCollider2D>().size = new Vector2(20f, 1f);
            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            definition.reactionDelay = 0f;
            definition.gravityScale = 0f;
            definition.detectionRadius = 20f;
            definition.loseTargetRadius = 25f;
            definition.fleeRadius = 5f;
            definition.retreatSpeed = 2f;
            definition.moveSpeed = 0f;
            SpitterBrain spitter = BuildSpitter(0, new Vector2(0f, .5f));
            yield return new WaitForFixedUpdate();
            Assert.That(spitter.CurrentState, Is.EqualTo(EnemyState.Wait));

            playerObject.transform.position = new Vector2(2f, 3f);
            Vector2 start = spitter.transform.position;
            yield return new WaitForFixedUpdate();

            Assert.That(spitter.CurrentState, Is.EqualTo(EnemyState.Wait));
            Assert.That(spitter.GetComponent<Rigidbody2D>().linearVelocity.x, Is.EqualTo(0f).Within(.01f));
            Assert.That(spitter.transform.position.x, Is.EqualTo(start.x).Within(.01f));
        }

        [UnityTest]
        public IEnumerator SpitterRecoveryEntersFleeAndReleasesTokenWhileTargetIsClose()
        {
            Time.timeScale = 1f;
            EnemyAttackCoordinator.Reset();
            BuildPlayer();
            playerObject.transform.position = new Vector2(10f, 3f);
            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            definition.reactionDelay = 0f;
            definition.gravityScale = 0f;
            definition.detectionRadius = 20f;
            definition.loseTargetRadius = 25f;
            definition.telegraphDuration = .04f;
            definition.attackCooldown = .12f;
            definition.fleeRadius = 3f;
            definition.retreatSpeed = 0f;
            definition.moveSpeed = 0f;
            SpitterBrain spitter = BuildSpitter(0, new Vector2(0f, 3f));

            for (int i = 0; i < 10 && spitter.CurrentState != EnemyState.Recover; i++)
                yield return new WaitForFixedUpdate();
            Assert.That(spitter.CurrentState, Is.EqualTo(EnemyState.Recover));
            Assert.That(EnemyAttackCoordinator.ActiveCount, Is.EqualTo(1));

            playerObject.transform.position = new Vector2(2f, 3f);
            for (int i = 0; i < 12 && spitter.CurrentState == EnemyState.Recover; i++)
                yield return new WaitForFixedUpdate();

            Assert.That(spitter.CurrentState, Is.EqualTo(EnemyState.Flee));
            Assert.That(EnemyAttackCoordinator.ActiveCount, Is.EqualTo(0));
        }

        SpitterBrain BuildSpitter(int index, Vector2? position = null)
        {
            GameObject enemy = new GameObject("Spitter_" + index)
            {
                layer = LayerMask.NameToLayer("Enemy")
            };
            enemy.SetActive(false);
            enemy.transform.position = position ?? new Vector2(index, 0f);
            enemy.AddComponent<Rigidbody2D>();
            enemy.AddComponent<BoxCollider2D>();
            enemy.AddComponent<Game.Combat.ContactDamage>();
            enemy.AddComponent<Game.Hook.HookPullable>();
            SpitterBrain brain = enemy.AddComponent<SpitterBrain>();
            EnemyHealth health = enemy.GetComponent<EnemyHealth>();
            SetField(brain, "definition", definition);
            SetField(brain, "player", playerObject.GetComponent<PlayerHealth>());
            SetField(health, "definition", definition);
            SetField(health, "brain", brain);
            enemies[index] = enemy;
            enemy.SetActive(true);
            return brain;
        }

        void BuildProjectilePrefab(SpitterBrain spitter)
        {
            projectilePrefabObject = new GameObject("ProjectilePrefab");
            projectilePrefabObject.AddComponent<Rigidbody2D>();
            projectilePrefabObject.AddComponent<CircleCollider2D>();
            Projectile projectile = projectilePrefabObject.AddComponent<Projectile>();
            SetField(spitter, "projectilePrefab", projectile);
        }

        void BuildPlayer()
        {
            playerObject = new GameObject("Player")
            {
                layer = LayerMask.NameToLayer("Player")
            };
            playerObject.SetActive(false);
            playerObject.transform.position = new Vector2(10f, 0f);
            playerObject.AddComponent<Rigidbody2D>();
            playerObject.AddComponent<CapsuleCollider2D>();
            PlayerMotor motor = playerObject.AddComponent<PlayerMotor>();
            movementTuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            SetField(motor, "tuning", movementTuning);
            playerObject.AddComponent<PlayerHealth>();
            playerObject.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Projectile[] projectiles = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None);
            for (int i = 0; i < projectiles.Length; i++)
            {
                if (projectiles[i] != null) Object.DestroyImmediate(projectiles[i].gameObject);
            }
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null) Object.DestroyImmediate(enemies[i]);
                enemies[i] = null;
            }
            if (groundObject != null) Object.DestroyImmediate(groundObject);
            if (projectilePrefabObject != null) Object.DestroyImmediate(projectilePrefabObject);
            if (playerObject != null) Object.DestroyImmediate(playerObject);
            if (definition != null) Object.DestroyImmediate(definition);
            if (movementTuning != null) Object.DestroyImmediate(movementTuning);
            if (projectileDefinition != null) Object.DestroyImmediate(projectileDefinition);
            EnemyAttackCoordinator.Reset();
            Time.timeScale = 1f;
        }
    }
}
