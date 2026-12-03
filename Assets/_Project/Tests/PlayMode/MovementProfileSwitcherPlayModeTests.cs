using System.Collections;
using System.Text.RegularExpressions;
using Game.Input;
using Game.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class MovementProfileSwitcherPlayModeTests
    {
        const string PrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        const string ProfileFolder = "Assets/_Project/Data/Tuning/MovementProfiles/";
        static readonly string[] ProfileNames = { "Mevcut", "Agir", "Orta", "CelesteOrani" };

        [UnityTest]
        public IEnumerator RealPlayerJumpsAndProfileSwitchingWork()
        {
            int previousPreference = PlayerPrefs.GetInt(MovementProfileSwitcher.PlayerPrefsKey, -1);
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(playerPrefab, Is.Not.Null);
            LogAssert.Expect(LogType.Error, new Regex(@"\[GrappleHook\] tuning, input, body, hookVisual ve aimCamera atanmalı"));
            GameObject player = Object.Instantiate(playerPrefab, new Vector3(0f, 0.9f, 0f), Quaternion.identity);
            var ground = new GameObject("MovementProfileTestGround");
            ground.layer = LayerMask.NameToLayer("Ground");
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.AddComponent<BoxCollider2D>().size = new Vector2(30f, 1f);
            Physics2D.SyncTransforms();

            try
            {
                PlayerMotor motor = player.GetComponent<PlayerMotor>();
                PlayerInputReader input = player.GetComponent<PlayerInputReader>();
                MovementProfileSwitcher switcher = player.GetComponent<MovementProfileSwitcher>();
                Assert.That(motor, Is.Not.Null);
                Assert.That(input, Is.Not.Null);
                Assert.That(switcher, Is.Not.Null);

                for (int i = 0; i < ProfileNames.Length; i++)
                {
                    PlayerMovementTuning profile = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(ProfileFolder + ProfileNames[i] + ".asset");
                    switcher.SelectProfile(i);
                    yield return new WaitForFixedUpdate();
                    Assert.That(motor.MovementTuning, Is.SameAs(profile), "switcher applies at FixedUpdate");
                    Assert.That(PlayerPrefs.GetInt(MovementProfileSwitcher.PlayerPrefsKey), Is.EqualTo(i));

                    input.SetMoveXOverride(null);
                    input.SetJumpHeldOverride(true);
                    for (int wait = 0; wait < 5 && !input.JumpHeld; wait++) yield return null;
                    Assert.That(input.JumpHeld, Is.True, "held input override must reach PlayerInputReader.Update before jump");
                    motor.Velocity = Vector2.zero;
                    motor.GetComponent<Rigidbody2D>().position = new Vector2(0f, 0.9f);
                    Physics2D.SyncTransforms();
                    for (int wait = 0; wait < 30 && !motor.IsGrounded; wait++) yield return new WaitForFixedUpdate();
                    Assert.That(motor.IsGrounded, Is.True, "player must stand on test floor");

                    float startY = motor.Position.y;
                    input.TriggerJumpForTest();
                    for (int wait = 0; wait < 10 && motor.Velocity.y <= 0f; wait++) yield return new WaitForFixedUpdate();
                    Assert.That(motor.Velocity.y, Is.GreaterThan(0f), "jump input should be consumed");
                    float peak = startY;
                    float elapsed = 0f;
                    while (motor.Velocity.y > 0f && elapsed < 2f)
                    {
                        Assert.That(input.JumpHeld, Is.True, "jump stays held through the measured apex");
                        peak = Mathf.Max(peak, motor.Position.y);
                        elapsed += Time.fixedDeltaTime;
                        yield return new WaitForFixedUpdate();
                    }
                    peak = Mathf.Max(peak, motor.Position.y);
                    float measuredHeight = peak - startY;
                    float targetHeight = JumpPreviewMath.SimulateHeight(profile.JumpSpeed, profile.Gravity,
                        profile.HalfGravThreshold, profile.MaxFallSpeed, profile.VarJumpTime,
                        profile.CoyoteTime, profile.JumpBufferTime, Time.fixedDeltaTime, true, profile.FallGravityMult);
                    Assert.That(measuredHeight, Is.EqualTo(targetHeight).Within(targetHeight * 0.08f), ProfileNames[i] + " real jump height");
                    TestContext.WriteLine($"{ProfileNames[i]} real-height={measuredHeight:F3} target={targetHeight:F3} apex-time={elapsed:F3}");

                    input.SetJumpHeldOverride(false);
                    for (int wait = 0; wait < 200 && !motor.IsGrounded; wait++) yield return new WaitForFixedUpdate();
                }

                switcher.SelectProfile(1);
                yield return new WaitForFixedUpdate();
                Assert.That(motor.MovementTuning.MaxRunSpeed, Is.EqualTo(6.25f).Within(0.001f));
                switcher.SelectProfile(2);
                yield return new WaitForFixedUpdate();
                Assert.That(motor.MovementTuning.MaxRunSpeed, Is.EqualTo(8.75f).Within(0.001f));
                Assert.That(motor.MovementTuning.MaxRunSpeed, Is.Not.EqualTo(11.25f));
                Assert.That(PlayerPrefs.GetInt(MovementProfileSwitcher.PlayerPrefsKey), Is.EqualTo(2), "chosen index is persisted across restart");
            }
            finally
            {
                if (previousPreference < 0) PlayerPrefs.DeleteKey(MovementProfileSwitcher.PlayerPrefsKey);
                else PlayerPrefs.SetInt(MovementProfileSwitcher.PlayerPrefsKey, previousPreference);
                PlayerPrefs.Save();
                Object.Destroy(player);
                Object.Destroy(ground);
            }
        }
    }
}
