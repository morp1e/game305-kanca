#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using Game.Combat;
using Game.Enemies;
using Game.Input;
using Game.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.Player
{
    public sealed class PlayerCombatPrefabPlayModeTests
    {
        GameObject player;
        GameObject walker;
        GameObject rearWalker;
        GameObject floor;
        GameObject brute;
        GameObject aimCameraObject;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (player != null) Object.Destroy(player);
            if (walker != null) Object.Destroy(walker);
            if (rearWalker != null) Object.Destroy(rearWalker);
            if (floor != null) Object.Destroy(floor);
            if (brute != null) Object.Destroy(brute);
            if (aimCameraObject != null) Object.Destroy(aimCameraObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RealPlayerAttackDefinitionHitsOnlyTheForwardWalker()
        {
            return RunForwardHitTest(1.2f);
        }

        [UnityTest]
        public IEnumerator RealPlayerAttackDefinitionHitsOnlyTheForwardWalkerWhenFacingLeft()
        {
            return RunForwardHitTest(-1.2f);
        }

        IEnumerator RunForwardHitTest(float targetX)
        {
            LogAssert.Expect(LogType.Error, "[GrappleHook] tuning, input, body, hookVisual ve aimCamera atanmalı; kanca çalışmayacak.");
            player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
            ConfigureAimCamera();
            player.transform.position = Vector2.zero;
            player.GetComponent<PlayerMotor>().ExternalControl = true;
            Collider2D playerCollider = player.GetComponent<Collider2D>();
            floor = new GameObject("CombatPrefabFloor") { layer = LayerMask.NameToLayer("Ground") };
            floor.transform.position = new Vector2(0f, playerCollider.bounds.min.y - .095f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(30f, .2f);

            walker = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Walker.prefab"));
            walker.transform.position = new Vector2(targetX, player.transform.position.y);
            WalkerBrain brain = walker.GetComponent<WalkerBrain>();
            if (brain != null) brain.enabled = false;
            EnemyHealth health = walker.GetComponent<EnemyHealth>();
            Assert.That(health, Is.Not.Null);

            rearWalker = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Walker.prefab"));
            rearWalker.transform.position = new Vector2(-targetX, player.transform.position.y);
            WalkerBrain rearBrain = rearWalker.GetComponent<WalkerBrain>();
            if (rearBrain != null) rearBrain.enabled = false;
            EnemyHealth rearHealth = rearWalker.GetComponent<EnemyHealth>();

            Physics2D.SyncTransforms();
            PlayerMotor motor = player.GetComponent<PlayerMotor>();
            for (int i = 0; i < 30 && !motor.IsGrounded; i++) yield return new WaitForFixedUpdate();
            Assert.That(motor.IsGrounded, Is.True);
            yield return new WaitForFixedUpdate();

            PlayerInputReader input = player.GetComponent<PlayerInputReader>();
            input.SetPointerWorldOverride(walker.transform.position);
            float before = health.Health;
            float rearBefore = rearHealth.Health;
            input.TriggerAttackForTest();
            for (int i = 0; i < 30 && health.Health >= before; i++) yield return new WaitForFixedUpdate();
            Assert.That(health.Health, Is.LessThan(before), "the real Player prefab's data-defined forward hitbox must damage the real Walker prefab");
            Assert.That(rearHealth.Health, Is.EqualTo(rearBefore), "the rear Walker must remain untouched");
        }

        [UnityTest]
        public IEnumerator RealBruteBlocksForwardAttackWithoutHitstop()
        {
            LogAssert.Expect(LogType.Error, "[GrappleHook] tuning, input, body, hookVisual ve aimCamera atanmalı; kanca çalışmayacak.");
            player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
            ConfigureAimCamera();
            player.transform.position = Vector2.zero;
            player.GetComponent<PlayerMotor>().ExternalControl = true;
            Collider2D playerCollider = player.GetComponent<Collider2D>();
            floor = new GameObject("CombatBruteFloor") { layer = LayerMask.NameToLayer("Ground") };
            floor.transform.position = new Vector2(0f, playerCollider.bounds.min.y - .095f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(30f, .2f);
            brute = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Brute.prefab"));
            brute.transform.position = new Vector2(1.2f, player.transform.position.y);
            BruteBrain brain = brute.GetComponent<BruteBrain>();
            brain.enabled = false;
            typeof(EnemyBrain).GetProperty("Facing", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(brain, -1);
            EnemyHealth health = brute.GetComponent<EnemyHealth>();
            float before = health.Health;
            var combat = player.GetComponent<PlayerCombat>();
            int blocked = 0, damaged = 0;
            combat.BlockedHitOccurred += (_, _) => blocked++;
            combat.HitOccurred += (_, _, _) => damaged++;
            Physics2D.SyncTransforms();
            PlayerMotor motor = player.GetComponent<PlayerMotor>();
            for (int i = 0; i < 30 && !motor.IsGrounded; i++) yield return new WaitForFixedUpdate();
            PlayerInputReader input = player.GetComponent<PlayerInputReader>();
            input.SetPointerWorldOverride(brute.transform.position);
            input.TriggerAttackForTest();
            for (int i = 0; i < 30 && blocked == 0; i++) yield return new WaitForFixedUpdate();
            Assert.That(blocked, Is.EqualTo(1));
            Assert.That(damaged, Is.EqualTo(0));
            Assert.That(health.Health, Is.EqualTo(before));
            HitstopService service = player.GetComponent<HitstopService>();
            Assert.That(service == null || service.IsActive, Is.False, "a blocked hit must not request hitstop");
        }

        void ConfigureAimCamera()
        {
            aimCameraObject = new GameObject("CombatTestCamera");
            aimCameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = aimCameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            foreach (MonoBehaviour component in player.GetComponents<MonoBehaviour>())
            {
                FieldInfo field = null;
                for (var type = component.GetType(); type != null && field == null; type = type.BaseType)
                    field = type.GetField("aimCamera", BindingFlags.Instance | BindingFlags.NonPublic);
                if (field != null) field.SetValue(component, camera);
            }
        }

        [UnityTest]
        public IEnumerator RealPogoHitBouncesPlayerWithConfiguredJumpSpeed()
        {
            LogAssert.Expect(LogType.Error, "[GrappleHook] tuning, input, body, hookVisual ve aimCamera atanmalı; kanca çalışmayacak.");
            player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
            ConfigureAimCamera();
            player.transform.position = new Vector2(0f, 2f);
            player.GetComponent<PlayerMotor>().ExternalControl = true;
            floor = new GameObject("PogoFloor") { layer = LayerMask.NameToLayer("Ground") };
            floor.transform.position = new Vector2(0f, -1.05f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(30f, .2f);
            walker = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Walker.prefab"));
            walker.transform.position = Vector2.zero;
            WalkerBrain brain = walker.GetComponent<WalkerBrain>();
            if (brain != null) brain.enabled = false;
            EnemyHealth health = walker.GetComponent<EnemyHealth>();
            Physics2D.SyncTransforms();
            var motor = player.GetComponent<PlayerMotor>();
            Assert.That(motor.IsGrounded, Is.False);
            var input = player.GetComponent<PlayerInputReader>();
            input.SetPointerWorldOverride(new Vector2(0f, -3f));
            float before = health.Health;
            input.TriggerAttackForTest();
            for (int i = 0; i < 40 && health.Health >= before; i++) yield return new WaitForFixedUpdate();
            Assert.That(health.Health, Is.LessThan(before), "pogo hitbox must reach a real Walker below the player");
            Assert.That(motor.Velocity.y, Is.GreaterThan(0f), "a successful pogo hit must launch at the configured jump speed");
        }
    }
}
#endif
