using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Combat;
using Game.Enemies;
using Game.Input;
using Game.Player;
using Game.Visual;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public class FlyerPlayModeTests
    {
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Flyer.prefab";
        readonly List<Object> createdObjects = new List<Object>();
        FlyerBrain flyer;
        EnemyDefinition runtimeDefinition;
        GameObject playerObject;
        PlayerHealth playerHealth;
        PlayerHealthTuning healthTuning;
        PlayerMovementTuning movementTuning;

        [UnityTest]
        public IEnumerator SentinelHoldsPositionFacingAndUsesIdleClip()
        {
            BuildPlayer(new Vector2(30f, 20f));
            flyer = SpawnFlyer(new Vector2(0f, 2f));
            runtimeDefinition.patrolRange = .01f;
            runtimeDefinition.hoverAmplitude = 1f;
            Physics2D.SyncTransforms();
            Vector2 start = flyer.transform.position;
            int facing = flyer.DebugFacing;

            yield return new WaitForSeconds(1f);

            Assert.That(flyer.CurrentState, Is.EqualTo(EnemyState.Patrol));
            Assert.That(Vector2.Distance(flyer.transform.position, start), Is.LessThan(.02f));
            Assert.That(flyer.DebugFacing, Is.EqualTo(facing));
            Assert.That(flyer.GetComponent<Rigidbody2D>().linearVelocity.sqrMagnitude, Is.LessThan(.001f));
            SpriteAnimClip idle = runtimeDefinition.visualSet.Find("idle");
            Assert.That(idle, Is.Not.Null, "Flyer factory animasyon setinde idle klibi olmalı");
            SpriteAnimPlayer player = flyer.GetComponentInChildren<SpriteAnimPlayer>();
            bool usesIdleFrame = false;
            for (int i = 0; i < idle.frames.Length; i++)
                if (idle.frames[i] != null && player.CurrentSpriteName == idle.frames[i].name) usesIdleFrame = true;
            Assert.That(usesIdleFrame, Is.True, "Duran Flyer idle klibinin karelerinden birini göstermeli");
        }

        [UnityTest]
        public IEnumerator TelegraphLocksSeenPositionAndContactDamageIsAttackOnly()
        {
            BuildPlayer(new Vector2(0f, 2f));
            flyer = SpawnFlyer(new Vector2(-2f, 2f));
            runtimeDefinition.patrolRange = 2f;
            runtimeDefinition.reactionDelay = 0f;
            runtimeDefinition.telegraphDuration = .35f;
            runtimeDefinition.attackDuration = .7f;
            runtimeDefinition.detectionRadius = 8f;
            runtimeDefinition.loseTargetRadius = 10f;
            Physics2D.SyncTransforms();
            float telegraphStartedAt = -1f;
            float attackStartedAt = -1f;
            flyer.StateChanged += (_, next) =>
            {
                if (next == EnemyState.Telegraph) telegraphStartedAt = Time.time;
                if (next == EnemyState.Attack)
                {
                    attackStartedAt = Time.time;
                    SetPlayerPosition(flyer.transform.position);
                }
            };

            yield return WaitForState(EnemyState.Telegraph, 1f);
            Assert.That(flyer.GetComponent<ContactDamage>().Suppressed, Is.True);
            Assert.That(playerHealth.CurrentHealth, Is.EqualTo(healthTuning.maxHealth));
            Vector2 seenPosition = playerObject.transform.position;
            SetPlayerPosition(new Vector2(4f, 2f));
            yield return WaitForState(EnemyState.Attack, .8f);

            Vector2 lockedTarget = (Vector2)GetField(flyer, "diveTarget");
            Assert.That(Vector2.Distance(lockedTarget, seenPosition), Is.LessThan(.001f));
            Assert.That(attackStartedAt - telegraphStartedAt, Is.GreaterThanOrEqualTo(.34f));
            Assert.That(flyer.GetComponent<ContactDamage>().Suppressed, Is.False);
            Assert.That(EnemyAttackCoordinator.ActiveCount, Is.EqualTo(1), "Flyer tek saldırı jetonu kullanmalı");
            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            Assert.That(playerHealth.CurrentHealth, Is.LessThan(healthTuning.maxHealth),
                "Flyer yalnız Attack aktif penceresinde temas hasarı vermeli");
        }

        [UnityTest]
        public IEnumerator GroundCastStopsDiveAndSearchInPlace()
        {
            BuildPlayer(new Vector2(0f, 2f));
            AddGroundBox("FlyerHomePlatform", new Vector2(-2f, .7f), new Vector2(8f, 1f));
            flyer = SpawnFlyer(new Vector2(-2f, 2f));
            runtimeDefinition.patrolRange = 2f;
            runtimeDefinition.reactionDelay = 0f;
            runtimeDefinition.telegraphDuration = .35f;
            runtimeDefinition.attackDuration = .4f;
            runtimeDefinition.recoverDuration = .2f;
            runtimeDefinition.searchDuration = .2f;
            runtimeDefinition.loseGrace = 0f;
            runtimeDefinition.detectionRadius = 8f;
            runtimeDefinition.loseTargetRadius = 10f;
            Physics2D.SyncTransforms();

            yield return WaitForState(EnemyState.Telegraph, 1f);
            GameObject wall = AddGroundBox("DiveAndSearchWall", new Vector2(-1f, 2f), new Vector2(.3f, 6f));
            yield return WaitForState(EnemyState.Recover, 1f);
            yield return WaitForState(EnemyState.Chase, 2f);
            yield return WaitForState(EnemyState.Search, 1f);
            yield return new WaitForSeconds(.3f);

            float wallLeft = wall.GetComponent<Collider2D>().bounds.min.x;
            float flyerRight = flyer.GetComponent<Collider2D>().bounds.max.x;
            Assert.That(flyerRight, Is.LessThanOrEqualTo(wallLeft + .03f), "Dalış ve Search Cast duvarın içine girmemeli");
            Vector2 blockedSearchPosition = flyer.transform.position;
            yield return new WaitForSeconds(.3f);
            Assert.That(Vector2.Distance(flyer.transform.position, blockedSearchPosition), Is.LessThan(.03f),
                "Engelli Search hedefinde Flyer yerinde süzülmeli");
        }

        [UnityTest]
        public IEnumerator RecoverReturnsToFollowAndFlyerPursuesRunningPlayer()
        {
            BuildPlayer(new Vector2(0f, 2f));
            flyer = SpawnFlyer(new Vector2(-2f, 2f));
            runtimeDefinition.patrolRange = .01f;
            runtimeDefinition.reactionDelay = 0f;
            runtimeDefinition.telegraphDuration = .1f;
            runtimeDefinition.attackDuration = .12f;
            runtimeDefinition.recoverDuration = .12f;
            runtimeDefinition.attackCooldown = 3f;
            runtimeDefinition.detectionRadius = 20f;
            runtimeDefinition.loseTargetRadius = 22f;
            runtimeDefinition.leashDistance = 30f;
            Physics2D.SyncTransforms();

            yield return WaitForState(EnemyState.Telegraph, 1f);
            yield return WaitForState(EnemyState.Recover, 1f);
            yield return WaitForState(EnemyState.Chase, 1f);
            Assert.That(flyer.TransitionHistory, Has.Some.Matches<EnemyTransitionRecord>(r =>
                r.From == EnemyState.Recover && r.To == EnemyState.Chase));
            Assert.That(flyer.TransitionHistory, Has.None.Matches<EnemyTransitionRecord>(r => r.To == EnemyState.Return));

            Vector2 beforeRun = flyer.transform.position;
            SetPlayerPosition(new Vector2(5f, 2f));
            yield return new WaitForSeconds(.8f);
            Assert.That(Vector2.Distance(flyer.transform.position, playerObject.transform.position), Is.LessThan(6f),
                "Kilitteki Flyer oyuncu koşunca peşinden ilerlemeli");
            Assert.That(flyer.transform.position.y, Is.GreaterThan(playerObject.transform.position.y),
                "Flyer takip noktasında oyuncunun üst yanına yönelmeli");
            Assert.That(Vector2.Distance(flyer.transform.position, beforeRun), Is.GreaterThan(.5f));
            Assert.That(flyer.CurrentState, Is.Not.EqualTo(EnemyState.Return));
            Assert.That(flyer.CurrentState, Is.Not.EqualTo(EnemyState.Search));
        }

        [UnityTest]
        public IEnumerator LostSightSearchesFromMemoryThenReturnsHome()
        {
            BuildPlayer(new Vector2(0f, 2f));
            flyer = SpawnFlyer(new Vector2(-2f, 2f));
            runtimeDefinition.patrolRange = .01f;
            runtimeDefinition.reactionDelay = 0f;
            runtimeDefinition.telegraphDuration = .1f;
            runtimeDefinition.attackDuration = .12f;
            runtimeDefinition.recoverDuration = .12f;
            runtimeDefinition.attackCooldown = 4f;
            runtimeDefinition.detectionRadius = 12f;
            runtimeDefinition.loseTargetRadius = 14f;
            runtimeDefinition.memoryDuration = .4f;
            runtimeDefinition.loseGrace = .4f;
            runtimeDefinition.searchDuration = .2f;
            runtimeDefinition.leashDistance = 14f;
            Physics2D.SyncTransforms();

            yield return WaitForState(EnemyState.Chase, 2f);
            GameObject wall = AddGroundBox("FlyerSightBlocker", new Vector2(-.3f, 2f), new Vector2(.35f, 5f));
            Physics2D.SyncTransforms();
            yield return WaitForState(EnemyState.Search, 1f);
            yield return WaitForState(EnemyState.Return, 1f);
            Assert.That(flyer.TransitionHistory, Has.Some.Matches<EnemyTransitionRecord>(r => r.To == EnemyState.Search && r.Reason == "Target lost"));
            Assert.That(wall != null, Is.True);
        }

        [UnityTest]
        public IEnumerator FollowCastKeepsFlyerBelowLowCeiling()
        {
            BuildPlayer(new Vector2(0f, 1.5f));
            GameObject ceiling = AddGroundBox("FlyerFollowCeiling", new Vector2(0f, 3.5f), new Vector2(12f, .3f));
            flyer = SpawnFlyer(new Vector2(-2f, 1.5f));
            runtimeDefinition.patrolRange = .01f;
            runtimeDefinition.reactionDelay = 0f;
            runtimeDefinition.telegraphDuration = 1f;
            runtimeDefinition.attackDuration = 1f;
            runtimeDefinition.recoverDuration = .1f;
            runtimeDefinition.detectionRadius = 12f;
            runtimeDefinition.loseTargetRadius = 14f;
            Physics2D.SyncTransforms();

            yield return WaitForState(EnemyState.Chase, 2f);
            for (int i = 0; i < 80; i++) yield return new WaitForFixedUpdate();
            Assert.That(flyer.GetComponent<Collider2D>().bounds.max.y,
                Is.LessThanOrEqualTo(ceiling.GetComponent<Collider2D>().bounds.min.y + .03f));
        }

        [UnityTest]
        public IEnumerator RealFlyerPrefabFollowsInsideFourteenUnitsAndReturnsPastLeash()
        {
            BuildPlayer(new Vector2(0f, 2f));
            flyer = SpawnFlyer(new Vector2(-2f, 2f));
            runtimeDefinition.patrolRange = .01f;
            runtimeDefinition.reactionDelay = 0f;
            runtimeDefinition.telegraphDuration = .1f;
            runtimeDefinition.attackDuration = .1f;
            runtimeDefinition.recoverDuration = .1f;
            runtimeDefinition.attackCooldown = 20f;
            runtimeDefinition.detectionRadius = 24f;
            runtimeDefinition.loseTargetRadius = 26f;
            runtimeDefinition.leashDistance = 14f;
            runtimeDefinition.reengageCooldown = .1f;
            Physics2D.SyncTransforms();

            yield return WaitForState(EnemyState.Telegraph, 2f);
            yield return WaitForState(EnemyState.Recover, 2f);
            yield return WaitForState(EnemyState.Chase, 2f);
            SetPlayerPosition(new Vector2(12f, 2f));
            yield return new WaitForSeconds(.5f);
            Assert.That(flyer.CurrentState, Is.EqualTo(EnemyState.Chase), "14 birimin içindeki hedef takip edilmeli");
            Assert.That(flyer.transform.position.x, Is.GreaterThan(-1f), "Gerçek prefab içeride oyuncuya yaklaşmalı");

            SetPlayerPosition(new Vector2(18f, 2f));
            yield return WaitForState(EnemyState.Return, 3f);
            Assert.That(flyer.TransitionHistory, Has.Some.Matches<EnemyTransitionRecord>(r =>
                r.To == EnemyState.Return && r.Reason == "Leash exceeded"));
            yield return new WaitForSeconds(.3f);
            Assert.That(flyer.CurrentState, Is.EqualTo(EnemyState.Return), "Cooldown dolsa da leash dışındaki oyuncu kovalama başlatmamalı");
            SetPlayerPosition(new Vector2(12f, 2f));
            yield return WaitForState(EnemyState.Chase, 1f);
        }

        [UnityTest]
        public IEnumerator RealFlyerPrefabUsesCastWhileFollowingInNarrowCorridor()
        {
            BuildPlayer(new Vector2(0f, 1.15f));
            GameObject floor = AddGroundBox("FlyerCorridorFloor", new Vector2(0f, 0f), new Vector2(12f, .5f));
            GameObject ceiling = AddGroundBox("FlyerCorridorCeiling", new Vector2(0f, 2.65f), new Vector2(12f, .35f));
            GameObject leftWall = AddGroundBox("FlyerCorridorLeft", new Vector2(-3f, 1.3f), new Vector2(.35f, 3f));
            GameObject rightWall = AddGroundBox("FlyerCorridorRight", new Vector2(3f, 1.3f), new Vector2(.35f, 3f));
            flyer = SpawnFlyer(new Vector2(-1.5f, 1.15f));
            runtimeDefinition.patrolRange = .01f;
            runtimeDefinition.reactionDelay = 0f;
            runtimeDefinition.telegraphDuration = .1f;
            runtimeDefinition.attackDuration = .1f;
            runtimeDefinition.recoverDuration = .1f;
            runtimeDefinition.attackCooldown = 20f;
            runtimeDefinition.detectionRadius = 12f;
            runtimeDefinition.loseTargetRadius = 14f;
            runtimeDefinition.flyerFollowHeight = 1.8f;
            runtimeDefinition.leashDistance = 20f;
            Physics2D.SyncTransforms();

            yield return WaitForState(EnemyState.Telegraph, 2f);
            yield return WaitForState(EnemyState.Recover, 2f);
            yield return WaitForState(EnemyState.Chase, 2f);
            Vector2 start = flyer.transform.position;
            for (int i = 0; i < 80; i++)
            {
                SetPlayerPosition(new Vector2(1f, 1.15f));
                yield return new WaitForFixedUpdate();
                Bounds body = flyer.GetComponent<Collider2D>().bounds;
                Assert.That(body.min.y, Is.GreaterThanOrEqualTo(floor.GetComponent<Collider2D>().bounds.max.y - .001f), "Cast Flyer'ı zemine gömmemeli");
                Assert.That(body.max.y, Is.LessThanOrEqualTo(ceiling.GetComponent<Collider2D>().bounds.min.y + .001f), "Cast Flyer'ı alçak tavana gömmemeli");
                Assert.That(body.min.x, Is.GreaterThanOrEqualTo(leftWall.GetComponent<Collider2D>().bounds.max.x - .001f));
                Assert.That(body.max.x, Is.LessThanOrEqualTo(rightWall.GetComponent<Collider2D>().bounds.min.x + .001f));
            }
            Assert.That(flyer.CurrentState, Is.EqualTo(EnemyState.Chase));
            Assert.That(Vector2.Distance(flyer.transform.position, start), Is.GreaterThan(.5f), "Cast sınırlı takip hareketli kalmalı");
        }

        [UnityTest]
        public IEnumerator FollowSideHysteresisLimitsRapidSideFlips()
        {
            BuildPlayer(new Vector2(2f, 2f));
            flyer = SpawnFlyer(new Vector2(0f, 2f));
            runtimeDefinition.patrolRange = .01f;
            runtimeDefinition.reactionDelay = 0f;
            runtimeDefinition.telegraphDuration = .05f;
            runtimeDefinition.attackDuration = .05f;
            runtimeDefinition.recoverDuration = .05f;
            runtimeDefinition.attackCooldown = 10f;
            runtimeDefinition.detectionRadius = 12f;
            runtimeDefinition.loseTargetRadius = 14f;
            Physics2D.SyncTransforms();
            yield return WaitForState(EnemyState.Chase, 1f);

            int previous = (int)GetField(flyer, "followSide");
            int changes = 0;
            for (int i = 0; i < 60; i++)
            {
                SetPlayerPosition(new Vector2(i % 2 == 0 ? -2f : 2f, 2f));
                yield return new WaitForFixedUpdate();
                int current = (int)GetField(flyer, "followSide");
                if (current != previous) changes++;
                previous = current;
            }
            Assert.That(changes, Is.LessThanOrEqualTo(1), "Takip tarafı bir saniyede en fazla bir kez değişmeli");
        }

        [UnityTest]
        public IEnumerator LockedFlyerDoesNotReturnHomeAfterRecover()
        {
            BuildPlayer(new Vector2(4f, 2f));
            flyer = SpawnFlyer(Vector2.zero + Vector2.up * 2f);
            runtimeDefinition.patrolRange = 0f;
            runtimeDefinition.hoverAmplitude = 0f;
            runtimeDefinition.reactionDelay = 0f;
            runtimeDefinition.telegraphDuration = .35f;
            runtimeDefinition.attackDuration = 2f;
            runtimeDefinition.recoverDuration = .2f;
            runtimeDefinition.detectionRadius = 8f;
            runtimeDefinition.loseTargetRadius = 10f;
            Physics2D.SyncTransforms();

            yield return WaitForState(EnemyState.Telegraph, 1f);
            yield return WaitForState(EnemyState.Attack, .8f);
            float approachDeadline = Time.time + 1f;
            while (flyer.transform.position.x < 1.3f && Time.time < approachDeadline)
                yield return new WaitForFixedUpdate();
            Assert.That(flyer.transform.position.x, Is.GreaterThan(1.3f), "Dalış duvarı yerleştirmeden önce duvarın ötesine geçmeli");
            yield return WaitForState(EnemyState.Recover, 3f);
            yield return WaitForState(EnemyState.Chase, 2f);
            Assert.That(flyer.CurrentState, Is.EqualTo(EnemyState.Chase));
            Assert.That(flyer.TransitionHistory, Has.None.Matches<EnemyTransitionRecord>(r => r.To == EnemyState.Return));
            Assert.That(flyer.transform.position.x, Is.GreaterThan(1f), "Recover sonrası kilitli oyuncuya yakın kalmalı");
        }

        [UnityTest]
        public IEnumerator OpenCeilingCorridorAndWallOcclusionLayoutProperty()
        {
            BuildPlayer(new Vector2(3f, 1.5f));
            GameObject floor = AddGroundBox("LayoutFloor", new Vector2(0f, 0f), new Vector2(14f, 1f));
            GameObject ceiling = AddGroundBox("LowCeiling", new Vector2(0f, 3f), new Vector2(14f, .4f));
            GameObject leftWall = AddGroundBox("CorridorLeft", new Vector2(-1f, 1.5f), new Vector2(.35f, 3f));
            GameObject rightWall = AddGroundBox("CorridorRight", new Vector2(1f, 1.5f), new Vector2(.35f, 3f));
            flyer = SpawnFlyer(new Vector2(0f, 1.5f));
            runtimeDefinition.patrolRange = 2f;
            runtimeDefinition.hoverAmplitude = 1.1f;
            runtimeDefinition.hoverFrequency = 1.5f;
            runtimeDefinition.detectionRadius = 8f;
            runtimeDefinition.rearDetectionRadius = 0f;
            runtimeDefinition.reactionDelay = 0f;
            Physics2D.SyncTransforms();

            int initialFacing = flyer.DebugFacing;
            int facingChanges = 0;
            int previousFacing = initialFacing;
            for (int i = 0; i < 90; i++)
            {
                yield return new WaitForFixedUpdate();
                if (flyer.DebugFacing != previousFacing)
                {
                    facingChanges++;
                    previousFacing = flyer.DebugFacing;
                }
            }

            Assert.That(flyer.CurrentState, Is.EqualTo(EnemyState.Patrol), "Duvar arkasındaki oyuncuya Flyer dalmamalı");
            Assert.That(facingChanges, Is.LessThanOrEqualTo(1), "Flyer bir saniyede birden fazla kez yön değiştirmemeli");
            Assert.That(flyer.DebugFacing, Is.EqualTo(initialFacing));
            Assert.That(flyer.GetComponent<Collider2D>().IsTouching(floor.GetComponent<Collider2D>()), Is.False,
                "Zemin altında gömülme olmamalı");
            Assert.That(flyer.GetComponent<Collider2D>().IsTouching(ceiling.GetComponent<Collider2D>()), Is.False,
                "Tavan altında gömülme olmamalı");
            Assert.That(flyer.GetComponent<Collider2D>().IsTouching(leftWall.GetComponent<Collider2D>()), Is.False);
            Assert.That(flyer.GetComponent<Collider2D>().IsTouching(rightWall.GetComponent<Collider2D>()), Is.False);
        }

        FlyerBrain SpawnFlyer(Vector2 position)
        {
#if UNITY_EDITOR
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null, "Gerçek Flyer prefabı bulunmalı");
            GameObject instance = Object.Instantiate(prefab, position, Quaternion.identity);
            instance.name = "Flyer_PlayModeInstance";
            createdObjects.Add(instance);
            flyer = instance.GetComponent<FlyerBrain>();
            Assert.That(flyer, Is.Not.Null, "Gerçek Flyer prefabı FlyerBrain taşımalı");
            runtimeDefinition = Object.Instantiate(flyer.Definition);
            runtimeDefinition.name = "Flyer_PlayModeDefinition";
            createdObjects.Add(runtimeDefinition);
            SetField(flyer, "definition", runtimeDefinition);
            SetField(flyer, "player", playerHealth);
            return flyer;
#else
            Assert.Fail("Flyer PlayMode testleri Unity Editor prefab yüklemesi gerektirir");
            return null;
#endif
        }

        void BuildPlayer(Vector2 position)
        {
            playerObject = new GameObject("FlyerTestPlayer") { layer = LayerMask.NameToLayer("Player") };
            playerObject.SetActive(false);
            playerObject.transform.position = position;
            Rigidbody2D body = playerObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.bodyType = RigidbodyType2D.Kinematic;
            playerObject.AddComponent<CapsuleCollider2D>().size = new Vector2(.8f, 1.8f);
            PlayerInputReader input = playerObject.AddComponent<PlayerInputReader>();
            PlayerMotor motor = playerObject.AddComponent<PlayerMotor>();
            movementTuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            SetField(motor, "input", input);
            SetField(motor, "tuning", movementTuning);
            healthTuning = ScriptableObject.CreateInstance<PlayerHealthTuning>();
            healthTuning.maxHealth = 5f;
            healthTuning.invulnerabilitySeconds = 0f;
            healthTuning.knockbackSpeed = Vector2.zero;
            playerHealth = playerObject.AddComponent<PlayerHealth>();
            SetField(playerHealth, "tuning", healthTuning);
            playerObject.SetActive(true);
            motor.ExternalControl = true;
            createdObjects.Add(playerObject);
            createdObjects.Add(healthTuning);
            createdObjects.Add(movementTuning);
        }

        GameObject AddGroundBox(string name, Vector2 position, Vector2 size)
        {
            GameObject box = new GameObject(name) { layer = LayerMask.NameToLayer("Ground") };
            box.transform.position = position;
            box.AddComponent<BoxCollider2D>().size = size;
            createdObjects.Add(box);
            return box;
        }

        void SetPlayerPosition(Vector2 position)
        {
            playerObject.transform.position = position;
            playerObject.GetComponent<Rigidbody2D>().position = position;
            Physics2D.SyncTransforms();
        }

        IEnumerator WaitForState(EnemyState state, float timeout)
        {
            float deadline = Time.time + timeout;
            while (flyer.CurrentState != state && Time.time < deadline)
                yield return new WaitForFixedUpdate();
            Assert.That(flyer.CurrentState, Is.EqualTo(state), $"Flyer {timeout:0.##} sn içinde {state} durumuna geçmeli");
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
            throw new System.MissingFieldException(target.GetType().Name, name);
        }

        static object GetField(object target, string name)
        {
            for (System.Type type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, PrivateInstance);
                if (field == null) continue;
                return field.GetValue(target);
            }
            throw new System.MissingFieldException(target.GetType().Name, name);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            EnemyAttackCoordinator.Reset();
            for (int i = createdObjects.Count - 1; i >= 0; i--)
                if (createdObjects[i] != null) Object.DestroyImmediate(createdObjects[i]);
            createdObjects.Clear();
            flyer = null;
            playerObject = null;
            playerHealth = null;
            runtimeDefinition = null;
            healthTuning = null;
            movementTuning = null;
        }
    }
}
