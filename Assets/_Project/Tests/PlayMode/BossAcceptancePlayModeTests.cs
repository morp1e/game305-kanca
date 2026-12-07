using System.Collections;
using System.Reflection;
using Game.Boss;
using Game.Combat;
using Game.Hook;
using Game.Input;
using Game.Player;
using Game.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class BossAcceptancePlayModeTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        readonly System.Collections.Generic.List<GameObject> objects = new System.Collections.Generic.List<GameObject>();
        readonly System.Collections.Generic.List<Object> assets = new System.Collections.Generic.List<Object>();

        static void Set(object target, string name, object value)
        {
            for (System.Type type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, Private | BindingFlags.DeclaredOnly);
                if (field == null) continue;
                field.SetValue(target, value);
                return;
            }
            Assert.Fail("Alan bulunamadı: " + name);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in objects) if (item != null) Object.DestroyImmediate(item);
            foreach (var asset in assets) if (asset != null) Object.DestroyImmediate(asset);
            objects.Clear();
            assets.Clear();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator GroundSlamSpawnsTwoWavesAndBothStopAtGroundWalls()
        {
            var wallLeft = GroundBox("WallLeft", new Vector2(-2.8f, .6f), new Vector2(.4f, 2f));
            var wallRight = GroundBox("WallRight", new Vector2(2.8f, .6f), new Vector2(.4f, 2f));
            GameObject wavePrefab = WavePrefab();
            BossBrain brain = MakeBoss(new Vector2(0f, 1.5f), new Vector2(2f, 3f), out _, out _);
            var attack = ScriptableObject.CreateInstance<BossAttack>();
            assets.Add(attack);
            attack.movement = BossMoveType.Slam;
            attack.spawnPrefab = wavePrefab;
            attack.spawnSpeed = 8f;
            attack.spawnDamage = 1f;
            attack.spawnLifetime = 2.1f;
            Invoke(brain, "SpawnAttackObject", attack);
            Object.DestroyImmediate(wavePrefab);
            objects.Remove(wavePrefab);

            var waves = Object.FindObjectsByType<BossProjectile>(FindObjectsSortMode.None);
            Assert.That(waves.Length, Is.EqualTo(2), "Yere Vuruş iki ayrı dalga üretmeli");
            Assert.That(waves[0].transform.position.x * waves[1].transform.position.x, Is.LessThan(0f));
            Assert.That(waves[0].GetComponent<BoxCollider2D>().size, Is.EqualTo(new Vector2(1.1f, .8f)));

            float deadline = Time.time + 1f;
            while (Object.FindObjectsByType<BossProjectile>(FindObjectsSortMode.None).Length > 0 && Time.time < deadline)
                yield return new WaitForFixedUpdate();
            Assert.That(Object.FindObjectsByType<BossProjectile>(FindObjectsSortMode.None).Length, Is.Zero,
                "iki dalga da Ground duvarında sönmeli");
            Assert.That(wallLeft != null && wallRight != null, Is.True);
            yield return null;
            Assert.That(Object.FindObjectsByType<BossProjectile>(FindObjectsSortMode.None).Length, Is.Zero,
                "duvar teması dalgayı geri sektirmemeli");
        }

        [UnityTest]
        public IEnumerator WaveExpiresAtLifetimeAndHitsGroundPlayerAtMostOnceButClearsJumpingPlayer()
        {
            GameObject prefab = WavePrefab();
            var grounded = MakeDamageablePlayer(new Vector2(0f, .8f));
            var hitWave = Object.Instantiate(prefab, new Vector2(-2f, .5f), Quaternion.identity);
            hitWave.GetComponent<BossProjectile>().Initialize(Vector2.right, 8f, 1f, 2.1f);
            Object.DestroyImmediate(prefab); objects.Remove(prefab);
            float hitDeadline = Time.time + 1f;
            while (grounded.GetComponent<BossTestDamageable>().HitCount == 0 && Time.time < hitDeadline)
                yield return new WaitForFixedUpdate();
            Assert.That(grounded.GetComponent<BossTestDamageable>().HitCount, Is.EqualTo(1));
            for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
            Assert.That(grounded.GetComponent<BossTestDamageable>().HitCount, Is.EqualTo(1), "aynı dalga oyuncuya birden fazla vurmamalı");
            Object.DestroyImmediate(grounded); objects.Remove(grounded);

            prefab = WavePrefab();
            var jumping = MakeDamageablePlayer(new Vector2(0f, 2f));
            var jumpWave = Object.Instantiate(prefab, new Vector2(-2f, .5f), Quaternion.identity);
            jumpWave.GetComponent<BossProjectile>().Initialize(Vector2.right, 8f, 1f, 2.1f);
            Object.DestroyImmediate(prefab); objects.Remove(prefab);
            float jumpDeadline = Time.time + 1f;
            while (jumpWave != null && Time.time < jumpDeadline) yield return new WaitForFixedUpdate();
            Assert.That(jumping.GetComponent<BossTestDamageable>().HitCount, Is.Zero,
                "dalga hitbox'ının üstündeki oyuncu hasar almamalı");
            Object.DestroyImmediate(jumpWave); objects.Remove(jumpWave);
            Object.DestroyImmediate(jumping); objects.Remove(jumping);

            prefab = WavePrefab();
            var timedWave = Object.Instantiate(prefab, new Vector2(20f, 5f), Quaternion.identity);
            timedWave.GetComponent<BossProjectile>().Initialize(Vector2.zero, 0f, 1f, 2.1f);
            Object.DestroyImmediate(prefab); objects.Remove(prefab);
            float expiryTime = Time.time + 2.4f;
            while (timedWave != null && Time.time < expiryTime) yield return new WaitForFixedUpdate();
            Assert.That(timedWave == null, Is.True, "dalga 2,1 saniye ömründe yok olmalı");
        }

        [UnityTest]
        public IEnumerator HeavyBossClosesEuclideanAttackRangeBeforeSelectingAttack()
        {
            var phase = NewAsset<BossPhase>();
            phase.hasShield = false;
            phase.chaseSpeed = 2f;
            var attack = NewAsset<BossAttack>();
            attack.id = "range_probe";
            attack.telegraph = .5f;
            attack.active = .1f;
            attack.recovery = .5f;
            attack.hitboxes = System.Array.Empty<BossHitbox>();
            phase.attacks = new[] { new BossAttackEntry { attack = attack, weight = 1f, maxRange = 10f } };
            var definition = NewAsset<BossDefinition>();
            definition.phases = new[] { phase };
            definition.behaviorPolicy = BossBehaviorPolicy.PatrolNoticeChase;
            definition.introDuration = 0f;
            definition.noticeDuration = 0f;
            definition.noticeRange = 8f;
            definition.attackSelectRange = 2.8f;

            var boss = MakeBoss(Vector2.zero, new Vector2(1f, 2f), out Rigidbody2D body, out _);
            Set(boss, "definition", definition);
            Set(boss, "body", body);
            var target = NewObject("ElevatedTarget");
            target.transform.position = new Vector2(2.75f, .6f);
            Set(boss, "player", target.transform);
            boss.ResetFight();
            boss.BeginFight();

            float deadline = Time.time + 2f;
            while (boss.State != BossState.Telegraph && Time.time < deadline)
                yield return new WaitForFixedUpdate();
            Assert.That(boss.State, Is.EqualTo(BossState.Telegraph),
                "yatay fark menzil içinde olsa da yükseltili hedefe yaklaşmayı sürdürmeli");
            Assert.That(body.position.x, Is.GreaterThan(.02f), "boss yerinde takılmamalı");
            Assert.That(Vector2.Distance(body.position, target.transform.position), Is.LessThanOrEqualTo(2.8f + .02f));
        }

        [UnityTest]
        public IEnumerator PhaseTwoSelectsShieldChargeStopsAtWallAndStartsRecover()
        {
            var wall = GroundBox("ChargeWall", new Vector2(2.2f, 1f), new Vector2(.4f, 4f));
            var phaseOne = NewAsset<BossPhase>();
            var phaseTwo = NewAsset<BossPhase>();
            var charge = NewAsset<BossAttack>();
            charge.id = "heavy_shield_charge";
            charge.movement = BossMoveType.Charge;
            charge.moveSpeed = 8f;
            charge.telegraph = .05f;
            charge.active = .5f;
            charge.recovery = .6f;
            phaseTwo.minTelegraph = .65f;
            phaseTwo.idleMin = 0f;
            phaseTwo.idleMax = 0f;
            phaseTwo.attacks = new[] { new BossAttackEntry { attack = charge, weight = 1f, minRange = 0f, maxRange = 20f } };
            var definition = NewAsset<BossDefinition>();
            definition.phases = new[] { phaseOne, phaseTwo };
            definition.maxHealth = 24f;
            definition.introDuration = 0f;
            definition.attackSelectRange = 2f;
            definition.shieldPolicy = BossShieldPolicy.AttachedGuard;
            var boss = MakeBoss(Vector2.zero, new Vector2(1f, 2f), out Rigidbody2D body, out _);
            Set(boss, "definition", definition);
            Set(boss, "body", body);
            Set(boss, "bodyCollider", boss.GetComponent<Collider2D>());
            var player = NewObject("Target"); player.transform.position = new Vector2(8f, 0f);
            Set(boss, "player", player.transform);
            boss.ResetFight();
            Set(boss, "phaseIndex", 1);
            boss.BeginFight();

            float deadline = Time.time + 3f;
            while (boss.State != BossState.Recover && Time.time < deadline) yield return null;
            Assert.That(boss.State, Is.EqualTo(BossState.Recover), "hücum duvara çarpınca Recover başlamalı");
            var chosen = (BossAttackEntry)typeof(BossBrain).GetField("chosen", Private).GetValue(boss);
            Assert.That(chosen.attack, Is.EqualTo(charge), "II. evre Kalkan Hücumu seçilebilir olmalı");
            Assert.That(body.position.x, Is.GreaterThan(0f));
            Assert.That(body.position.x, Is.LessThan(wall.transform.position.x - .5f), "boss duvardan geçmemeli");
            yield return new WaitForFixedUpdate();
            Assert.That(body.position.x, Is.LessThan(wall.transform.position.x));
        }

        [UnityTest]
        public IEnumerator HeavyHookPullsPlayerWithoutMovingOrDamagingBossOrLoweringShield()
        {
            var cameraObject = NewObject("AimCamera");
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.AddComponent<Camera>(); camera.orthographic = true;
            var hookVisual = NewObject("HookVisual");
            var player = NewObject("Player", LayerMask.NameToLayer("Player")); player.SetActive(false);
            player.transform.position = new Vector2(0f, 1f);
            player.AddComponent<Rigidbody2D>().gravityScale = 0f;
            player.AddComponent<CapsuleCollider2D>().size = new Vector2(.8f, 1.9f);
            var input = player.AddComponent<PlayerInputReader>();
            var motor = player.AddComponent<PlayerMotor>();
            var hook = player.AddComponent<GrappleHook>();
            var movement = NewAsset<PlayerMovementTuning>();
            var tuning = NewAsset<GrappleHookTuning>();
            tuning.throwSpeed = 30f; tuning.maxRange = 12f; tuning.impactFreeze = .02f; tuning.maxPullTime = 1f;
            Set(motor, "tuning", movement); Set(motor, "input", input);
            Set(hook, "tuning", tuning); Set(hook, "input", input); Set(hook, "body", motor);
            Set(hook, "hookVisual", hookVisual.transform); Set(hook, "aimCamera", camera);
            player.SetActive(true);

            var phase = NewAsset<BossPhase>(); phase.hasShield = true;
            var nextPhase = NewAsset<BossPhase>();
            var definition = NewAsset<BossDefinition>();
            definition.phases = new[] { phase, nextPhase }; definition.maxHealth = 24f;
            definition.shieldPolicy = BossShieldPolicy.AttachedGuard; definition.guardArcDegrees = 120f;
            var bossObject = NewObject("ShieldedHeavy", LayerMask.NameToLayer("Enemy")); bossObject.transform.position = new Vector2(5f, 1f);
            var bossBody = bossObject.AddComponent<Rigidbody2D>(); bossBody.bodyType = RigidbodyType2D.Kinematic;
            bossBody.gravityScale = 0f; bossObject.AddComponent<BoxCollider2D>().size = new Vector2(1f, 2f);
            var brain = bossObject.AddComponent<BossBrain>(); Set(brain, "definition", definition); Set(brain, "body", bossBody);
            var bossPullable = bossObject.AddComponent<HookPullable>();
            Set(bossPullable, "weightClass", HookWeightClass.Heavy); Set(bossPullable, "body", bossBody);
            var shieldObject = NewObject("AttachedShield", LayerMask.NameToLayer("Enemy"));
            shieldObject.transform.SetParent(bossObject.transform, false); shieldObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            shieldObject.AddComponent<BoxCollider2D>().size = new Vector2(.5f, 1.5f);
            var shield = shieldObject.AddComponent<BossShield>(); Set(shield, "boss", brain);
            Set(shield, "body", shieldObject.GetComponent<Rigidbody2D>()); Set(brain, "shield", shield);
            brain.ResetFight();
            Vector2 bossStart = bossBody.position;
            float healthStart = brain.Health;
            input.SetPointerWorldOverride(new Vector2(5f, 1f));
            typeof(GrappleHook).GetMethod("FireHook", Private).Invoke(hook, null);

            float deadline = Time.time + 3f;
            while ((hook.State != HookState.InHand || motor.Position.x < .25f) && Time.time < deadline)
                yield return new WaitForFixedUpdate();
            Assert.That(motor.Position.x, Is.GreaterThan(.25f), "Heavy hedef oyuncuyu kendine çekmeli");
            Assert.That(bossBody.position, Is.EqualTo(bossStart), "Heavy kanca boss'u hareket ettirmemeli");
            Assert.That(brain.Health, Is.EqualTo(healthStart), "kanca varışı hasar vermemeli");
            Assert.That(shield.IsAttached, Is.True);
            Assert.That(shield.IsGuarding, Is.True, "kanca kalkanı Recover durumuna sokmamalı");
        }

        [UnityTest]
        public IEnumerator PlayerRespawnResetsHealthPhaseShieldDoorsAndWaveObjects()
        {
            var phaseOne = NewAsset<BossPhase>(); phaseOne.hasShield = true; phaseOne.enterAtHealth = 12f;
            var phaseTwo = NewAsset<BossPhase>(); phaseTwo.hasShield = true; phaseTwo.enterAtHealth = 0f;
            var definition = NewAsset<BossDefinition>(); definition.maxHealth = 24f; definition.phases = new[] { phaseOne, phaseTwo };
            definition.shieldPolicy = BossShieldPolicy.AttachedGuard;
            var bossObject = NewObject("Boss", LayerMask.NameToLayer("Enemy"));
            var body = bossObject.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
            var bodyCollider = bossObject.AddComponent<BoxCollider2D>(); bodyCollider.size = new Vector2(2f, 3f);
            var brain = bossObject.AddComponent<BossBrain>(); Set(brain, "definition", definition); Set(brain, "body", body); Set(brain, "bodyCollider", bodyCollider);
            var shieldObject = NewObject("Shield", LayerMask.NameToLayer("Enemy")); shieldObject.transform.SetParent(bossObject.transform, false);
            var shieldBody = shieldObject.AddComponent<Rigidbody2D>(); shieldBody.bodyType = RigidbodyType2D.Kinematic;
            shieldObject.AddComponent<BoxCollider2D>(); var shield = shieldObject.AddComponent<BossShield>(); Set(shield, "boss", brain); Set(shield, "body", shieldBody); Set(brain, "shield", shield);
            brain.ResetFight(); brain.BeginFight();
            Set(brain, "health", 7f); Set(brain, "phaseIndex", 1);

            var arenaObject = NewObject("Arena"); arenaObject.SetActive(false);
            arenaObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var arena = arenaObject.AddComponent<BossArena>();
            var door = NewObject("Door"); door.transform.SetParent(arenaObject.transform, false); door.SetActive(false);
            var respawn = NewAsset<GameEvent>();
            Set(arena, "boss", brain); Set(arena, "definition", definition); Set(arena, "doors", new[] { door });
            Set(arena, "playerRespawn", respawn);
            arenaObject.SetActive(true);
            arena.StartFight();
            var wavePrefab = WavePrefab();
            var wave = Object.Instantiate(wavePrefab, new Vector2(50f, 50f), Quaternion.identity);
            wave.GetComponent<BossProjectile>().Initialize(Vector2.right, 0f, 1f, 10f);
            Object.DestroyImmediate(wavePrefab); objects.Remove(wavePrefab);
            Assert.That(door.activeSelf, Is.True);
            Assert.That(Object.FindObjectsByType<BossProjectile>(FindObjectsSortMode.None).Length, Is.GreaterThan(0));

            respawn.Raise();
            yield return null;
            Assert.That(brain.Health, Is.EqualTo(24f));
            Assert.That((int)typeof(BossBrain).GetField("phaseIndex", Private).GetValue(brain), Is.Zero);
            Assert.That(shield.IsAttached, Is.True);
            Assert.That(shield.IsGuarding, Is.True);
            Assert.That(door.activeSelf, Is.False);
            Assert.That(Object.FindObjectsByType<BossProjectile>(FindObjectsSortMode.None).Length, Is.Zero);
        }

        BossBrain MakeBoss(Vector2 position, Vector2 size, out Rigidbody2D body, out BoxCollider2D collider)
        {
            var root = NewObject("Boss", LayerMask.NameToLayer("Enemy")); root.transform.position = position;
            body = root.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f; collider = root.AddComponent<BoxCollider2D>(); collider.size = size;
            return root.AddComponent<BossBrain>();
        }

        GameObject WavePrefab()
        {
            var root = NewObject("Shockwave", LayerMask.NameToLayer("Enemy"));
            var body = root.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0f;
            var box = root.AddComponent<BoxCollider2D>(); box.size = new Vector2(1.1f, .8f);
            root.AddComponent<BossProjectile>();
            return root;
        }

        GameObject GroundBox(string name, Vector2 position, Vector2 size)
        {
            var go = NewObject(name, LayerMask.NameToLayer("Ground")); go.transform.position = position;
            go.AddComponent<BoxCollider2D>().size = size;
            return go;
        }

        GameObject MakeDamageablePlayer(Vector2 position)
        {
            var player = NewObject("WavePlayer", LayerMask.NameToLayer("Player")); player.transform.position = position;
            var body = player.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0f;
            player.AddComponent<BoxCollider2D>().size = new Vector2(.8f, 1.8f);
            player.AddComponent<BossTestDamageable>();
            return player;
        }

        GameObject NewObject(string name, int layer = 0)
        {
            var go = new GameObject(name) { layer = layer };
            objects.Add(go);
            return go;
        }

        T NewAsset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            assets.Add(asset);
            return asset;
        }

        static void Invoke(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Private).Invoke(target, args);
    }
}
