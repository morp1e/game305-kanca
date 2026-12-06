using System.Collections;
using System.Text.RegularExpressions;
using Game.Input;
using Game.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class MovementProfileSwitcherPlayModeTests
    {
        const string PrefabPath = "Assets/_Project/Prefabs/PlayerRig.prefab";
        const string ProfileFolder = "Assets/_Project/Data/Tuning/MovementProfiles/";
        const string LegacyPlayerPrefsKey = "Kanca.MovementProfile";
        static readonly string[] ProfileNames = { "Secilen", "Agir", "Orta", "CelesteOrani", "Mevcut" };

        [UnityTest]
        public IEnumerator RealPlayerRigInLevel01UsesSelectedJumpAndProfileSwitchingWorks()
        {
            int previousPreference = PlayerPrefs.GetInt(MovementProfileSwitcher.PlayerPrefsKey, -1);
            int previousLegacyPreference = PlayerPrefs.GetInt(LegacyPlayerPrefsKey, -1);
            bool hadPreviousScene = SceneManager.GetSceneByName("Level_01").isLoaded;
            if (!hadPreviousScene)
            {
                AsyncOperation load = SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Levels/Level_01.unity", LoadSceneMode.Additive);
                while (!load.isDone) yield return null;
            }

            PlayerPrefs.SetInt(LegacyPlayerPrefsKey, 3);
            PlayerPrefs.DeleteKey(MovementProfileSwitcher.PlayerPrefsKey);
            PlayerPrefs.Save();
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(playerPrefab, Is.Not.Null);
            LogAssert.Expect(LogType.Error, new Regex(@"\[GrappleHook\] tuning, input, body, hookVisual ve aimCamera atanmalı"));
            GameObject player = Object.Instantiate(playerPrefab, new Vector3(-100f, 0.9f, 0f), Quaternion.identity);
            var ground = new GameObject("MovementProfileTestGround");
            ground.layer = LayerMask.NameToLayer("Ground");
            ground.transform.position = new Vector3(-100f, -0.5f, 0f);
            ground.AddComponent<BoxCollider2D>().size = new Vector2(30f, 1f);
            Physics2D.SyncTransforms();

            try
            {
                PlayerMotor motor = player.GetComponentInChildren<PlayerMotor>(true);
                PlayerInputReader input = player.GetComponentInChildren<PlayerInputReader>(true);
                MovementProfileSwitcher switcher = player.GetComponentInChildren<MovementProfileSwitcher>(true);
                Assert.That(motor, Is.Not.Null);
                Assert.That(input, Is.Not.Null);
                Assert.That(switcher, Is.Not.Null);
                Assert.That(MovementProfileSwitcher.IsEnabledForBuild(Application.isEditor,
                    Debug.isDebugBuild, Debug.isDebugBuild && !Application.isEditor), Is.True,
                    "profile keyboard controls remain enabled in Editor and Development builds");
                Assert.That(MovementProfileSwitcher.PlayerPrefsKey, Is.EqualTo("Kanca.MovementProfile.v2"));

                yield return new WaitForFixedUpdate();
                PlayerMovementTuning selected = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(ProfileFolder + "Secilen.asset");
                Assert.That(switcher.CurrentProfile, Is.EqualTo(0), "legacy saved profile must not override Seçilen default");
                Assert.That(motor.MovementTuning, Is.SameAs(selected));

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
                    motor.GetComponent<Rigidbody2D>().position = new Vector2(-100f, 0.9f);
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
                    if (i == 0)
                        Assert.That(measuredHeight, Is.EqualTo(4.4f).Within(4.4f * 0.05f), "Seçilen Level_01 PlayerRig jump height");
                    TestContext.WriteLine($"{ProfileNames[i]} real-height={measuredHeight:F3} target={JumpPreviewMath.SimulateHeight(profile.JumpSpeed, profile.Gravity, profile.HalfGravThreshold, profile.MaxFallSpeed, profile.VarJumpTime, profile.CoyoteTime, profile.JumpBufferTime, Time.fixedDeltaTime, true, profile.FallGravityMult):F3} apex-time={elapsed:F3}");

                    input.SetJumpHeldOverride(false);
                    for (int wait = 0; wait < 250 && !motor.IsGrounded; wait++) yield return new WaitForFixedUpdate();
                }

                switcher.SelectProfile(1);
                yield return new WaitForFixedUpdate();
                Assert.That(motor.MovementTuning.MaxRunSpeed, Is.EqualTo(6.25f).Within(0.001f));
                switcher.SelectProfile(2);
                yield return new WaitForFixedUpdate();
                Assert.That(motor.MovementTuning.MaxRunSpeed, Is.EqualTo(8.75f).Within(0.001f));
                Assert.That(motor.MovementTuning.MaxRunSpeed, Is.Not.EqualTo(13.75f));
                Assert.That(PlayerPrefs.GetInt(MovementProfileSwitcher.PlayerPrefsKey), Is.EqualTo(2), "chosen index is persisted across restart");
            }
            finally
            {
                if (previousPreference < 0) PlayerPrefs.DeleteKey(MovementProfileSwitcher.PlayerPrefsKey);
                else PlayerPrefs.SetInt(MovementProfileSwitcher.PlayerPrefsKey, previousPreference);
                if (previousLegacyPreference < 0) PlayerPrefs.DeleteKey(LegacyPlayerPrefsKey);
                else PlayerPrefs.SetInt(LegacyPlayerPrefsKey, previousLegacyPreference);
                PlayerPrefs.Save();
                Object.Destroy(player);
                Object.Destroy(ground);
                if (!hadPreviousScene)
                    SceneManager.UnloadSceneAsync("Level_01");
            }
        }
    }
}
