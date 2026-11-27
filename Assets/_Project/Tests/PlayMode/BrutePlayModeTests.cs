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
using UnityEngine.Tilemaps;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Game.Tests
{
    public class BrutePlayModeTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        const string BrutePrefabPath = "Assets/_Project/Prefabs/Enemies/Brute.prefab";
        GameObject bruteObject;
        GameObject playerObject;
        GameObject floorObject;
        GameObject farFloorObject;
        GameObject obstacleObject;
        GameObject floorGridObject;
        GameObject hookVisual;
        GameObject cameraObject;
        Tile groundTile;
        EnemyDefinition definition;
        GrappleHookTuning hookTuning;
        PlayerMovementTuning movementTuning;
        PlayerHealthTuning playerHealthTuning;
        GameEvent respawnEvent;
        BruteBrain brain;
        PlayerMotor motor;
        GrappleHook hook;
        bool ownsDefinition;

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
            ownsDefinition = true;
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

        void BuildPlayerWithHook(bool buildFloor = true)
        {
            if (buildFloor)
            {
                floorObject = new GameObject("Floor") { layer = LayerMask.NameToLayer("Ground") };
                floorObject.transform.position = new Vector2(0f, -1f);
                floorObject.AddComponent<BoxCollider2D>().size = new Vector2(30f, 1f);
            }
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

        void BuildFactoryBruteFromPrefab()
        {
#if UNITY_EDITOR
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrutePrefabPath);
            Assert.That(prefab, Is.Not.Null, "Factory Brute prefab bulunmalı");
            bruteObject = Object.Instantiate(prefab);
            bruteObject.name = "Brute_TestInstance";
            brain = bruteObject.GetComponent<BruteBrain>();
            Assert.That(brain, Is.Not.Null, "Factory prefab BruteBrain taşımalı");
            definition = brain.Definition;
            Assert.That(definition, Is.Not.Null, "Factory prefab EnemyDefinition referansı taşımalı");
            ownsDefinition = false;
#else
            Assert.Ignore("Brute prefab fixture'ı Editor AssetDatabase gerektirir.");
#endif
        }

        PlayerHealth BuildStationaryTarget(Vector2 position)
        {
            BuildPlayerWithHook(false);
            playerObject.transform.position = position;
            Rigidbody2D playerBody = playerObject.GetComponent<Rigidbody2D>();
            playerBody.position = position;
            motor.ExternalControl = true;
            playerObject.GetComponent<PlayerInputReader>().SetMoveXOverride(0f);

            PlayerHealth playerHealth = playerObject.AddComponent<PlayerHealth>();
            playerHealthTuning = ScriptableObject.CreateInstance<PlayerHealthTuning>();
            playerHealthTuning.maxHealth = 5f;
            playerHealthTuning.knockbackSpeed = Vector2.zero;
            playerHealthTuning.damageHitstop = 0f;
            SetField(playerHealth, "tuning", playerHealthTuning);
            return playerHealth;
        }

        void BuildBoxFloor(float centerX, float width)
        {
            floorObject = new GameObject("Ground") { layer = LayerMask.NameToLayer("Ground") };
            floorObject.transform.position = new Vector2(centerX, -.5f);
            floorObject.AddComponent<BoxCollider2D>().size = new Vector2(width, 1f);
        }

        IEnumerator WaitForBruteToStop(Vector2 startPosition, float minimumTravel)
        {
            bool enteredChase = false;
            bool movedTowardTarget = false;
            brain.StateChanged += (_, next) => enteredChase |= next == EnemyState.Chase;

            float deadline = Time.time + 4f;
            Rigidbody2D body = bruteObject.GetComponent<Rigidbody2D>();
            while (Time.time < deadline)
            {
                movedTowardTarget |= body.position.x >= startPosition.x + minimumTravel;
                if (enteredChase && movedTowardTarget && Mathf.Abs(body.linearVelocity.x) < .05f)
                    break;
                yield return new WaitForFixedUpdate();
            }

            Assert.That(enteredChase, Is.True, "Factory Brute önce Chase durumuna geçmeli");
            Assert.That(movedTowardTarget, Is.True, "Brute hedefe doğru yaklaşmalı");
            Assert.That(brain.CurrentState, Is.EqualTo(EnemyState.Chase));
            Assert.That(Mathf.Abs(body.linearVelocity.x), Is.LessThan(.05f), "engel önünde yatay hız sıfırlanmalı");

            Vector2 stoppedPosition = body.position;
            for (int i = 0; i < 20; i++) yield return new WaitForFixedUpdate();

            Assert.That(brain.CurrentState, Is.EqualTo(EnemyState.Chase), "hedef görünürken Brute Chase'te beklemeli");
            Assert.That(body.position.x, Is.EqualTo(stoppedPosition.x).Within(.03f), "Brute engele basmamalı");
            Assert.That(body.position.y, Is.EqualTo(startPosition.y).Within(.15f), "Brute boşluğa düşmemeli");
            int facing = (int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(brain);
            Assert.That(facing, Is.EqualTo(1), "Brute beklerken oyuncuya dönük kalmalı");
        }

        void ApplyFactoryBruteValues()
        {
            definition.maxHealth = 5f;
            definition.gravityScale = 3f;
            definition.moveSpeed = 1.5f;
            definition.chaseSpeed = 1.5f;
            definition.detectionRadius = 6f;
            definition.loseTargetRadius = 8f;
            definition.preferredSpacing = 3.5f;
            definition.spacingTolerance = .25f;
            definition.waitMoveSpeed = .75f;
            definition.noticeWaitDuration = .15f;
            definition.telegraphDuration = .6f;
            definition.attackDuration = .2f;
            definition.recoverDuration = 1.5f;
            definition.attackCooldown = 1.5f;
            definition.attackDamage = 2f;
            definition.attackRange = 2f;
            definition.attackBoxForward = 1f;
            definition.attackBoxSize = new Vector2(2f, 1.5f);
            definition.shieldArcDegrees = 120f;
            definition.knockbackResistance = 1f;
        }

        void BuildFactoryTileFloor()
        {
            floorGridObject = new GameObject("Grid", typeof(Grid));
            floorObject = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer))
            {
                layer = LayerMask.NameToLayer("Ground")
            };
            floorObject.transform.SetParent(floorGridObject.transform, false);

            Tilemap tilemap = floorObject.GetComponent<Tilemap>();
            groundTile = ScriptableObject.CreateInstance<Tile>();
            groundTile.colliderType = Tile.ColliderType.Grid;
            for (int x = -20; x <= 20; x++)
                tilemap.SetTile(new Vector3Int(x, -1, 0), groundTile);

            floorObject.AddComponent<TilemapCollider2D>();
            Physics2D.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator FactoryBruteFromFiveUnitsTelegraphsAndDamagesIdlePlayer()
        {
            EnemyAttackCoordinator.Reset();
            BuildBrute();
            ApplyFactoryBruteValues();
            BuildPlayerWithHook(false);
            BuildFactoryTileFloor();

            bruteObject.transform.position = new Vector2(5f, 1.2f);
            playerObject.transform.position = new Vector2(0f, .9f);
            Rigidbody2D playerBody = playerObject.GetComponent<Rigidbody2D>();
            playerBody.position = playerObject.transform.position;
            PlayerInputReader input = playerObject.GetComponent<PlayerInputReader>();
            input.SetMoveXOverride(0f);

            PlayerHealth playerHealth = playerObject.AddComponent<PlayerHealth>();
            playerHealthTuning = ScriptableObject.CreateInstance<PlayerHealthTuning>();
            playerHealthTuning.maxHealth = 5f;
            playerHealthTuning.invulnerabilitySeconds = 1f;
            playerHealthTuning.knockbackSpeed = Vector2.zero;
            playerHealthTuning.damageHitstop = 0f;
            SetField(playerHealth, "tuning", playerHealthTuning);
            SetField(brain, "player", playerHealth);
            bruteObject.GetComponent<ContactDamage>().enabled = false;

            bool sawTelegraph = false;
            brain.StateChanged += (_, next) => sawTelegraph |= next == EnemyState.Telegraph;
            Physics2D.SyncTransforms();

            yield return new WaitForFixedUpdate();
            Assert.That(playerHealth.CurrentHealth, Is.EqualTo(5f), "temas hasarı kapalı olmalı");

            float deadline = Time.time + 5f;
            while (Time.time < deadline && playerHealth.CurrentHealth >= 5f)
                yield return new WaitForFixedUpdate();

            Assert.That(sawTelegraph, Is.True, "fabrika değerleriyle Brute telegraph'a geçmeli");
            Assert.That(playerHealth.CurrentHealth, Is.LessThan(5f),
                "5 birimden yaklaşan Brute saldırısı oyuncuya hasar vermeli");
        }

        [UnityTest]
        public IEnumerator HeavyHookPullsPlayerTowardFactoryBrute()
        {
            Time.timeScale = 1f;
            BuildFactoryBruteFromPrefab();
            BuildPlayerWithHook();
            bruteObject.transform.position = new Vector2(4f, .7f);
            playerObject.transform.position = new Vector2(0f, .4f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            bruteObject.GetComponent<ContactDamage>().enabled = false;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();

            Assert.That(bruteObject.layer, Is.EqualTo(LayerMask.NameToLayer("Enemy")));
            HookPullable pullable = bruteObject.GetComponent<HookPullable>();
            Assert.That(pullable, Is.Not.Null, "prefab HookPullable taşımalı");
            Assert.That(pullable.WeightClass, Is.EqualTo(HookWeightClass.Heavy),
                "Heavy değeri gerçek Brute prefabından gelmeli");
            Assert.That(pullable.Body, Is.SameAs(bruteObject.GetComponent<Rigidbody2D>()),
                "prefab HookPullable gerçek Rigidbody'yi kullanmalı");
            Assert.That((hookTuning.pullableLayers.value & (1 << bruteObject.layer)), Is.Not.Zero,
                "Factory Enemy katmanı varsayılan ağır/hedef maskesinde olmalı");

            Vector2 start = motor.Position;
            PlayerInputReader input = playerObject.GetComponent<PlayerInputReader>();
            input.SetPointerWorldOverride(bruteObject.transform.position);
            typeof(GrappleHook).GetMethod("FireHook", Private).Invoke(hook, null);

            float deadline = Time.time + 2f;
            while (Time.time < deadline && hook.State != HookState.Pulling)
                yield return new WaitForFixedUpdate();
            Assert.That(hook.State, Is.EqualTo(HookState.Pulling), "kanca Brute collider'ına tutunmalı");
            Assert.That(hook.ActivePullable, Is.SameAs(pullable));
            yield return new WaitForFixedUpdate();
            Assert.That(motor.Position.x, Is.GreaterThan(start.x), "ağır hedef oyuncuyu kendine çekmeli");
        }

        [UnityTest]
        public IEnumerator FactoryBruteChaseStopsAtWallWithoutPushingIntoIt()
        {
            Time.timeScale = 1f;
            EnemyAttackCoordinator.Reset();
            BuildBoxFloor(0f, 20f);
            PlayerHealth playerHealth = BuildStationaryTarget(new Vector2(4f, 5f));
            BuildFactoryBruteFromPrefab();
            SetField(brain, "player", playerHealth);
            bruteObject.transform.position = new Vector2(0f, 1.2f);
            bruteObject.GetComponent<ContactDamage>().enabled = false;

            obstacleObject = new GameObject("Wall") { layer = LayerMask.NameToLayer("Ground") };
            obstacleObject.transform.position = new Vector2(1.2f, 1.2f);
            BoxCollider2D wallCollider = obstacleObject.AddComponent<BoxCollider2D>();
            wallCollider.size = new Vector2(.2f, 1.2f);
            Vector2 wallStart = obstacleObject.transform.position;
            Vector2 start = bruteObject.transform.position;
            Physics2D.SyncTransforms();

            yield return WaitForBruteToStop(start, .1f);

            Collider2D bruteCollider = bruteObject.GetComponent<Collider2D>();
            Assert.That(bruteCollider.bounds.max.x,
                Is.LessThanOrEqualTo(wallCollider.bounds.min.x + .03f), "Brute duvar collider'ına basmamalı");
            Assert.That((Vector2)obstacleObject.transform.position, Is.EqualTo(wallStart), "duvar itilmemeli");
        }

        [UnityTest]
        public IEnumerator FactoryBruteChaseStopsAtGroundGapWithoutFalling()
        {
            Time.timeScale = 1f;
            EnemyAttackCoordinator.Reset();
            BuildBoxFloor(-2f, 6f);
            farFloorObject = new GameObject("FarGround") { layer = LayerMask.NameToLayer("Ground") };
            farFloorObject.transform.position = new Vector2(5f, -.5f);
            farFloorObject.AddComponent<BoxCollider2D>().size = new Vector2(4f, 1f);
            PlayerHealth playerHealth = BuildStationaryTarget(new Vector2(4f, .9f));
            BuildFactoryBruteFromPrefab();
            SetField(brain, "player", playerHealth);
            bruteObject.transform.position = new Vector2(0f, 1.2f);
            bruteObject.GetComponent<ContactDamage>().enabled = false;
            Vector2 start = bruteObject.transform.position;
            Physics2D.SyncTransforms();

            yield return WaitForBruteToStop(start, .1f);

            Assert.That(bruteObject.GetComponent<Collider2D>().bounds.max.x,
                Is.LessThanOrEqualTo(floorObject.GetComponent<Collider2D>().bounds.max.x + .15f),
                "Brute boşluğa belirgin biçimde taşmamalı");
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
            foreach (GameObject obj in new[]
                { bruteObject, playerObject, floorObject, farFloorObject, obstacleObject, floorGridObject, hookVisual, cameraObject })
                if (obj != null) Object.DestroyImmediate(obj);
            if (groundTile != null) Object.DestroyImmediate(groundTile);
            if (ownsDefinition && definition != null) Object.Destroy(definition);
            if (hookTuning != null) Object.Destroy(hookTuning);
            if (movementTuning != null) Object.Destroy(movementTuning);
            if (playerHealthTuning != null) Object.Destroy(playerHealthTuning);
            if (respawnEvent != null) Object.Destroy(respawnEvent);
            EnemyAttackCoordinator.Reset();
            Time.timeScale = 1f;
        }
    }
}
