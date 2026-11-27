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
            playerObject.AddComponent<CapsuleCollider2D>().size = new Vector2(.8f, 1.8f);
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
