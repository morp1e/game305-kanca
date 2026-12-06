using System.Collections;
using System.Reflection;
using Game.Combat;
using Game.Input;
using Game.Level;
using Game.Player;
using Game.VFX;
using Game.Hook;
using Game.Visual;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.VFX
{
    public class PlayerFeelVfxTests
    {
        [UnityTest]
        public IEnumerator ActualPlayerPrefabKeepsPixelVisualAtUnitScaleDuringJumpFallLandingAndPull()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            Assert.IsNotNull(prefab);
            GameObject floor = CreateFloor();
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                "[GrappleHook] tuning, input, body, hookVisual ve aimCamera atanmalı; kanca çalışmayacak.");
            GameObject player = Object.Instantiate(prefab, new Vector3(0f, 4f, 0f), Quaternion.identity);
            Transform visual = player.transform.Find("Visual");
            PlayerMotor motor = player.GetComponent<PlayerMotor>();
            PlayerInputReader input = player.GetComponent<PlayerInputReader>();
            GrappleHook hook = player.GetComponent<GrappleHook>();
            Assert.IsNotNull(visual);
            Assert.IsNotNull(motor);
            hook.enabled = false;

            for (int step = 0; step < 8; step++)
            {
                yield return new WaitForFixedUpdate();
                AssertUnitScale(visual, "serbest düşüş");
            }

            motor.Velocity = Vector2.down * 20f;
            for (int step = 0; step < 120 && !motor.IsGrounded; step++)
            {
                yield return new WaitForFixedUpdate();
                AssertUnitScale(visual, "sert iniş");
            }

            Assert.IsTrue(motor.IsGrounded);
            input.SetJumpHeldOverride(true);
            input.TriggerJumpForTest();
            for (int step = 0; step < 12; step++)
            {
                yield return new WaitForFixedUpdate();
                AssertUnitScale(visual, "zıplama");
            }

            typeof(GrappleHook).GetProperty("State").GetSetMethod(true)
                .Invoke(hook, new object[] { HookState.Pulling });
            typeof(GrappleHook).GetProperty("ActivePoint").GetSetMethod(true)
                .Invoke(hook, new object[] { (Vector2)player.transform.position + Vector2.right * 5f });
            motor.Velocity = Vector2.right * 20f;
            for (int step = 0; step < 8; step++)
            {
                yield return new WaitForFixedUpdate();
                AssertUnitScale(visual, "kanca çekişi");
            }

            Object.Destroy(player);
            Object.Destroy(floor);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ActualPlayerPrefabDeathKeepsBoundsAndTransformsStableOnEveryFrame()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            Assert.IsNotNull(prefab);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                "[GrappleHook] tuning, input, body, hookVisual ve aimCamera atanmalı; kanca çalışmayacak.");
            GameObject player = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            Transform visual = player.transform.Find("Visual");
            SpriteRenderer bodyRenderer = visual.GetComponent<SpriteRenderer>();
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            PlayerAnimDriver animDriver = visual.GetComponent<PlayerAnimDriver>();
            SpriteAnimPlayer animPlayer = visual.GetComponent<SpriteAnimPlayer>();
            RespawnController respawn = player.GetComponent<RespawnController>();
            Assert.IsNotNull(bodyRenderer);
            Assert.IsNotNull(health);
            Assert.IsNotNull(animDriver);
            Assert.IsNotNull(respawn);

            yield return null;
            float idleBoundsHeight = bodyRenderer.bounds.size.y;
            Vector3 playerScale = player.transform.localScale;
            Vector3 visualScale = visual.localScale;
            int previousCaptureFramerate = Time.captureFramerate;
            Time.captureFramerate = 60;
            try
            {
                health.TakeHit(new HitInfo(health.MaxHealth, Vector2.zero, 0f, player));
                Assert.That(animDriver.ActiveClipName, Is.EqualTo("death"));
                Assert.That(animPlayer.GetClipDuration("death"), Is.GreaterThan(0f));

                var seenFrames = new System.Collections.Generic.HashSet<string>();
                for (int frame = 0; frame < 40 && respawn.IsDeathAnimationPending; frame++)
                {
                    yield return new WaitForFixedUpdate();
                    yield return null;
                    if (!respawn.IsDeathAnimationPending) break;
                    Bounds bounds = bodyRenderer.bounds;
                    string spriteName = bodyRenderer.sprite != null ? bodyRenderer.sprite.name : "null";
                    Debug.Log($"JOHN_DEATH_FRAME frame={frame} sprite={spriteName} dt={Time.deltaTime:F4} boundsHeight={bounds.size.y:F4} playerScale={player.transform.localScale} visualScale={visual.localScale}");
                    seenFrames.Add(spriteName);
                    Assert.That(bounds.size.y, Is.LessThanOrEqualTo(idleBoundsHeight + 0.125f), spriteName);
                    Assert.That(player.transform.localScale, Is.EqualTo(playerScale), spriteName + " player scale");
                    Assert.That(visual.localScale, Is.EqualTo(visualScale), spriteName + " Visual scale");
                }

                Assert.That(seenFrames.Count, Is.EqualTo(3), "Üç gerçek John death karesinin tamamı gözlenmeli.");
            }
            finally
            {
                Time.captureFramerate = previousCaptureFramerate;
                Object.Destroy(player);
            }
        }

        static void AssertUnitScale(Transform visual, string phase)
        {
            Assert.That(visual.localScale.y, Is.EqualTo(1f).Within(.0001f), phase);
            Assert.That(Mathf.Abs(visual.localScale.x), Is.EqualTo(1f).Within(.0001f), phase);
        }

        [UnityTest]
        public IEnumerator HeavyLanding_EmitsDustAndLeavesColliderUnchanged_ReducedEffectsSuppressesDust()
        {
            var tuning = ScriptableObject.CreateInstance<FeelVfxTuning>();
            var movementTuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            var texture = new Texture2D(2, 2);
            tuning.dustSprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 16f);
            tuning.lightLandingSpeed = 5f;
            tuning.heavyLandingSpeed = 12f;
            GameObject floor = CreateFloor();
            GameObject root = CreatePlayer(tuning, movementTuning, out PlayerMotor motor,
                out Rigidbody2D body, out BoxCollider2D collider, out PlayerFeelVfx feel);
            Vector2 colliderSize = collider.size;
            Vector2 colliderOffset = collider.offset;
            float maximumDownwardSpeed = 0f;

            Debug.Log($"[VFX fall] phase=full dt={Time.fixedDeltaTime} start={body.position} velocity={body.linearVelocity} threshold={tuning.heavyLandingSpeed}");
            yield return WaitForLanding(motor, body, feel, tuning.heavyLandingSpeed, value => maximumDownwardSpeed = value);

            Assert.That(maximumDownwardSpeed, Is.GreaterThanOrEqualTo(tuning.heavyLandingSpeed));
            Assert.That(feel.Burst.TotalEmittedCount, Is.GreaterThan(0));
            Assert.That(collider.size, Is.EqualTo(colliderSize));
            Assert.That(collider.offset, Is.EqualTo(colliderOffset));

            int emittedBeforeReducedFall = feel.Burst.TotalEmittedCount;
            tuning.reducedEffects = true;
            Object.Destroy(root);
            yield return null;
            GameObject reducedRoot = CreatePlayer(tuning, movementTuning, out PlayerMotor reducedMotor,
                out Rigidbody2D reducedBody, out BoxCollider2D reducedCollider, out PlayerFeelVfx reducedFeel);
            float reducedMaximumDownwardSpeed = 0f;
            Debug.Log($"[VFX fall] phase=reduced dt={Time.fixedDeltaTime} start={reducedBody.position} velocity={reducedBody.linearVelocity} threshold={tuning.heavyLandingSpeed}");
            yield return WaitForLanding(reducedMotor, reducedBody, reducedFeel, tuning.heavyLandingSpeed, value => reducedMaximumDownwardSpeed = value);

            Assert.That(reducedMaximumDownwardSpeed, Is.GreaterThanOrEqualTo(tuning.heavyLandingSpeed));
            Assert.That(reducedFeel.Burst.TotalEmittedCount, Is.EqualTo(0));
            Assert.That(reducedCollider.size, Is.EqualTo(colliderSize));
            Assert.That(reducedCollider.offset, Is.EqualTo(colliderOffset));

            Assert.That(emittedBeforeReducedFall, Is.GreaterThan(0));
            Object.Destroy(reducedRoot);
            Object.Destroy(floor);
            Object.Destroy(tuning.dustSprite);
            Object.Destroy(tuning);
            Object.Destroy(movementTuning);
            Object.Destroy(texture);
            yield return null;
        }

        static GameObject CreateFloor()
        {
            var floor = new GameObject("VfxTestFloor");
            floor.layer = LayerMask.NameToLayer("Ground");
            floor.transform.position = new Vector2(0f, -0.5f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(20f, 1f);
            return floor;
        }

        static GameObject CreatePlayer(FeelVfxTuning tuning, PlayerMovementTuning movementTuning,
            out PlayerMotor motor, out Rigidbody2D body, out BoxCollider2D collider, out PlayerFeelVfx feel)
        {
            var root = new GameObject("VfxPlayerTest");
            root.SetActive(false);
            body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.position = new Vector2(0f, 4f);
            body.linearVelocity = Vector2.down * tuning.heavyLandingSpeed;
            collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.5f, 0.5f);
            motor = root.AddComponent<PlayerMotor>();
            SetField(motor, "tuning", movementTuning);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            feel = visual.AddComponent<PlayerFeelVfx>();
            SetField(feel, "tuning", tuning);
            root.SetActive(true);
            body.position = new Vector2(0f, 4f);
            body.linearVelocity = Vector2.down * tuning.heavyLandingSpeed;
            Physics2D.SyncTransforms();
            return root;
        }

        static IEnumerator WaitForLanding(PlayerMotor motor, Rigidbody2D body, PlayerFeelVfx feel,
            float threshold, System.Action<float> reportMaximum)
        {
            float maximumDownwardSpeed = 0f;
            for (int step = 0; step < 180 && !motor.IsGrounded; step++)
            {
                yield return new WaitForFixedUpdate();
                maximumDownwardSpeed = Mathf.Max(maximumDownwardSpeed, -body.linearVelocity.y);
                if (step % 10 == 0 || motor.IsGrounded)
                    Debug.Log($"[VFX fall sample] step={step} dt={Time.fixedDeltaTime} position={body.position} velocity={body.linearVelocity} grounded={motor.IsGrounded} maxDown={maximumDownwardSpeed} threshold={threshold}");
            }
            reportMaximum(maximumDownwardSpeed);
            Assert.That(motor.IsGrounded, Is.True, "Oyuncu beklenen test zeminine iniş yapmadı.");
            Assert.That(feel.Burst, Is.Not.Null);
        }

        static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
