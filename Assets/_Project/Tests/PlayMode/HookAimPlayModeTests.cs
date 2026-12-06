using System.Collections;
using System.Reflection;
using Game.Feedback;
using Game.Hook;
using Game.Input;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class HookAimPlayModeTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject playerObject;
        GameObject hookVisual;
        GameObject cameraObject;
        GameObject target;
        PlayerInputReader input;
        PlayerMotor motor;
        GrappleHook hook;
        HookFeedback feedback;
        GrappleHookTuning tuning;

        static void SetField(object targetObject, string name, object value)
        {
            targetObject.GetType().GetField(name, Private).SetValue(targetObject, value);
        }

        [UnityTest]
        public IEnumerator IndicatorAndShotShareOutcome()
        {
            var scenarios = new[]
            {
                ("stone", HookAimState.Hookable, HookState.Stuck),
                ("iron", HookAimState.NonHookable, HookState.Returning),
                ("heavy", HookAimState.Heavy, HookState.Stuck),
                ("light", HookAimState.Light, HookState.Reeling),
                ("empty", HookAimState.None, HookState.Returning),
                ("range", HookAimState.OutOfRange, HookState.Returning)
            };
            foreach (var scenario in scenarios)
            {
                Build(scenario.Item1);
                yield return new WaitForFixedUpdate();
                Assert.That(hook.GetAimResult().State, Is.EqualTo(scenario.Item2), "ortak sorgu beklenen durumu vermedi: " + scenario.Item1);
                Assert.That(feedback.CurrentAimState, Is.EqualTo(scenario.Item2), "gösterge sorgu durumunu göstermedi: " + scenario.Item1);

                typeof(GrappleHook).GetMethod("FireHook", Private).Invoke(hook, null);
                for (var i = 0; i < 100 && hook.State == HookState.Thrown; i++) yield return new WaitForFixedUpdate();
                Assert.That(hook.State, Is.EqualTo(scenario.Item3), "atış göstergenin sonucuyla eşleşmedi: " + scenario.Item1);
                if (scenario.Item2 == HookAimState.Heavy || scenario.Item2 == HookAimState.Light)
                    Assert.That(hook.ActivePullable.WeightClass, Is.EqualTo(scenario.Item2 == HookAimState.Light ? HookWeightClass.Light : HookWeightClass.Heavy));
                else
                    Assert.That(hook.ActivePullable, Is.Null);
                CleanScenario();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator AssistSelectsVisibleColliderAndRejectsTargetBehindOccluder()
        {
            Build("stone");
            var aimTuning = ScriptableObject.CreateInstance<HookAimTuning>();
            aimTuning.aimAssistStrength = 1f;
            SetField(hook, "aimTuning", aimTuning);
            input.SetPointerWorldOverride(new Vector2(3f, 0f));
            yield return new WaitForFixedUpdate();
            hook.GetAimResult();
            Assert.That(hook.AssistedTargetPoint.HasValue, Is.True);
            Assert.That(hook.AssistedTargetPoint.Value.x, Is.GreaterThan(2f));

            var wall = new GameObject("AimOccluder") { layer = LayerMask.NameToLayer("Default") };
            wall.transform.position = new Vector3(1.5f, 0f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(0.3f, 3f);
            Physics2D.SyncTransforms();
            hook.GetAimResult();
            Assert.That(hook.AssistedTargetPoint.HasValue, Is.False, "gerçek collider görüş hattını kapatmalı");
            Object.Destroy(wall);
            Object.Destroy(aimTuning);
        }

        [UnityTest]
        public IEnumerator HookStartsAtHandAndUsesHookArmShoulderForAimDirection()
        {
            Build("empty");
            var rig = playerObject.AddComponent<PlayerArmRig>();
            tuning.maxRange = 8f;
            var shoulder = new GameObject("HookArm").transform;
            shoulder.SetParent(playerObject.transform, false);
            shoulder.position = new Vector3(0f, 1f, 0f);
            var hand = new GameObject("HandTip").transform;
            hand.SetParent(shoulder, false);
            hand.localPosition = new Vector3(1f, -1f, 0f);
            SetField(rig, "hookArmPivot", shoulder);
            SetField(hook, "armRig", rig);
            input.SetPointerWorldOverride(new Vector2(5f, 1f));
            Physics2D.SyncTransforms();
            var sampleFrame = Time.frameCount;
            var cursorWorld = input.PointerWorld(cameraObject.GetComponent<Camera>());
            feedback.RefreshNow();
            var line = typeof(HookFeedback).GetField("aimLine", Private).GetValue(feedback) as LineRenderer;
            var lineStart = line != null ? (Vector2)line.GetPosition(0) : Vector2.negativeInfinity;
            var result = hook.GetAimResult();
            var aimOrigin = (Vector2)hand.position;
            var aimDirection = (hook.AimPoint - (Vector2)shoulder.position).normalized;
            var expectedEnd = aimOrigin + aimDirection * Mathf.Min(Vector2.Distance(shoulder.position, cursorWorld), tuning.maxRange);
            Debug.Log("L2 aim diagnosis frame=" + sampleFrame + " read=" + (Time.inFixedTimeStep ? "FixedUpdate" : "test coroutine after Update phase") +
                " hand=" + hand.position + " shoulder=" + shoulder.position + " lineStart=" + lineStart +
                " aimOrigin=" + aimOrigin + " cursorWorld=" + cursorWorld + " expectedEnd=" + expectedEnd +
                " state=" + result.State + " hit=" + (result.Collider != null ? result.Collider.name : "none") +
                " queryEnd=" + result.EndPoint + " max=" + tuning.maxRange);
            Assert.That(Vector2.Distance(result.EndPoint, expectedEnd), Is.LessThan(0.001f));
            typeof(GrappleHook).GetMethod("FireHook", Private).Invoke(hook, null);
            var shotOrigin = (Vector2)hookVisual.transform.position;
            Debug.Log("L2 shot diagnosis frame=" + Time.frameCount + " read=" + (Time.inFixedTimeStep ? "FixedUpdate" : "test coroutine after Update phase") +
                " shotOrigin=" + shotOrigin + " hookHandTip=" + hand.position + " hookArm=" + shoulder.position +
                " cursorWorld=" + cursorWorld + " hookRight=" + hookVisual.transform.right);
            Assert.That(Vector2.Distance(shotOrigin, hand.position), Is.LessThan(0.001f));
            Assert.That(Vector2.Angle(hookVisual.transform.right, Vector2.right), Is.LessThan(0.01f));
            Object.Destroy(shoulder.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AimQueryAndShotStopAtFirstNonHookableCollider()
        {
            Build("stone");
            input.SetPointerWorldOverride(new Vector2(4f, 0f));
            var wall = new GameObject("AimAndShotBlocker") { layer = LayerMask.NameToLayer("Default") };
            wall.transform.position = new Vector3(1.5f, 0f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(0.3f, 3f);
            Physics2D.SyncTransforms();
            var result = hook.GetAimResult();
            Assert.That(result.State, Is.EqualTo(HookAimState.NonHookable));
            typeof(GrappleHook).GetMethod("FireHook", Private).Invoke(hook, null);
            for (var i = 0; i < 100 && hook.State == HookState.Thrown; i++) yield return new WaitForFixedUpdate();
            Assert.That(hook.State, Is.EqualTo(HookState.Returning));
            Object.Destroy(wall);
        }

        void Build(string scenario)
        {
            cameraObject = new GameObject("AimCamera");
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;

            hookVisual = new GameObject("HookVisual");
            playerObject = new GameObject("Player") { layer = LayerMask.NameToLayer("Player") };
            playerObject.SetActive(false);
            playerObject.transform.position = Vector3.zero;
            playerObject.AddComponent<Rigidbody2D>();
            playerObject.AddComponent<CapsuleCollider2D>().size = new Vector2(.8f, 1.9f);
            input = playerObject.AddComponent<PlayerInputReader>();
            motor = playerObject.AddComponent<PlayerMotor>();
            hook = playerObject.AddComponent<GrappleHook>();
            feedback = playerObject.AddComponent<HookFeedback>();
            tuning = ScriptableObject.CreateInstance<GrappleHookTuning>();
            var movement = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            SetField(motor, "tuning", movement);
            SetField(motor, "input", input);
            SetField(hook, "tuning", tuning);
            SetField(hook, "input", input);
            SetField(hook, "body", motor);
            SetField(hook, "hookVisual", hookVisual.transform);
            SetField(hook, "aimCamera", camera);
            SetField(feedback, "hook", hook);
            SetField(feedback, "hookVisual", hookVisual.transform);

            var groundLayer = LayerMask.NameToLayer("Ground");
            var enemyLayer = LayerMask.NameToLayer("Enemy");
            tuning.hookableLayers = 1 << groundLayer;
            tuning.pullableLayers = 1 << enemyLayer;
            tuning.maxRange = scenario == "empty" || scenario == "range" ? 4f : 8f;

            var targetPoint = scenario == "range" ? new Vector2(8f, 0f) : new Vector2(3f, 0f);
            input.SetPointerWorldOverride(targetPoint);
            if (scenario == "stone" || scenario == "iron")
            {
                target = new GameObject("Stone") { layer = groundLayer };
                target.transform.position = new Vector3(3f, 0f, 0f);
                target.AddComponent<BoxCollider2D>().size = Vector2.one;
                if (scenario == "iron") target.AddComponent<NonHookable>();
            }
            else if (scenario == "heavy" || scenario == "light")
            {
                target = new GameObject("Pullable") { layer = enemyLayer };
                target.transform.position = new Vector3(3f, 0f, 0f);
                target.AddComponent<BoxCollider2D>().size = Vector2.one;
                var rb = target.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                rb.bodyType = RigidbodyType2D.Kinematic;
                var pullable = target.AddComponent<HookPullable>();
                SetField(pullable, "weightClass", scenario == "light" ? HookWeightClass.Light : HookWeightClass.Heavy);
                SetField(pullable, "body", rb);
            }

            playerObject.SetActive(true);
            motor.ExternalControl = true;
        }

        [TearDown]
        public void Clean()
        {
            CleanScenario();
        }

        void CleanScenario()
        {
            foreach (var item in new[] { playerObject, hookVisual, cameraObject, target })
                if (item != null) Object.Destroy(item);
            if (tuning != null) Object.Destroy(tuning);
            if (motor != null)
            {
                var movement = motor.GetType().GetField("tuning", Private)?.GetValue(motor) as PlayerMovementTuning;
                if (movement != null) Object.Destroy(movement);
            }
            playerObject = null;
            hookVisual = null;
            cameraObject = null;
            target = null;
            tuning = null;
            motor = null;
        }
    }
}
