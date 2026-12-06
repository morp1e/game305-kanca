using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Enemies;
using Game.Input;
using Game.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public class SpitterPrefabPlayModeTests
    {
        const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Spitter.prefab";
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject spitterObject;
        readonly List<GameObject> spitterObjects = new List<GameObject>();
        GameObject playerObject;
        GameObject[] groundObjects;
        GameObject wallObject;
        PlayerHealthTuning healthTuning;
        PlayerMovementTuning movementTuning;

        [UnityTest]
        public IEnumerator RealPrefabFiresThreeDeflectableShotsOnlyWithClearSight()
        {
            BuildGround(0f, 20f);
            BuildPlayer(new Vector2(5f, .9f));
            BuildSpitter(new Vector2(0f, .82f));
            SpitterBrain brain = spitterObject.GetComponent<SpitterBrain>();
            Assert.That(brain.Definition.projectileCount, Is.EqualTo(3));
            Assert.That(brain.Definition.projectileSpreadDegrees, Is.EqualTo(16f));
            Assert.That(brain.Definition.projectile.groundLayers.value,
                Is.EqualTo(brain.Definition.groundLayers.value), "mermi tanımı Spitter zemin maskesini taşımalı");
            yield return new WaitForSeconds(1.15f);

            Projectile[] shots = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None);
            Assert.That(brain.CurrentState, Is.EqualTo(EnemyState.Recover));
            Assert.That(shots, Has.Length.EqualTo(3), "üç mermi çıkmalı");
            Assert.That(brain.Definition.projectile.deflectable, Is.True,
                "Spitter mermisi kılıçla sektirilebilir kalmalı");
            Assert.That(brain.Definition.attackCooldown, Is.EqualTo(1.8f));

            Cleanup();
            BuildGround(0f, 20f);
            BuildPlayer(new Vector2(5f, .9f));
            BuildSpitter(new Vector2(0f, .82f));
            BuildWall(new Vector2(2.5f, .8f), new Vector2(.3f, 3f));
            yield return new WaitForSeconds(1.1f);
            Assert.That(Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None), Is.Empty,
                "görüş hattı duvarla kesilince mermi çıkmamalı");
            Assert.That(spitterObject.GetComponent<SpitterBrain>().CurrentState, Is.Not.EqualTo(EnemyState.Telegraph));
        }

        [UnityTest]
        public IEnumerator RealProjectileDefinitionGroundMaskStopsProjectileOnConfiguredLayer()
        {
            BuildGround(0f, 20f);
            BuildSpitter(new Vector2(0f, .82f));
            SpitterBrain brain = spitterObject.GetComponent<SpitterBrain>();
            Projectile projectilePrefab = (Projectile)typeof(SpitterBrain)
                .GetField("projectilePrefab", PrivateInstance).GetValue(brain);
            Assert.That(projectilePrefab, Is.Not.Null);

            Projectile shot = Object.Instantiate(projectilePrefab, new Vector2(0f, 1.5f), Quaternion.identity);
            shot.Initialize(brain.Definition.projectile, Vector2.down, brain);
            yield return new WaitForSeconds(.4f);

            Assert.That(shot == null, Is.True, "serileştirilmiş zemin maskesindeki katman mermiyi yok etmeli");
        }

        [UnityTest]
        public IEnumerator RealPrefabRetreatsSafelyAndUsesBlinkAtWallAndEdge()
        {
            BuildGround(0f, 20f);
            BuildPlayer(new Vector2(2.4f, .9f));
            BuildSpitter(new Vector2(0f, .82f));
            Vector2 start = spitterObject.transform.position;
            SpitterBrain flatBrain = spitterObject.GetComponent<SpitterBrain>();
            int previousFacing = flatBrain.DebugFacing;
            int directionChanges = 0;
            for (int i = 0; i < 50; i++)
            {
                yield return new WaitForFixedUpdate();
                if (flatBrain.DebugFacing == previousFacing) continue;
                directionChanges++;
                previousFacing = flatBrain.DebugFacing;
            }
            Assert.That(spitterObject.transform.position.x, Is.LessThan(start.x - .4f), "düz zeminde kaçmalı");
            Assert.That(spitterObject.transform.position.y, Is.GreaterThan(.72f), "düz zeminde düşmemeli");
            Assert.That(directionChanges, Is.LessThanOrEqualTo(1), "bir saniyede en fazla bir yön değişimi olmalı");

            Cleanup();
            BuildGround(0f, 20f);
            BuildPlayer(new Vector2(2.4f, .9f));
            BuildSpitter(new Vector2(0f, .82f));
            BuildWall(new Vector2(-1.05f, .8f), new Vector2(.3f, 2.5f));
            yield return new WaitForSeconds(.9f);
            Assert.That(HasState(spitterObject.GetComponent<SpitterBrain>(), EnemyState.Blink), Is.True,
                "duvarda Blink alt durumu görünür olmalı");
            Assert.That(spitterObject.transform.position.y, Is.GreaterThan(.72f), "duvar blink'i zemine gömmemeli");

            Cleanup();
            BuildGround(-4.75f, 10.5f);
            BuildPlayer(new Vector2(-2f, .9f));
            BuildSpitter(new Vector2(0f, .82f));
            yield return new WaitForSeconds(.9f);
            Assert.That(HasState(spitterObject.GetComponent<SpitterBrain>(), EnemyState.Blink), Is.True,
                "kenarda Blink alt durumu görünür olmalı");
            Assert.That(spitterObject.transform.position.y, Is.GreaterThan(.72f), "kenar blink'i düşmemeli");
        }

        [UnityTest]
        public IEnumerator RealPrefabFallsBackToStationaryFireOnNarrowPlatformAndWaitDoesNotFlee()
        {
            BuildGround(0f, 2f);
            BuildPlayer(new Vector2(.75f, .9f));
            BuildSpitter(new Vector2(0f, .82f));
            int peakProjectiles = 0;
            for (int i = 0; i < Mathf.CeilToInt(1.25f / Time.fixedDeltaTime); i++)
            {
                yield return new WaitForFixedUpdate();
                peakProjectiles = Mathf.Max(peakProjectiles,
                    Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None).Length);
            }
            Assert.That(peakProjectiles, Is.GreaterThan(0),
                "blink iniş yeri yoksa yerinde atışa dönmeli. " + DescribeOutcome(peakProjectiles));
            Assert.That(spitterObject.transform.position.y, Is.GreaterThan(.72f), "dar platformda düşmemeli");

            Cleanup();
            EnemyAttackCoordinator.Reset();
            BuildGround(0f, 20f);
            BuildPlayer(new Vector2(5f, .9f));
            SpitterBrain first = BuildSpitter(new Vector2(-1f, .82f));
            SpitterBrain second = BuildSpitter(new Vector2(0f, .82f));
            SpitterBrain waiting = BuildSpitter(new Vector2(1f, .82f));
            yield return new WaitForSeconds(.75f);
            if (waiting.CurrentState != EnemyState.Wait)
                Assert.Fail("üçüncü gerçek Spitter saldırı jetonunu beklemeli");
            Vector2 waitPosition = waiting.transform.position;
            yield return new WaitForSeconds(.35f);
            Assert.That(waiting.transform.position.x, Is.EqualTo(waitPosition.x).Within(.05f),
                "Wait sırasında gizli kaçış veya devriye olmamalı");
            Assert.That(first.CurrentState, Is.Not.EqualTo(EnemyState.Flee));
            Assert.That(second.CurrentState, Is.Not.EqualTo(EnemyState.Flee));
        }

        [UnityTest]
        public IEnumerator RealPrefabUsesPatrolSegmentSentinelAndReturnController()
        {
            BuildGround(0f, 20f);
            BuildPlayer(new Vector2(20f, .9f));
            SpitterBrain patrol = BuildSpitter(new Vector2(0f, .82f));
            Assert.That(patrol.IsPatrolSentinel, Is.False);
            Assert.That(patrol.PatrolSegment.x, Is.EqualTo(-2f).Within(.25f));
            Assert.That(patrol.PatrolSegment.y, Is.EqualTo(2f).Within(.25f));
            yield return new WaitForSeconds(.4f);
            Assert.That(patrol.transform.position.x, Is.GreaterThan(.3f), "aktif segmentte gerçek Spitter devriye yürümeli");

            patrol.transform.position = new Vector2(4f, .82f);
            Physics2D.SyncTransforms();
            typeof(EnemyBrain).GetMethod("ChangeState", PrivateInstance)
                .Invoke(patrol, new object[] { EnemyState.Return, "Spitter patrol integration test" });
            Assert.That(patrol.CurrentState, Is.EqualTo(EnemyState.Return));
            Assert.That(patrol.ReturnTargetX, Is.EqualTo(2f).Within(.25f));
            for (int i = 0; i < 120 && patrol.CurrentState == EnemyState.Return; i++)
                yield return new WaitForFixedUpdate();
            Assert.That(patrol.CurrentState, Is.EqualTo(EnemyState.Patrol), "Return home segmenti yeniden kurup devriyeye dönmeli");
            Assert.That(patrol.transform.position.x, Is.EqualTo(2f).Within(.2f));

            Cleanup();
            BuildGround(0f, .8f);
            BuildPlayer(new Vector2(20f, .9f));
            SpitterBrain sentinel = BuildSpitter(new Vector2(0f, .82f));
            Assert.That(sentinel.IsPatrolSentinel, Is.True, "kısa zemin segmenti Spitter'ı nöbetçi yapmalı");
            yield return new WaitForSeconds(.25f);
            Assert.That(sentinel.GetComponent<Rigidbody2D>().linearVelocity.x, Is.EqualTo(0f).Within(.01f));
            Assert.That(sentinel.transform.position.y, Is.GreaterThan(.72f), "nöbetçi platformda kalmalı");
        }

        SpitterBrain BuildSpitter(Vector2 position)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null, "Spitter prefab bulunmalı");
            spitterObject = Object.Instantiate(prefab, position, Quaternion.identity);
            spitterObjects.Add(spitterObject);
            Physics2D.SyncTransforms();
            return spitterObject.GetComponent<SpitterBrain>();
        }

        void BuildPlayer(Vector2 position)
        {
            playerObject = new GameObject("SpitterTestPlayer") { layer = LayerMask.NameToLayer("Player") };
            playerObject.SetActive(false);
            playerObject.transform.position = position;
            playerObject.AddComponent<Rigidbody2D>();
            playerObject.AddComponent<CapsuleCollider2D>().size = new Vector2(.8f, 1.8f);
            PlayerInputReader input = playerObject.AddComponent<PlayerInputReader>();
            PlayerMotor motor = playerObject.AddComponent<PlayerMotor>();
            movementTuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            SetField(motor, "tuning", movementTuning);
            SetField(motor, "input", input);
            PlayerHealth health = playerObject.AddComponent<PlayerHealth>();
            healthTuning = ScriptableObject.CreateInstance<PlayerHealthTuning>();
            healthTuning.maxHealth = 20f;
            healthTuning.invulnerabilitySeconds = .05f;
            healthTuning.damageHitstop = 0f;
            healthTuning.knockbackSpeed = Vector2.zero;
            SetField(health, "tuning", healthTuning);
            playerObject.SetActive(true);
            motor.ExternalControl = true;
        }

        void BuildGround(float centerX, float width)
        {
            int layer = LayerMask.NameToLayer("Ground");
            GameObject floor = new GameObject("SpitterTestGround") { layer = layer };
            floor.transform.position = new Vector2(centerX, -.5f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(width, 1f);
            groundObjects = new[] { floor };
            Physics2D.SyncTransforms();
        }

        void BuildWall(Vector2 position, Vector2 size)
        {
            wallObject = new GameObject("SpitterTestWall") { layer = LayerMask.NameToLayer("Ground") };
            wallObject.transform.position = position;
            wallObject.AddComponent<BoxCollider2D>().size = size;
            Physics2D.SyncTransforms();
        }

        static bool HasState(SpitterBrain brain, EnemyState state)
        {
            foreach (EnemyTransitionRecord transition in brain.TransitionHistory)
                if (transition.To == state) return true;
            return false;
        }

        string DescribeOutcome(int peakProjectiles)
        {
            SpitterBrain brain = spitterObject.GetComponent<SpitterBrain>();
            string transitions = string.Empty;
            foreach (EnemyTransitionRecord transition in brain.TransitionHistory)
                transitions += $" {transition.From}->{transition.To}({transition.Reason});";
            return $"state={brain.CurrentState}, pos={brain.transform.position}, facing={brain.DebugFacing}, " +
                $"health={playerObject.GetComponent<PlayerHealth>().CurrentHealth}, active={EnemyAttackCoordinator.ActiveCount}, " +
                $"waiting={EnemyAttackCoordinator.WaitingCount}, peakProjectiles={peakProjectiles}, transitions={transitions}";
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

        void Cleanup()
        {
            foreach (Projectile projectile in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                if (projectile != null) Object.DestroyImmediate(projectile.gameObject);
            foreach (GameObject spitter in spitterObjects)
                if (spitter != null) Object.DestroyImmediate(spitter);
            spitterObjects.Clear();
            if (playerObject != null) Object.DestroyImmediate(playerObject);
            if (wallObject != null) Object.DestroyImmediate(wallObject);
            if (groundObjects != null)
                foreach (GameObject ground in groundObjects) if (ground != null) Object.DestroyImmediate(ground);
            if (healthTuning != null) Object.DestroyImmediate(healthTuning);
            if (movementTuning != null) Object.DestroyImmediate(movementTuning);
            spitterObject = playerObject = wallObject = null;
            groundObjects = null;
            healthTuning = null;
            movementTuning = null;
            EnemyAttackCoordinator.Reset();
        }

        [TearDown]
        public void TearDown() => Cleanup();
    }
}
