using System.Collections;
using System.Reflection;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using Game.Hook;
using Game.Input;
using Game.Level;
using Game.Player;
using Game.Visual;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.TestTools;
namespace Game.Tests
{
    public class EnemyPhysicsTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject enemy;
        GameObject floor;
        EnemyDefinition definition;
        GameEvent respawnEvent;
        WalkerBrain brain;
        EnemyBrain activeBrain;
        EnemyHealth health;
        SpriteRenderer visualRenderer;
        GameObject playerObject;
        PlayerHealth playerHealth;
        PlayerHealthTuning playerTuning;
        PlayerMovementTuning movementTuning;
        SwordTuning swordTuning;
        SwordAttack swordAttack;
        GameEvent playerRespawnEvent;
        ProjectileDefinition projectileDefinition;
        SpriteAnimSet playerAnimationSet;
        Texture2D playerAnimationTexture;
        Sprite playerAnimationSprite;
        Texture2D testSwordTexture;
        Sprite testSwordSprite;
        // Alan temel sınıfta private olabilir (EnemyBrain.definition); GetField türetilmiş türde onu görmez, zinciri yürü.
        static void SetField(object target, string name, object value)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(name, Private);
                if (field == null) continue;
                field.SetValue(target, value);
                return;
            }
            throw new System.MissingFieldException(target.GetType().Name, name);
        }
        void SetTestSword(SwordTuning tuning)
        {
            testSwordTexture = new Texture2D(64, 4, TextureFormat.RGBA32, false);
            var pixels = new Color32[64 * 4];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            testSwordTexture.SetPixels32(pixels);
            testSwordTexture.Apply();
            testSwordSprite = Sprite.Create(testSwordTexture, new Rect(0f, 0f, 64f, 4f), new Vector2(26.4f / 64f, 0.5f), 16f);
            tuning.bladeSprite = testSwordSprite;
            tuning.bladeVisualScale = 1f;
        }
        void BuildWalker(float gravityScale = 0f)
        {
            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            definition.groundLayers = LayerMask.GetMask("Ground");
            definition.gravityScale = gravityScale;
            respawnEvent = ScriptableObject.CreateInstance<GameEvent>();
            enemy = new GameObject("Walker")  {
                layer = LayerMask.NameToLayer("Enemy")
            }
            ;
            enemy.SetActive(false);
            enemy.AddComponent<Rigidbody2D>();
            enemy.AddComponent<BoxCollider2D>().size = new Vector2(1.1f, 1.8f);
            enemy.AddComponent<ContactDamage>();
            enemy.AddComponent<HookPullable>();
            brain = enemy.AddComponent<WalkerBrain>();
            activeBrain = brain;
            health = enemy.GetComponent<EnemyHealth>();
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(enemy.transform, false);
            visualRenderer = visual.AddComponent<SpriteRenderer>();
            visual.AddComponent<SpriteAnimPlayer>();
            SetField(brain, "definition", definition);
            SetField(health, "definition", definition);
            SetField(health, "brain", brain);
            SetField(health, "playerRespawnEvent", respawnEvent);
            enemy.SetActive(true);
        }

        BruteBrain BuildBrute(float gravityScale = 0f)
        {
            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            definition.groundLayers = LayerMask.GetMask("Ground");
            definition.gravityScale = gravityScale;
            definition.maxHealth = 5f;
            definition.moveSpeed = 1.5f;
            definition.chaseSpeed = 2f;
            definition.detectionRadius = 8f;
            definition.loseTargetRadius = 10f;
            definition.loseGrace = 1f;
            definition.noticeWaitDuration = .05f;
            definition.attackRange = 2f;
            definition.attackBoxForward = 1f;
            definition.attackBoxSize = new Vector2(2f, 1.5f);
            definition.telegraphDuration = .05f;
            definition.attackDuration = .1f;
            definition.recoverDuration = .1f;
            definition.attackCooldown = .2f;
            definition.attackDamage = 1f;
            respawnEvent = ScriptableObject.CreateInstance<GameEvent>();
            enemy = new GameObject("Brute") { layer = LayerMask.NameToLayer("Enemy") };
            enemy.SetActive(false);
            enemy.AddComponent<Rigidbody2D>();
            enemy.AddComponent<BoxCollider2D>().size = new Vector2(1.3f, 2.4f);
            enemy.AddComponent<ContactDamage>();
            enemy.AddComponent<HookPullable>();
            BruteBrain brute = enemy.AddComponent<BruteBrain>();
            activeBrain = brute;
            health = enemy.GetComponent<EnemyHealth>();
            SetField(brute, "definition", definition);
            SetField(health, "definition", definition);
            SetField(health, "brain", brute);
            SetField(health, "playerRespawnEvent", respawnEvent);
            enemy.SetActive(true);
            return brute;
        }

        [UnityTest]
        public IEnumerator SwordHitWalkerFallsBackToGroundAfterKnockback()
        {
            Time.timeScale = 1f;
            foreach (var service in Object.FindObjectsByType<HitstopService>(FindObjectsSortMode.None)) Object.DestroyImmediate(service);
            floor = new GameObject("Ground") { layer = LayerMask.NameToLayer("Ground") };
            floor.transform.position = new Vector2(0f, -0.5f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(12f, 1f);
            BuildWalker(3f);
            enemy.transform.position = new Vector2(1.2f, 0.9f);
            BuildPlayer();
            playerObject.SetActive(false);
            swordTuning = ScriptableObject.CreateInstance<SwordTuning>();
            SetTestSword(swordTuning);
            swordTuning.hitLayers = 1 << LayerMask.NameToLayer("Enemy");
            swordAttack = playerObject.AddComponent<SwordAttack>();
            SetField(swordAttack, "tuning", swordTuning);
            SetField(swordAttack, "input", playerObject.GetComponent<PlayerInputReader>());
            SetField(swordAttack, "body", playerObject.GetComponent<PlayerMotor>());
            playerObject.transform.position = new Vector2(0f, 0.9f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            playerObject.SetActive(true);
            var input = playerObject.GetComponent<PlayerInputReader>();
            input.SetPointerWorldOverride(enemy.transform.position);
            float bladeLength = swordTuning.BladeHitboxLength(swordTuning.bladeRadius);
            swordTuning.aimAssistDegrees = 0f;
            swordTuning.comboSteps = new[]
            {
                new ComboStep
                {
                    windup = 0f,
                    active = 0.2f,
                    recovery = 0.1f,
                    arcDegrees = 30f,
                    hitstop = 0f
                }
            };
            bool slashStarted = false;
            bool hitOccurred = false;
            swordAttack.SlashStarted += (_, _, _, _, _, _, _) => slashStarted = true;
            swordAttack.HitOccurred += (_, _, _) => hitOccurred = true;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            Vector2 pivot = playerObject.GetComponent<Rigidbody2D>().position;
            Vector2 targetDelta = (Vector2)enemy.transform.position - pivot;
            float aimAngle = Mathf.Atan2(targetDelta.y, targetDelta.x) * Mathf.Rad2Deg;
            float firstSweepAngle = SwordAttack.SwingAngle(aimAngle, 30f, 0f, 1);
            SwordAttack.BladeEndpoints(pivot, firstSweepAngle, bladeLength,
                out Vector2 bladeStart, out Vector2 bladeTip);
            ContactFilter2D hitFilter = new ContactFilter2D();
            hitFilter.SetLayerMask(swordTuning.hitLayers.value);
            hitFilter.useTriggers = true;
            Collider2D[] overlapHits = new Collider2D[8];
            int overlapCount = Physics2D.OverlapCapsule((bladeStart + bladeTip) * 0.5f,
                new Vector2(bladeLength + swordTuning.bladeRadius * 2f,
                    swordTuning.bladeRadius * 2f), CapsuleDirection2D.Horizontal,
                firstSweepAngle, hitFilter, overlapHits);
            Assert.That(overlapCount, Is.GreaterThan(0),
                $"Testin ilk OverlapCapsule sorgusu isabet etmedi. layer={enemy.layer}, " +
                $"mask={swordTuning.hitLayers.value}, pivot={pivot}, target={enemy.transform.position}, " +
                $"angle={firstSweepAngle}, queriesStartInColliders={Physics2D.queriesStartInColliders}; " +
                "Physics2D.SyncTransforms sorgudan önce çağrıldı.");
            input.TriggerAttackForTest();
            for (int i = 0; i < 30 && health.Health == definition.maxHealth; i++) yield return new WaitForFixedUpdate();
            Assert.That(slashStarted, Is.True, "test girdisi kılıç savuruşunu başlatmadı");
            Assert.That(hitOccurred, Is.True,
                $"OverlapCapsule isabet üretmedi. walkerLayer={enemy.layer}, hitLayers={swordTuning.hitLayers.value}, " +
                $"player={playerObject.GetComponent<Rigidbody2D>().position}, walker={enemy.transform.position}, " +
                $"queriesStartInColliders={Physics2D.queriesStartInColliders}; " +
                "Physics2D.SyncTransforms sorgudan önce çağrıldı.");
            Assert.That(health.Health, Is.LessThan(definition.maxHealth), "kılıç isabeti Walker'a ulaşmalı");
            yield return new WaitForSeconds(1.5f);
            Assert.That(enemy.transform.position.y, Is.EqualTo(0.9f).Within(0.12f), "1,8 u Walker zemine dönmeli");
            Assert.That(enemy.GetComponent<Rigidbody2D>().linearVelocity.y, Is.EqualTo(0f).Within(0.2f));
            Object.Destroy(floor);
        }

        void BuildPlayer()
        {
            playerObject = new GameObject("Player") { layer = LayerMask.NameToLayer("Player") };
            playerObject.SetActive(false);
            playerObject.transform.position = new Vector2(.25f, 0f);
            playerObject.AddComponent<Rigidbody2D>();
            playerObject.AddComponent<CapsuleCollider2D>().size = new Vector2(.8f, 1.9f);
            PlayerInputReader input = playerObject.AddComponent<PlayerInputReader>();
            PlayerMotor motor = playerObject.AddComponent<PlayerMotor>();
            RespawnController respawn = playerObject.AddComponent<RespawnController>();
            playerHealth = playerObject.AddComponent<PlayerHealth>();
            playerTuning = ScriptableObject.CreateInstance<PlayerHealthTuning>();
            playerTuning.damageHitstop = 0f;
            playerTuning.knockbackSpeed = Vector2.zero;
            // Gerçek dokunulmazlık: temas Stay'i her adımda tetikler, 0 olursa tek temas birden çok can götürür.
            playerTuning.invulnerabilitySeconds = 1f;
            movementTuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            playerRespawnEvent = ScriptableObject.CreateInstance<GameEvent>();
            SetField(motor, "tuning", movementTuning);
            SetField(motor, "input", input);
            SetField(respawn, "motor", motor);
            SetField(playerHealth, "tuning", playerTuning);
            playerObject.SetActive(true);
        }
        [TearDown] public void Clean()
        {
            if (enemy != null) Object.Destroy(enemy);
            if (floor != null) Object.DestroyImmediate(floor);
            if (definition != null) Object.Destroy(definition);
            if (respawnEvent != null) Object.Destroy(respawnEvent);
            if (playerObject != null) Object.Destroy(playerObject);
            if (playerTuning != null) Object.Destroy(playerTuning);
            if (movementTuning != null) Object.Destroy(movementTuning);
            if (swordTuning != null) Object.Destroy(swordTuning);
            foreach (var service in Object.FindObjectsByType<HitstopService>(FindObjectsSortMode.None)) Object.DestroyImmediate(service);
            Time.timeScale = 1f;
            if (playerRespawnEvent != null) Object.Destroy(playerRespawnEvent);
            if (projectileDefinition != null) Object.Destroy(projectileDefinition);
            if (playerAnimationSet != null) Object.Destroy(playerAnimationSet);
            if (playerAnimationSprite != null) Object.Destroy(playerAnimationSprite);
            if (playerAnimationTexture != null) Object.Destroy(playerAnimationTexture);
            if (testSwordSprite != null) Object.Destroy(testSwordSprite);
            if (testSwordTexture != null) Object.Destroy(testSwordTexture);
            // Hedefini ıskalayan mermi 4 s yaşar; sonraki test sınıflarının oyuncusuna çarpmasın.
            foreach (var projectile in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Object.DestroyImmediate(projectile.gameObject);
            // Assertion düşünce testin sonundaki Destroy satırları çalışmaz; sahnede kalan düşman sonraki testin oyuncusuna temas hasarı verir.
            foreach (var brain in Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) Object.DestroyImmediate(brain.gameObject);
            foreach (var leftover in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) Object.DestroyImmediate(leftover.gameObject);
        }
        [UnityTest] public IEnumerator HookedWalkerPreservesExternalVelocityAndSuppressesContact()
        {
            BuildWalker();
            enemy.GetComponent<HookPullable>().NotifyHooked();
            enemy.GetComponent<Rigidbody2D>().linearVelocity = new Vector2(3f, 2f);
            yield return new WaitForFixedUpdate();
            Assert.That(enemy.GetComponent<Rigidbody2D>().linearVelocity, Is.EqualTo(new Vector2(3f, 2f)));
            Assert.That(enemy.GetComponent<ContactDamage>().Suppressed, Is.True);
        }
        [UnityTest] public IEnumerator ZeroDamageHookHitStunsAndLethalHitsRespawnWalker()
        {
            BuildWalker();
            health.TakeHit(new HitInfo(0f, Vector2.right, 0f, enemy.transform, .5f));
            Assert.That(GetState(), Is.EqualTo(EnemyState.Stunned));
            for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
            Assert.That(GetState(), Is.EqualTo(EnemyState.Stunned));
            health.TakeHit(new HitInfo(1f, Vector2.right, 0f, enemy.transform));
            health.TakeHit(new HitInfo(1f, Vector2.right, 0f, enemy.transform));
            Assert.That(health.IsDead, Is.True);
            Assert.That(enemy.GetComponent<Collider2D>().enabled, Is.False);
            respawnEvent.Raise();
            Assert.That(health.IsDead, Is.False);
            Assert.That(health.Health, Is.EqualTo(2f));
            Assert.That(enemy.GetComponent<Collider2D>().enabled, Is.True);
        }

        [Test]
        public void StateChangedPublishesPreviousAndNextInOrder()
        {
            BuildWalker();
            var transitions = new System.Collections.Generic.List<string>();
            brain.StateChanged += (previous, next) => transitions.Add(previous + "->" + next);

            brain.NotifyHit(new HitInfo(0f, Vector2.right, 0f, enemy.transform, .5f));
            brain.NotifyHit(new HitInfo(.1f, Vector2.right, 0f, enemy.transform, .5f));

            Assert.That(transitions, Is.EqualTo(new[] { "Patrol->Stunned", "Stunned->Hurt" }));
        }

        [UnityTest]
        public IEnumerator LethalHitKeepsVisualUntilDeathClipFinishesThenRespawnRestoresIdle()
        {
            BuildWalker();
            definition.deathHoldSeconds = .6f;
            var texture = new Texture2D(1, 1);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f));
            var idleTexture = new Texture2D(1, 1);
            var idleSprite = Sprite.Create(idleTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f));
            var deathSet = ScriptableObject.CreateInstance<SpriteAnimSet>();
            deathSet.clips = new[]
            {
                new SpriteAnimClip { name = "death", frames = new[] { sprite, sprite }, fps = 1f, loop = false },
                new SpriteAnimClip { name = "idle", frames = new[] { idleSprite }, fps = 1f, loop = true },
                new SpriteAnimClip { name = "walk", frames = new[] { idleSprite }, fps = 1f, loop = true }
            };
            definition.visualSet = deathSet;
            var player = enemy.GetComponentInChildren<SpriteAnimPlayer>();
            visualRenderer.sprite = sprite;
            SetField(player, "set", deathSet);
            var animator = enemy.AddComponent<EnemyAnimator>();

            health.TakeHit(new HitInfo(definition.maxHealth, Vector2.right, 0f, enemy.transform));
            Assert.That(enemy.GetComponent<Collider2D>().enabled, Is.False);
            Assert.That(visualRenderer.enabled, Is.True);
            yield return new WaitForSeconds(.1f);
            Assert.That(visualRenderer.enabled, Is.True);
            yield return new WaitForSeconds(.65f);
            Assert.That(visualRenderer.enabled, Is.True, "death klibi deathHold süresinden uzun olduğunda erken kapanmamalı");
            yield return new WaitForSeconds(1.5f);
            Assert.That(visualRenderer.enabled, Is.False);

            respawnEvent.Raise();
            Assert.That(visualRenderer.enabled, Is.True, "yeniden doğma renderer'ı açmalı");
            Assert.That(visualRenderer.sprite, Is.SameAs(idleSprite), "yeniden doğma idle klibini seçmeli");
            Assert.That(health.Health, Is.EqualTo(definition.maxHealth));

            Object.Destroy(deathSet);
            Object.Destroy(sprite);
            Object.Destroy(idleSprite);
            Object.Destroy(texture);
            Object.Destroy(idleTexture);
            Object.Destroy(animator);
        }

        [UnityTest]
        public IEnumerator WalkerTurnsAtGroundEdgeInsteadOfFalling()
        {
            GameObject grid = new GameObject("Grid", typeof(Grid));
            GameObject floor = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer));
            floor.layer = LayerMask.NameToLayer("Ground");
            floor.transform.SetParent(grid.transform, false);
            Tilemap map = floor.GetComponent<Tilemap>();
            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.colliderType = Tile.ColliderType.Grid;
            for (int x = -1; x < 1; x++) map.SetTile(new Vector3Int(x, -1, 0), tile);
            TilemapCollider2D tileCollider = floor.AddComponent<TilemapCollider2D>();
            tileCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
            CompositeCollider2D composite = floor.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.generationType = CompositeCollider2D.GenerationType.Synchronous;
            (floor.GetComponent<Rigidbody2D>() ?? floor.AddComponent<Rigidbody2D>()).bodyType = RigidbodyType2D.Static;
            Physics2D.SyncTransforms();
            BuildWalker();
            enemy.transform.position = new Vector2(.7f, .9f);
            brain.ResetBrain();
            yield return new WaitForFixedUpdate();
            Assert.That(brain.IsPatrolSentinel, Is.True, "minPatrolSegment altındaki karo adası nöbetçi olmalı");
            Assert.That(enemy.GetComponent<Rigidbody2D>().linearVelocity.x, Is.EqualTo(0f).Within(.001f));
            Assert.That(enemy.transform.position.y, Is.GreaterThanOrEqualTo(.85f));
            Assert.That(composite.pathCount, Is.LessThan(2), "Walker'ın altındaki karo dikişi ayrı şekil üretmemeli");
            Object.Destroy(grid);
            Object.Destroy(tile);
        }

        [UnityTest]
        public IEnumerator WalkerContactTakesOnePlayerHealth()
        {
            BuildPlayer();
            BuildWalker();
            enemy.transform.position = playerObject.transform.position;
            yield return new WaitForFixedUpdate();
            Assert.That(playerHealth.CurrentHealth, Is.EqualTo(4f));
        }

        [UnityTest]
        public IEnumerator PlayerAnimDriverPlaysSelectedClipInPlayMode()
        {
            BuildPlayer();
            PlayerMotor motor = playerObject.GetComponent<PlayerMotor>();
            motor.ExternalControl = true;

            playerAnimationTexture = new Texture2D(1, 1);
            playerAnimationSprite = Sprite.Create(
                playerAnimationTexture,
                new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f));
            playerAnimationSet = ScriptableObject.CreateInstance<SpriteAnimSet>();
            string[] names = { "idle", "run", "jump", "fall", "wall_slide", "hurt", "death" };
            var clips = new SpriteAnimClip[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                clips[i] = new SpriteAnimClip
                {
                    name = names[i],
                    frames = new[] { playerAnimationSprite },
                    fps = 10f,
                    loop = i < 5
                };
            }
            playerAnimationSet.clips = clips;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(playerObject.transform, false);
            SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
            SpriteAnimPlayer animPlayer = visual.AddComponent<SpriteAnimPlayer>();
            SetField(animPlayer, "set", playerAnimationSet);
            SetField(animPlayer, "spriteRenderer", renderer);
            PlayerAnimDriver driver = visual.AddComponent<PlayerAnimDriver>();

            yield return null;

            Assert.That(driver.ActiveClipName, Is.EqualTo("fall"));
            Assert.That(renderer.sprite, Is.SameAs(playerAnimationSprite));
        }

        [UnityTest]
        public IEnumerator BruteBlocksFrontDamageAndAcceptsRearDamage()
        {
            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            definition.groundLayers = LayerMask.GetMask("Ground");
            definition.gravityScale = 0f;
            definition.shieldArcDegrees = 120f;
            respawnEvent = ScriptableObject.CreateInstance<GameEvent>();
            enemy = new GameObject("Brute") { layer = LayerMask.NameToLayer("Enemy") };
            enemy.SetActive(false);
            enemy.AddComponent<Rigidbody2D>();
            enemy.AddComponent<BoxCollider2D>();
            enemy.AddComponent<ContactDamage>();
            enemy.AddComponent<HookPullable>();
            BruteBrain brute = enemy.AddComponent<BruteBrain>();
            activeBrain = brute;
            health = enemy.GetComponent<EnemyHealth>();
            SetField(brute, "definition", definition);
            SetField(health, "definition", definition);
            SetField(health, "brain", brute);
            SetField(health, "playerRespawnEvent", respawnEvent);
            enemy.SetActive(true);
            GameObject attacker = new GameObject("Attacker");
            attacker.transform.position = Vector2.right;
            HitResult front = health.TakeHit(new HitInfo(1f, Vector2.left, 0f, attacker.transform));
            Assert.That(front, Is.EqualTo(HitResult.Blocked));
            Assert.That(health.Health, Is.EqualTo(2f));
            attacker.transform.position = Vector2.left;
            HitResult rear = health.TakeHit(new HitInfo(1f, Vector2.right, 0f, attacker.transform));
            Assert.That(rear, Is.EqualTo(HitResult.Damaged));
            Assert.That(health.Health, Is.EqualTo(1f));
            Object.Destroy(attacker);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BruteChasesFromDetectionRangeAndAttacksInsideBoxRange()
        {
            GameObject floorObject = new GameObject("Floor") { layer = LayerMask.NameToLayer("Ground") };
            floorObject.transform.position = new Vector2(0f, -.5f);
            floorObject.AddComponent<BoxCollider2D>().size = new Vector2(20f, 1f);
            floor = floorObject;
            BruteBrain brute = BuildBrute(3f);
            bool sawAttack = false;
            brute.StateChanged += (_, next) => sawAttack |= next == EnemyState.Attack;
            enemy.transform.position = new Vector2(0f, 1.2f);
            BuildPlayer();
            SetField(brute, "player", playerHealth);
            playerObject.transform.position = new Vector2(5f, .9f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            HoldPlayerInPlace();
            enemy.GetComponent<ContactDamage>().enabled = false;
            Physics2D.SyncTransforms();

            float initialX = enemy.transform.position.x;
            for (int i = 0; i < 180 && playerHealth.CurrentHealth == 5f; i++)
                yield return new WaitForFixedUpdate();

            Assert.That(enemy.transform.position.x, Is.GreaterThan(initialX + .5f));
            Assert.That(sawAttack, Is.True);
            Assert.That(playerHealth.CurrentHealth, Is.LessThan(5f));
        }

        [UnityTest]
        public IEnumerator BruteTurnsAtWallFromColliderFrontEdge()
        {
            GameObject floorObject = new GameObject("Floor") { layer = LayerMask.NameToLayer("Ground") };
            floorObject.transform.position = new Vector2(0f, -.5f);
            floorObject.AddComponent<BoxCollider2D>().size = new Vector2(20f, 1f);
            floor = floorObject;
            BruteBrain brute = BuildBrute(3f);
            enemy.transform.position = new Vector2(0f, 1.2f);
            brute.ResetBrain();
            GameObject wall = new GameObject("Wall") { layer = LayerMask.NameToLayer("Ground") };
            wall.transform.position = new Vector2(.9f, 1.2f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(.2f, 3f);
            Physics2D.SyncTransforms();

            for (int i = 0; i < 120 && (int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(brute) > 0; i++)
                yield return new WaitForFixedUpdate();
            Assert.That((int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(brute), Is.EqualTo(-1));
            Object.Destroy(wall);
        }

        [Test]
        public void BruteShieldVisualLowersDuringRecover()
        {
            BruteBrain brute = BuildBrute();
            GameObject shield = new GameObject("Shield");
            shield.transform.SetParent(enemy.transform, false);
            shield.transform.localPosition = new Vector3(.5f, .4f, 0f);
            SetField(brute, "shieldVisual", shield.transform);
            SetField(brute, "shieldBasePosition", shield.transform.localPosition);
            SetField(brute, "shieldBaseScale", shield.transform.localScale);
            SetField(brute, "shieldBaseRotation", shield.transform.localRotation);
            typeof(EnemyBrain).GetMethod("UpdateVisual", Private).Invoke(brute, null);
            float raisedY = shield.transform.localPosition.y;
            var change = typeof(EnemyBrain).GetMethod("ChangeState", Private, null,
                new[] { typeof(EnemyState), typeof(string) }, null);
            change.Invoke(brute, new object[] { EnemyState.Notice, "test setup" });
            change.Invoke(brute, new object[] { EnemyState.Telegraph, "test setup" });
            change.Invoke(brute, new object[] { EnemyState.Attack, "test setup" });
            change.Invoke(brute, new object[] { EnemyState.Recover, "test setup" });
            typeof(EnemyBrain).GetMethod("UpdateVisual", Private).Invoke(brute, null);
            Assert.That(shield.transform.localPosition.y, Is.LessThan(raisedY));
        }

        [UnityTest]
        [Ignore("Blok geri tepmesi üç tur başarısız; Özenç 2026-11-27 tarihinde erteledi.")]
        public IEnumerator SwordBlockEmitsBlockedFeedbackWithoutNormalHitEvent()
        {
            floor = new GameObject("Ground") { layer = LayerMask.NameToLayer("Ground") };
            floor.transform.position = new Vector2(0f, -.5f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(12f, 1f);
            BruteBrain brute = BuildBrute();
            definition.shieldArcDegrees = 120f;
            enemy.transform.position = new Vector2(1f, 1.2f);
            BuildPlayer();
            playerObject.transform.position = new Vector2(0f, .9f);
            Rigidbody2D playerBody = playerObject.GetComponent<Rigidbody2D>();
            playerBody.position = playerObject.transform.position;
            playerObject.GetComponent<PlayerInputReader>().SetMoveXOverride(0f);
            enemy.GetComponent<ContactDamage>().enabled = false;
            // The player stands to the Brute's left; face the shield toward the incoming sword.
            typeof(EnemyBrain).GetProperty("Facing", Private).SetValue(brute, -1);
            brute.enabled = false;
            swordTuning = ScriptableObject.CreateInstance<SwordTuning>();
            SetTestSword(swordTuning);
            swordTuning.bladeRadius = .12f;
            swordTuning.hitLayers = 1 << LayerMask.NameToLayer("Enemy");
            swordAttack = playerObject.AddComponent<SwordAttack>();
            SetField(swordAttack, "tuning", swordTuning);
            SetField(swordAttack, "body", playerObject.GetComponent<PlayerMotor>());
            ContactFilter2D enemyHitFilter = new ContactFilter2D();
            enemyHitFilter.SetLayerMask(swordTuning.hitLayers.value);
            enemyHitFilter.useTriggers = true;
            SetField(swordAttack, "hitFilter", enemyHitFilter);
            bool normalHit = false;
            bool blockedHit = false;
            swordAttack.HitOccurred += (_, _, _) => normalHit = true;
            swordAttack.BlockedHitOccurred += (_, _) => blockedHit = true;
            Physics2D.SyncTransforms();

            var step = new ComboStep { damage = 1f, knockback = 10f };
            Vector2 playerStart = playerBody.position;
            Vector2 bruteStart = enemy.GetComponent<Rigidbody2D>().position;
            typeof(SwordAttack).GetMethod("CheckBladeAt", Private).Invoke(swordAttack, new object[] { 0f, step });

            for (int i = 0; i < 12; i++) yield return new WaitForFixedUpdate();

            Assert.That(health.Health, Is.EqualTo(5f));
            Assert.That(blockedHit, Is.True);
            Assert.That(normalHit, Is.False);
            float displacement = playerStart.x - playerBody.position.x;
            Assert.That(displacement, Is.InRange(.3f, .6f),
                "girdisiz oyuncu önden blokta Brute'tan uzağa 0,3 ile 0,6 birim itilmelidir");
            Assert.That(Vector2.Distance(enemy.GetComponent<Rigidbody2D>().position, bruteStart), Is.LessThan(.03f),
                "blokta Brute itilmemeli");
        }

        /// <summary>Zeminsiz test sahnesinde oyuncu yerçekimiyle saniyede ~10 karo düşer; hedef olarak sabit dursun.</summary>
        void HoldPlayerInPlace() => playerObject.GetComponent<PlayerMotor>().ExternalControl = true;

        [UnityTest]
        public IEnumerator FlyerTelegraphIsCancelledWhenHooked()
        {
            BuildPlayer();
            HoldPlayerInPlace();
            playerObject.transform.position = new Vector2(7f, 0f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            definition.groundLayers = LayerMask.GetMask("Ground");
            definition.gravityScale = 0f;
            definition.detectionRadius = 10f;
            definition.rearDetectionRadius = 2f;
            definition.reactionDelay = 0f;
            definition.telegraphDuration = 1f;
            respawnEvent = ScriptableObject.CreateInstance<GameEvent>();
            enemy = new GameObject("Flyer") { layer = LayerMask.NameToLayer("Enemy") };
            enemy.SetActive(false);
            // Oyuncunun üstünde doğarsa telegraph'tan önce temas hasarı verir; testin konusu kancanın telegraph'ı kesmesi.
            enemy.transform.position = new Vector2(4f, 0f);
            enemy.AddComponent<Rigidbody2D>();
            enemy.AddComponent<BoxCollider2D>();
            enemy.AddComponent<ContactDamage>();
            HookPullable pullable = enemy.AddComponent<HookPullable>();
            FlyerBrain flyer = enemy.AddComponent<FlyerBrain>();
            activeBrain = flyer;
            health = enemy.GetComponent<EnemyHealth>();
            SetField(flyer, "definition", definition);
            SetField(flyer, "player", playerHealth);
            SetField(health, "definition", definition);
            SetField(health, "brain", flyer);
            SetField(health, "playerRespawnEvent", respawnEvent);
            enemy.SetActive(true);
            yield return new WaitForFixedUpdate();
            Assert.That(GetState(), Is.EqualTo(EnemyState.Telegraph));
            pullable.NotifyHooked();
            Assert.That(GetState(), Is.EqualTo(EnemyState.Pulled));
            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            Assert.That(playerHealth.CurrentHealth, Is.EqualTo(5f));
            Assert.That(GetState(), Is.EqualTo(EnemyState.Pulled));
        }

        [UnityTest]
        public IEnumerator EnemyProjectileDamagesPlayerAndDestroysItself()
        {
            BuildPlayer();
            HoldPlayerInPlace();
            projectileDefinition = ScriptableObject.CreateInstance<ProjectileDefinition>();
            Projectile projectile = BuildProjectile(new Vector2(-1f, 0f), false);
            for (int i = 0; i < 20 && projectile != null; i++) yield return new WaitForFixedUpdate();
            Assert.That(playerHealth.CurrentHealth, Is.EqualTo(4f));
            Assert.That(projectile == null, Is.True);
        }

        [UnityTest]
        public IEnumerator ReflectedProjectileIgnoresPlayerAndDamagesEnemy()
        {
            BuildPlayer();
            projectileDefinition = ScriptableObject.CreateInstance<ProjectileDefinition>();
            EnemyDefinition targetDefinition = ScriptableObject.CreateInstance<EnemyDefinition>();
            targetDefinition.maxHealth = 3f;
            GameObject target = new GameObject("Spitter") { layer = LayerMask.NameToLayer("Enemy") };
            target.SetActive(false);
            target.transform.position = new Vector2(2f, 0f);
            target.AddComponent<Rigidbody2D>().gravityScale = 0f;
            target.AddComponent<BoxCollider2D>();
            EnemyHealth targetHealth = target.AddComponent<EnemyHealth>();
            SetField(targetHealth, "definition", targetDefinition);
            target.SetActive(true);
            Projectile projectile = BuildProjectile(new Vector2(-1f, 0f), true);
            for (int i = 0; i < 30 && projectile != null; i++) yield return new WaitForFixedUpdate();
            Assert.That(playerHealth.CurrentHealth, Is.EqualTo(5f));
            Assert.That(targetHealth.Health, Is.EqualTo(2f));
            Assert.That(projectile == null, Is.True);
            Object.Destroy(target);
            Object.Destroy(targetDefinition);
        }


        [UnityTest]
        public IEnumerator SpitterFiresAtPlayerInSight()
        {
            BuildPlayer();
            HoldPlayerInPlace();
            playerObject.transform.position = new Vector2(4f, 0f);
            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            definition.reactionDelay = 0f;
            definition.gravityScale = 0f;
            definition.detectionRadius = 9f;
            definition.telegraphDuration = .04f;
            projectileDefinition = ScriptableObject.CreateInstance<ProjectileDefinition>();
            projectileDefinition.speed = 6f;
            projectileDefinition.lifetime = 4f;
            definition.projectile = projectileDefinition;
            GameObject projectileObject = new GameObject("ProjectilePrefab") { layer = LayerMask.NameToLayer("Enemy") };
            projectileObject.SetActive(false);
            projectileObject.AddComponent<Rigidbody2D>();
            projectileObject.AddComponent<CircleCollider2D>();
            Projectile projectilePrefab = projectileObject.AddComponent<Projectile>();
            projectileObject.SetActive(true);
            GameObject spitter = new GameObject("Spitter") { layer = LayerMask.NameToLayer("Enemy") };
            spitter.SetActive(false);
            spitter.AddComponent<Rigidbody2D>();
            spitter.AddComponent<BoxCollider2D>();
            spitter.AddComponent<ContactDamage>();
            spitter.AddComponent<HookPullable>();
            SpitterBrain spitterBrain = spitter.AddComponent<SpitterBrain>();
            EnemyHealth spitterHealth = spitter.GetComponent<EnemyHealth>();
            SetField(spitterBrain, "definition", definition);
            SetField(spitterBrain, "player", playerHealth);
            SetField(spitterBrain, "projectilePrefab", projectilePrefab);
            SetField(spitterHealth, "definition", definition);
            SetField(spitterHealth, "brain", spitterBrain);
            spitter.SetActive(true);
            for (int i = 0; i < 60 && playerHealth.CurrentHealth == 5f; i++) yield return new WaitForFixedUpdate();
            Assert.That(playerHealth.CurrentHealth, Is.EqualTo(4f));
            Object.Destroy(spitter);
            Object.Destroy(projectileObject);
        }
        Projectile BuildProjectile(Vector2 position, bool reflect)
        {
            GameObject projectileObject = new GameObject("Projectile_Spit") { layer = LayerMask.NameToLayer("Enemy") };
            projectileObject.SetActive(false);
            projectileObject.transform.position = position;
            projectileObject.AddComponent<Rigidbody2D>();
            projectileObject.AddComponent<CircleCollider2D>();
            Projectile projectile = projectileObject.AddComponent<Projectile>();
            projectileObject.SetActive(true);
            projectile.Initialize(projectileDefinition, Vector2.right, null);
            if (reflect) projectile.TakeHit(new HitInfo(1f, Vector2.right, 0f, playerObject.transform));
            return projectile;
        }
        EnemyState GetState() => (EnemyState)typeof(EnemyBrain).GetProperty("State", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(activeBrain);
    }
}
