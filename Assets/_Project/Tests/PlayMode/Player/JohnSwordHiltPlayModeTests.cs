#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using Game.Combat;
using Game.Hook;
using Game.Input;
using Game.Player;
using Game.Visual;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.Player
{
    public sealed class JohnSwordHiltPlayModeTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        const string PrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        GameObject spawnedPlayer;
        GameObject comboTarget, testFloor;
        TrainingDummyTuning testDummyTuning;

        [UnityTearDown]
        public IEnumerator DestroySpawnedPlayer()
        {
            if (comboTarget != null) Object.Destroy(comboTarget);
            if (testFloor != null) Object.Destroy(testFloor);
            if (spawnedPlayer != null)
                Object.Destroy(spawnedPlayer);
            spawnedPlayer = null;
            comboTarget = testFloor = null;
            if (testDummyTuning != null) Object.Destroy(testDummyTuning);
            testDummyTuning = null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator RealJohnPrefabBuffersThreeHitsAndPlaysMatchingClips()
        {
            GameObject player = SpawnPlayer();
            PlayerMotor motor = player.GetComponent<PlayerMotor>();
            PlayerInputReader input = player.GetComponent<PlayerInputReader>();
            SwordAttack attack = player.GetComponent<SwordAttack>();
            PlayerAnimDriver driver = player.GetComponentInChildren<PlayerAnimDriver>(true);
            motor.ExternalControl = true;
            player.transform.position = Vector2.zero;

            Collider2D playerCollider = player.GetComponent<Collider2D>();
            Assert.That(playerCollider, Is.Not.Null, "Player prefab collider");
            testFloor = new GameObject("ComboTestFloor") { layer = LayerMask.NameToLayer("Ground") };
            BoxCollider2D floorCollider = testFloor.AddComponent<BoxCollider2D>();
            floorCollider.size = new Vector2(30f, .2f);
            float floorTop = playerCollider.bounds.min.y + .005f;
            testFloor.transform.position = new Vector2(0f, floorTop - .1f);

            testDummyTuning = ScriptableObject.CreateInstance<TrainingDummyTuning>();
            testDummyTuning.maxHealth = 20f;
            comboTarget = new GameObject("ComboHitProbe") { layer = LayerMask.NameToLayer("Enemy") };
            comboTarget.transform.position = player.transform.position;
            BoxCollider2D targetCollider = comboTarget.AddComponent<BoxCollider2D>();
            targetCollider.size = Vector2.one;
            TrainingDummy dummy = comboTarget.AddComponent<TrainingDummy>();
            SetField(dummy, "tuning", testDummyTuning);
            Physics2D.SyncTransforms();

            for (int i = 0; i < 12 && !motor.IsGrounded; i++) yield return new WaitForFixedUpdate();
            Assert.That(motor.IsGrounded, Is.True, "actual Player prefab must be grounded for its ground combo clips");

            var hitSteps = new System.Collections.Generic.List<int>();
            var hitClips = new System.Collections.Generic.List<string>();
            attack.HitOccurred += (point, direction, killed) =>
            {
                hitSteps.Add(attack.CurrentStep);
                hitClips.Add((string)typeof(PlayerAnimDriver).GetField("attackClip", Private).GetValue(driver));
                Assert.That(attack.IsSlashActive, Is.True, "damage must happen inside active HIT frame");
            };
            SwordTuning tuning = (SwordTuning)typeof(SwordAttack).GetField("tuning", Private).GetValue(attack);
            input.SetPointerWorldOverride(player.transform.position + Vector3.right * 5f);
            input.TriggerAttackForTest();
            bool queuedSecond = false, queuedThird = false;
            for (int i = 0; i < 260 && hitSteps.Count < 3; i++)
            {
                yield return new WaitForFixedUpdate();
                if (attack.IsSwinging && attack.TryGetCurrentHitbox(out Vector2 start, out Vector2 tip, out _, true))
                    comboTarget.transform.position = (start + tip) * .5f;
                float currentActiveEnd = tuning.groundComboSteps[attack.CurrentStep].windup + tuning.groundComboSteps[attack.CurrentStep].active;
                if (!queuedSecond && attack.IsSwinging && attack.CurrentStep == 0 && attack.AttackElapsed > currentActiveEnd + .01f)
                { input.TriggerAttackForTest(); queuedSecond = true; }
                if (!queuedThird && attack.IsSwinging && attack.CurrentStep == 1 && attack.AttackElapsed > currentActiveEnd + .01f)
                { input.TriggerAttackForTest(); queuedThird = true; }
            }
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, hitSteps);
            CollectionAssert.AreEqual(new[] { "attack_1", "attack_2", "attack_3" }, hitClips);
            Assert.That(dummy.Health, Is.EqualTo(16f).Within(.01f), "first two HIT frames apply one damage and finisher applies two");
        }

        [UnityTest]
        public IEnumerator AttackSocketUsesV2AtlasFrameInsteadOfLegacyCoordinate()
        {
            GameObject player = SpawnPlayer();
            var rig = player.GetComponent<PlayerArmRig>();
            var driver = player.GetComponentInChildren<PlayerAnimDriver>(true);
            driver.enabled = false;
            var anim = player.GetComponentInChildren<SpriteAnimPlayer>(true);
            var body = anim.GetComponent<SpriteRenderer>();
            anim.enabled = false;
            var clip = FindClip(anim, "attack_1");
            body.sprite = clip.frames[0];
            SetField(driver, "attackClip", "attack_1");
            yield return new WaitForFixedUpdate();
            Invoke(driver, "ApplySwordHandPose");
            rig.ApplyCurrentSpriteSockets();
            AssertSocket(rig, body, SourceFrame(clip.frames[0]), "sword_grip", rig.SwordHandTip.position);
        }

        [UnityTest]
        public IEnumerator RealJohnPrefabTracksEveryRequestedAnimationSocketAndMirrorsLeft()
        {
            GameObject player = SpawnPlayer();
            var rig = player.GetComponent<PlayerArmRig>();
            var driver = player.GetComponentInChildren<PlayerAnimDriver>(true);
            driver.enabled = false;
            var anim = player.GetComponentInChildren<SpriteAnimPlayer>(true);
            var body = anim.GetComponent<SpriteRenderer>();
            anim.enabled = false;
            Assert.That(rig.SocketSet, Is.Not.Null);

            string[] names = { "idle", "run_start", "run", "jump", "fall", "land", "wall_slide", "hurt", "death", "pull", "pull_hold", "air", "attack_1", "attack_2", "attack_3", "air_attack" };
            foreach (string name in names)
            {
                SpriteAnimClip clip = FindClip(anim, name);
                Assert.That(clip, Is.Not.Null, "Prefab animation clip " + name);
                SetField(driver, "attackClip", name.StartsWith("attack_") || name == "air_attack" ? name : null);
                for (int i = 0; i < clip.frames.Length; i++)
                {
                    body.sprite = clip.frames[i];
                    body.flipX = false;
                    yield return new WaitForFixedUpdate();
                    if (name.StartsWith("attack_") || name == "air_attack") Invoke(driver, "ApplySwordHandPose");
                    rig.ApplyCurrentSpriteSockets();
                    int frame = SourceFrame(clip.frames[i]);
                    AssertSocket(rig, body, frame, "hook_hand", rig.HookHandTip.position, name);
                    AssertSocket(rig, body, frame, "sword_grip", rig.SwordHandTip.position, name);

                    body.flipX = true;
                    rig.ApplyCurrentSpriteSockets();
                    AssertSocket(rig, body, frame, "hook_hand", rig.HookHandTip.position, name + " flipped");
                    AssertSocket(rig, body, frame, "sword_grip", rig.SwordHandTip.position, name + " flipped");
                    body.flipX = false;
                }
            }
        }

        [UnityTest]
        public IEnumerator HookAimOriginUsesCurrentV2HookHandSocket()
        {
            GameObject player = SpawnPlayer();
            PlayerArmRig rig = player.GetComponent<PlayerArmRig>();
            var feedback = player.GetComponent<Game.Feedback.HookFeedback>();
            var anim = player.GetComponentInChildren<SpriteAnimPlayer>(true);
            anim.enabled = false;
            SpriteAnimClip clip = FindClip(anim, "pull");
            anim.GetComponent<SpriteRenderer>().sprite = clip.frames[0];
            yield return new WaitForFixedUpdate();
            rig.ApplyCurrentSpriteSockets();
            Vector3 origin = (Vector3)typeof(Game.Feedback.HookFeedback).GetMethod("AimOrigin", Private).Invoke(feedback, null);
            Assert.That(Vector2.Distance(origin, rig.HookHandTip.position), Is.LessThan(0.0001f),
                "Aim line origin must be the current v2 hook_hand socket.");
        }

        [UnityTest]
        public IEnumerator PullVisualLeansAlongRopeAndReturnsUprightWhenReleased()
        {
            GameObject player = SpawnPlayer();
            PlayerMotor motor = player.GetComponent<PlayerMotor>();
            PlayerRigTuning tuning = player.GetComponent<PlayerArmRig>().Tuning;
            PlayerAnimDriver driver = player.GetComponentInChildren<PlayerAnimDriver>(true);
            GrappleHook hook = player.GetComponent<GrappleHook>();
            Transform visual = driver.transform;
            driver.enabled = false;
            var body = player.GetComponentInChildren<SpriteRenderer>(true);

            SetHookState(hook, HookState.Pulling);
            SetHookPoint(hook, motor.Position + Vector2.right);
            float smoothTime = tuning.pullPoseSmoothTime;
            try
            {
                tuning.pullPoseSmoothTime = 0f;
                typeof(PlayerAnimDriver).GetMethod("ApplyPullVisualPose", Private)
                    .Invoke(driver, new object[] { 1f });
                SpriteSocketSet sockets = player.GetComponent<PlayerArmRig>().SocketSet;
                float spriteLean = 0f;
                if (PlayerAnimDriver.TrySourceFrameIndex(body.sprite.name, out int frame))
                    sockets.TryGetSpriteLeanDegrees(frame, out spriteLean);
                float forwardLean = PlayerAnimDriver.PullRootLean(Vector2.right,
                    player.GetComponent<PlayerArmRig>().Facing, spriteLean, tuning.maxPullLeanDegrees);
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(-forwardLean, visual.localEulerAngles.z)), Is.LessThan(0.1f),
                    "V2 root rotation must cancel the frame's drawn lean to align with a horizontal rope.");

                SetHookState(hook, HookState.InHand);
                typeof(PlayerAnimDriver).GetMethod("ApplyPullVisualPose", Private)
                    .Invoke(driver, new object[] { 1f });
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(0f, visual.localEulerAngles.z)), Is.LessThan(0.1f),
                    "Visual must return upright after the hook is released.");
            }
            finally
            {
                tuning.pullPoseSmoothTime = smoothTime;
            }
            yield return null;
        }

        GameObject SpawnPlayer()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            LogAssert.Expect(LogType.Error,
                "[GrappleHook] tuning, input, body, hookVisual ve aimCamera atanmalı; kanca çalışmayacak.");
            GameObject player = Object.Instantiate(prefab);
            spawnedPlayer = player;
            player.GetComponent<Game.Hook.GrappleHook>().enabled = false;
            return player;
        }

        static void AssertSocket(PlayerArmRig rig, SpriteRenderer body, int frame, string socket, Vector3 actual, string label = "")
        {
            Assert.That(rig.SocketSet.TryGetWorldPosition(frame, socket, body.sprite, body.transform, body.flipX,
                out Vector3 expected), Is.True, $"{label} {socket} frame {frame} missing");
            Assert.That(Vector2.Distance(actual, expected), Is.LessThanOrEqualTo(1f / 16f + 0.0001f),
                $"{label} {socket} frame {frame}, delta px={Vector2.Distance(actual, expected) * 16f:F3}");
        }

        static int SourceFrame(Sprite sprite) => PlayerAnimDriver.TrySourceFrameIndex(sprite.name, out int frame) ? frame : -1;

        static SpriteAnimClip FindClip(SpriteAnimPlayer anim, string name)
        {
            SpriteAnimSet set = (SpriteAnimSet)typeof(SpriteAnimPlayer).GetField("set", Private).GetValue(anim);
            return set != null ? set.Find(name) : null;
        }

        static void SetField(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
        static void Invoke(object target, string name) => target.GetType().GetMethod(name, Private).Invoke(target, null);
        static void SetHookState(GrappleHook hook, HookState state) =>
            typeof(GrappleHook).GetProperty(nameof(GrappleHook.State)).GetSetMethod(true).Invoke(hook, new object[] { state });
        static void SetHookPoint(GrappleHook hook, Vector2 point) =>
            typeof(GrappleHook).GetProperty(nameof(GrappleHook.ActivePoint)).GetSetMethod(true).Invoke(hook, new object[] { point });
    }
}
#endif
