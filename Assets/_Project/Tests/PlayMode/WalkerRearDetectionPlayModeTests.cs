using System.Collections;
using System.Reflection;
using System;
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
    public sealed class WalkerRearDetectionPlayModeTests
    {
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject walkerObject;
        GameObject playerObject;
        PlayerMovementTuning movementTuning;
        PlayerHealthTuning healthTuning;

        [UnityTest]
        public IEnumerator RealWalkerDetectsAtFourUnitsBehindButNotBeyondAndDetectsInFront()
        {
            Time.timeScale = 1f;
            EnemyAttackCoordinator.Reset();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Walker.prefab");
            Assert.That(prefab, Is.Not.Null);

            WalkerBrain walker = SpawnScenario(prefab, -3.5f);
            Assert.That(walker.Definition.rearDetectionRadius, Is.EqualTo(4f));
            yield return UntilNoticeOrChase(walker, 1f);
            Assert.That(walker.DebugFacing, Is.EqualTo(-1), "arkadaki hedefe dönmeli");
            DestroyScenario();

            walker = SpawnScenario(prefab, -4.5f);
            for (int i = 0; i < 12; i++) yield return new WaitForFixedUpdate();
            Assert.That(walker.CurrentState, Is.EqualTo(EnemyState.Patrol), "4 birimin ötesindeki arka hedef fark edilmemeli");
            DestroyScenario();

            walker = SpawnScenario(prefab, 3.5f);
            yield return UntilNoticeOrChase(walker, 1f);
            Assert.That(walker.DebugFacing, Is.EqualTo(1));
        }

        WalkerBrain SpawnScenario(GameObject prefab, float playerX)
        {
            playerObject = new GameObject("RearDetectionPlayer") { layer = LayerMask.NameToLayer("Player") };
            playerObject.SetActive(false);
            playerObject.transform.position = new Vector2(playerX, 0f);
            playerObject.AddComponent<Rigidbody2D>();
            playerObject.AddComponent<CapsuleCollider2D>();
            PlayerInputReader input = playerObject.AddComponent<PlayerInputReader>();
            PlayerMotor motor = playerObject.AddComponent<PlayerMotor>();
            movementTuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            SetField(motor, "tuning", movementTuning);
            SetField(motor, "input", input);
            PlayerHealth health = playerObject.AddComponent<PlayerHealth>();
            healthTuning = ScriptableObject.CreateInstance<PlayerHealthTuning>();
            SetField(health, "tuning", healthTuning);
            playerObject.SetActive(true);

            walkerObject = Object.Instantiate(prefab);
            walkerObject.transform.position = Vector2.zero;
            walkerObject.GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeAll;
            WalkerBrain walker = walkerObject.GetComponent<WalkerBrain>();
            SetField(walker, "player", health);
            Physics2D.SyncTransforms();
            return walker;
        }

        static IEnumerator UntilNoticeOrChase(EnemyBrain brain, float timeout)
        {
            float end = Time.time + timeout;
            bool entered = false;
            while (!entered && Time.time < end)
            {
                foreach (EnemyTransitionRecord transition in brain.TransitionHistory)
                    if (transition.To == EnemyState.Notice || transition.To == EnemyState.Chase) entered = true;
                if (!entered) yield return new WaitForFixedUpdate();
            }
            Assert.That(entered, Is.True, "reaksiyon gecikmesi sonunda Notice/Chase akışına girmeliydi");
        }

        void DestroyScenario()
        {
            if (walkerObject != null) Object.DestroyImmediate(walkerObject);
            if (playerObject != null) Object.DestroyImmediate(playerObject);
            if (movementTuning != null) Object.DestroyImmediate(movementTuning);
            if (healthTuning != null) Object.DestroyImmediate(healthTuning);
            walkerObject = null;
            playerObject = null;
            movementTuning = null;
            healthTuning = null;
            EnemyAttackCoordinator.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            DestroyScenario();
            Time.timeScale = 1f;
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
    }
}
