using System.Collections;
using System.Reflection;
using System;
using Game.Combat;
using Game.Enemies;
using Game.Hook;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public class EnemyAiPolishTests
    {
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        readonly GameObject[] enemies = new GameObject[2];
        readonly GameObject[] floors = new GameObject[8];
        GameObject playerObject;
        GameObject projectilePrefabObject;
        EnemyDefinition definition;
        PlayerHealthTuning playerTuning;
        PlayerMovementTuning movementTuning;
        ProjectileDefinition projectileDefinition;

        [UnityTest]
        public IEnumerator IdlePlayerInRangeIsDamagedByWalkerAttack()
        {
            yield return VerifyAttackDamagesPlayer(typeof(WalkerBrain), new Vector2(0f, 0f),
                new Vector2(3f, 0f));
        }

        [UnityTest]
        public IEnumerator IdlePlayerInRangeIsDamagedByFlyerDive()
        {
            yield return VerifyAttackDamagesPlayer(typeof(FlyerBrain), new Vector2(-2f, 0f),
                Vector2.zero);
        }

        [UnityTest]
        public IEnumerator IdlePlayerInRangeIsDamagedBySpitterProjectile()
        {
            yield return VerifyAttackDamagesPlayer(typeof(SpitterBrain), Vector2.zero,
                new Vector2(5f, 0f));
        }

        [UnityTest]
        public IEnumerator WalkerPatrolCrossesPerTileGroundColliders()
        {
            BuildTiledGround();
            BuildPlayer(new Vector2(0f, 30f));
            definition = CreateDefinition();
            definition.moveSpeed = 1.5f;
            definition.patrolRange = 10f;
            GameObject walker = BuildEnemy(typeof(WalkerBrain), new Vector2(-2f, .9f));
            yield return new WaitForSeconds(.8f);

            Assert.That(walker.transform.position.x, Is.GreaterThan(-2f));
            Assert.That(walker.transform.position.y, Is.GreaterThan(.78f), "Walker karo dikişinden düşmemeli");
        }

        [UnityTest]
        public IEnumerator FlyerHoversAbovePerTileGroundWithoutEmbedding()
        {
            BuildTiledGround();
            BuildPlayer(new Vector2(15f, 8f));
            definition = CreateDefinition();
            definition.gravityScale = 0f;
            definition.moveSpeed = 2f;
            definition.hoverAmplitude = .25f;
            GameObject flyer = BuildEnemy(typeof(FlyerBrain), new Vector2(0f, 2f));
            yield return new WaitForSeconds(.8f);

            Assert.That(float.IsNaN(flyer.transform.position.y), Is.False);
            Assert.That(flyer.transform.position.y, Is.GreaterThan(1f));
            Assert.That(flyer.transform.position.x, Is.EqualTo(0f).Within(.15f));
        }

        [UnityTest]
        public IEnumerator SpitterFleesAcrossPerTileGroundColliders()
        {
            BuildTiledGround();
            BuildPlayer(new Vector2(2.5f, .9f));
            definition = CreateDefinition();
            definition.fleeRadius = 4f;
            definition.retreatSpeed = 1.5f;
            GameObject spitter = BuildEnemy(typeof(SpitterBrain), new Vector2(.5f, .8f));
            yield return new WaitForSeconds(.6f);

            Assert.That(spitter.transform.position.x, Is.LessThan(.5f));
            Assert.That(spitter.transform.position.y, Is.GreaterThan(.68f), "Spitter karo dikişinde durmamalı veya düşmemeli");
        }

        IEnumerator VerifyAttackDamagesPlayer(System.Type brainType, Vector2 enemyPosition, Vector2 playerPosition)
        {
            Time.timeScale = 1f;
            EnemyAttackCoordinator.Reset();
            playerPosition.y = .9f;
            enemyPosition.y = .9f;
            BuildPlayer(playerPosition);
            if (brainType == typeof(WalkerBrain))
            {
                GameObject floor = new GameObject("AttackGround")
                {
                    layer = LayerMask.NameToLayer("Ground")
                };
                floor.transform.position = new Vector2(0f, -.5f);
                floor.AddComponent<BoxCollider2D>().size = new Vector2(20f, 1f);
                floors[0] = floor;
            }
            definition = CreateDefinition();
            definition.gravityScale = 0f;
            definition.detectionRadius = 12f;
            definition.loseTargetRadius = 16f;
            definition.attackRange = 5f;
            definition.tooCloseDistance = .5f;
            definition.telegraphDuration = .4f;
            definition.attackDuration = .8f;
            definition.moveSpeed = 2f;
            definition.chaseSpeed = 6f;
            definition.attackCooldown = 1f;
            definition.fleeRadius = 0f;
            definition.projectile = projectileDefinition = ScriptableObject.CreateInstance<ProjectileDefinition>();
            projectileDefinition.speed = 8f;
            projectileDefinition.damage = 1f;
            projectileDefinition.lifetime = 3f;

            GameObject enemy = BuildEnemy(brainType, enemyPosition);
            if (brainType == typeof(SpitterBrain)) BuildProjectilePrefab(enemy.GetComponent<SpitterBrain>());
            float initialHealth = playerObject.GetComponent<PlayerHealth>().CurrentHealth;
            bool sawTelegraph = false;
            bool sawAttack = false;
            EnemyBrain brain = enemy.GetComponent<EnemyBrain>();
            brain.StateChanged += (_, next) =>
            {
                if (next == EnemyState.Telegraph) sawTelegraph = true;
                if (next == EnemyState.Attack) sawAttack = true;
            };

            yield return new WaitForSeconds(2.5f);

            Assert.That(sawTelegraph, Is.True, brainType.Name + " telegraph başlamalı");
            if (brainType != typeof(SpitterBrain)) Assert.That(sawAttack, Is.True, brainType.Name + " saldırı durumuna geçmeli");
            Assert.That(playerObject.GetComponent<PlayerHealth>().CurrentHealth,
                Is.LessThan(initialHealth), brainType.Name + " girdisiz oyuncuya hasar vermeli");
        }

        GameObject BuildEnemy(System.Type brainType, Vector2 position)
        {
            int index = enemies[0] == null ? 0 : 1;
            GameObject enemy = new GameObject(brainType.Name.Replace("Brain", ""))
            {
                layer = LayerMask.NameToLayer("Enemy")
            };
            enemy.SetActive(false);
            enemy.transform.position = position;
            Rigidbody2D body = enemy.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            BoxCollider2D collider = enemy.AddComponent<BoxCollider2D>();
            collider.size = brainType == typeof(WalkerBrain)
                ? new Vector2(1.1f, 1.8f)
                : brainType == typeof(FlyerBrain)
                    ? new Vector2(.7f, 1.5f)
                    : new Vector2(.9f, 1.6f);
            enemy.AddComponent<ContactDamage>();
            enemy.AddComponent<HookPullable>();
            EnemyBrain brain = (EnemyBrain)enemy.AddComponent(brainType);
            EnemyHealth health = enemy.GetComponent<EnemyHealth>();
            SetField(brain, "definition", definition);
            SetField(brain, "player", playerObject.GetComponent<PlayerHealth>());
            SetField(health, "definition", definition);
            SetField(health, "brain", brain);
            enemy.SetActive(true);
            enemies[index] = enemy;
            return enemy;
        }

        void BuildPlayer(Vector2 position)
        {
            playerObject = new GameObject("IdlePlayer") { layer = LayerMask.NameToLayer("Player") };
            playerObject.SetActive(false);
            playerObject.transform.position = position;
            playerObject.AddComponent<Rigidbody2D>();
            playerObject.AddComponent<CapsuleCollider2D>().size = new Vector2(.8f, 1.8f);
            Game.Input.PlayerInputReader input = playerObject.AddComponent<Game.Input.PlayerInputReader>();
            PlayerMotor motor = playerObject.AddComponent<PlayerMotor>();
            playerTuning = ScriptableObject.CreateInstance<PlayerHealthTuning>();
            playerTuning.maxHealth = 5f;
            playerTuning.invulnerabilitySeconds = 1f;
            playerTuning.damageHitstop = 0f;
            playerTuning.knockbackSpeed = Vector2.zero;
            movementTuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            SetField(motor, "input", input);
            SetField(motor, "tuning", movementTuning);
            PlayerHealth health = playerObject.AddComponent<PlayerHealth>();
            SetField(health, "tuning", playerTuning);
            playerObject.SetActive(true);
            motor.ExternalControl = true;
        }

        void BuildTiledGround()
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            for (int i = 0; i < floors.Length; i++)
            {
                GameObject tile = new GameObject("GroundTile_" + i) { layer = groundLayer };
                tile.transform.position = new Vector2(i - 3, -.5f);
                tile.AddComponent<BoxCollider2D>().size = Vector2.one;
                floors[i] = tile;
            }
        }

        EnemyDefinition CreateDefinition()
        {
            EnemyDefinition result = ScriptableObject.CreateInstance<EnemyDefinition>();
            result.maxHealth = 3f;
            result.moveSpeed = 2f;
            result.chaseSpeed = 5f;
            result.detectionRadius = 10f;
            result.loseTargetRadius = 14f;
            result.groundLayers = LayerMask.GetMask("Ground");
            result.telegraphDuration = .4f;
            result.attackDuration = .8f;
            result.attackCooldown = 1f;
            result.attackRange = 5f;
            result.tooCloseDistance = 1f;
            result.fleeRadius = 0f;
            result.hoverFrequency = 1.5f;
            return result;
        }

        void BuildProjectilePrefab(SpitterBrain spitter)
        {
            projectilePrefabObject = new GameObject("SpitProjectilePrefab");
            projectilePrefabObject.AddComponent<Rigidbody2D>();
            projectilePrefabObject.AddComponent<CircleCollider2D>();
            Projectile projectile = projectilePrefabObject.AddComponent<Projectile>();
            SetField(spitter, "projectilePrefab", projectile);
        }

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

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            EnemyAttackCoordinator.Reset();
            foreach (Projectile projectile in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                if (projectile != null) Object.DestroyImmediate(projectile.gameObject);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null) Object.DestroyImmediate(enemies[i]);
                enemies[i] = null;
            }
            for (int i = 0; i < floors.Length; i++)
            {
                if (floors[i] != null) Object.DestroyImmediate(floors[i]);
                floors[i] = null;
            }
            if (projectilePrefabObject != null) Object.DestroyImmediate(projectilePrefabObject);
            if (playerObject != null) Object.DestroyImmediate(playerObject);
            if (definition != null) Object.DestroyImmediate(definition);
            if (projectileDefinition != null) Object.DestroyImmediate(projectileDefinition);
            if (playerTuning != null) Object.DestroyImmediate(playerTuning);
            if (movementTuning != null) Object.DestroyImmediate(movementTuning);
        }
    }
}
