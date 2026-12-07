#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Game.Combat;
using Game.Input;
using Game.Player;
using Game.Visual;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.Player
{
    public sealed class GroundComboCadencePlayModeTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        const string PrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        const string CaptureDirectory = "/Users/morp1e/Documents/Morp1eOS/📥 000-Inbox/Dump/john-v2-entegrasyon-2026-12-06/ekran-saldiri/kombo";
        GameObject player, floor, target;
        TrainingDummyTuning dummyTuning;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (player != null) Object.Destroy(player);
            if (floor != null) Object.Destroy(floor);
            if (target != null) Object.Destroy(target);
            if (dummyTuning != null) Object.Destroy(dummyTuning);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MashAt120MillisecondsChainsAndRestartsAfterFinisherLock()
        {
            yield return RunCadence("mash-0.12", .12f, 7, new[] { 0, 1, 2, 0 }, true);
        }

        [UnityTest]
        public IEnumerator RhythmAt300MillisecondsChainsThreeSteps()
        {
            yield return RunCadence("rhythm-0.30", .30f, 3, new[] { 0, 1, 2 }, false);
        }

        [UnityTest]
        public IEnumerator RhythmAt600MillisecondsChainsInsideLinger()
        {
            yield return RunCadence("rhythm-0.60", .60f, 3, new[] { 0, 1, 2 }, false);
        }

        [UnityTest]
        public IEnumerator PressesSeparatedBy1200MillisecondsRestartAtStepOne()
        {
            yield return RunCadence("spaced-1.20", 1.20f, 2, new[] { 0, 0 }, false);
        }

        [UnityTest]
        public IEnumerator OneHeldPressDoesNotRepeat()
        {
            yield return Setup(false);
            PlayerInputReader input = player.GetComponent<PlayerInputReader>();
            SwordAttack attack = player.GetComponent<SwordAttack>();
            var steps = new List<int>();
            attack.SlashStarted += (step, _, _, _, _, _, _) => steps.Add(step);
            input.TriggerAttackForTest();
            for (int i = 0; i < 100; i++) yield return new WaitForFixedUpdate();
            LogTimeline("held-single", attack, player.GetComponentInChildren<PlayerAnimDriver>(true), 0);
            CollectionAssert.AreEqual(new[] { 0 }, steps, "one press event while held must produce one attack");
        }

        IEnumerator RunCadence(string label, float interval, int presses, int[] expected, bool capture)
        {
            yield return Setup(true);
            PlayerInputReader input = player.GetComponent<PlayerInputReader>();
            SwordAttack attack = player.GetComponent<SwordAttack>();
            PlayerAnimDriver driver = player.GetComponentInChildren<PlayerAnimDriver>(true);
            var steps = new List<int>();
            var clips = new List<string>();
            var capturedSteps = new HashSet<int>();
            attack.SlashStarted += (step, _, _, _, _, _, _) =>
            {
                steps.Add(step);
                clips.Add(driver.ActiveClipName);
            };
            attack.HitOccurred += (_, _, _) =>
            {
                Assert.That(attack.IsSlashActive, Is.True, "damage event must be inside an Active frame");
                Assert.That(driver.ActiveClipName, Is.EqualTo("attack_" + (attack.CurrentStep + 1)), "active damage clip must match current step");
            };
            var dummy = target.GetComponent<TrainingDummy>();
            var lastHealth = dummy.Health;
            input.SetPointerWorldOverride(player.transform.position + Vector3.right * 5f);
            input.TriggerAttackForTest();
            var startedAt = Time.realtimeSinceStartupAsDouble;
            double nextPressAt = startedAt + interval;
            double deadline = startedAt + Mathf.Max(3f, interval * presses + 2.5f);
            string priorRow = null;
            while (Time.realtimeSinceStartupAsDouble < deadline && steps.Count < expected.Length)
            {
                yield return new WaitForFixedUpdate();
                if (capture && attack.IsSlashActive && attack.CurrentStep < 3 && capturedSteps.Add(attack.CurrentStep))
                {
                    SpriteRenderer renderer = driver.GetComponent<SpriteRenderer>();
                    Assert.That(renderer, Is.Not.Null);
                    SaveSpriteFrame(renderer.sprite, attack.CurrentStep);
                }
                if (attack.IsSwinging && attack.TryGetCurrentHitbox(out Vector2 start, out Vector2 tip, out _, true))
                    target.transform.position = (start + tip) * .5f;
                if (Time.realtimeSinceStartupAsDouble >= nextPressAt && steps.Count < presses)
                {
                    input.TriggerAttackForTest();
                    nextPressAt += interval;
                }
                float damage = lastHealth - dummy.Health;
                if (Mathf.Abs(damage) > .0001f) lastHealth = dummy.Health;
                string clip = driver.ActiveClipName ?? "-";
                string stateRow = $"state={attack.State} step={attack.CurrentStep + 1} clip={clip} damage={(damage > 0f ? damage : 0f):F2}";
                if (stateRow != priorRow || damage > .0001f)
                {
                    string row = $"t={Time.realtimeSinceStartupAsDouble - startedAt:F3} {stateRow}";
                    Debug.Log("[ComboTimeline:" + label + "] " + row, attack);
                    priorRow = stateRow;
                }
            }
            for (int i = 0; i < 40 && steps.Count < expected.Length; i++) yield return new WaitForFixedUpdate();
            Assert.That(steps.ToArray(), Is.EqualTo(expected), label + " step sequence");
            for (int i = 0; i < clips.Count; i++)
                Assert.That(clips[i], Is.EqualTo("attack_" + (steps[i] + 1)), label + " step clip");
            if (target != null)
                Assert.That(dummy.Health, Is.LessThan(20f), label + " Active frames must produce damage");
            if (capture) CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, capturedSteps, "sequential 1-2-3 captures");
        }

        IEnumerator Setup(bool withTarget)
        {
            LogAssert.Expect(LogType.Error, "[GrappleHook] tuning, input, body, hookVisual ve aimCamera atanmalı; kanca çalışmayacak.");
            player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            player.transform.position = Vector2.zero;
            player.GetComponent<PlayerMotor>().ExternalControl = true;
            Collider2D playerCollider = player.GetComponent<Collider2D>();
            floor = new GameObject("ComboCadenceFloor") { layer = LayerMask.NameToLayer("Ground") };
            BoxCollider2D floorCollider = floor.AddComponent<BoxCollider2D>();
            floorCollider.size = new Vector2(30f, .2f);
            floor.transform.position = new Vector2(0f, playerCollider.bounds.min.y - .095f);
            if (withTarget)
            {
                dummyTuning = ScriptableObject.CreateInstance<TrainingDummyTuning>();
                dummyTuning.maxHealth = 20f;
                target = new GameObject("ComboCadenceTarget") { layer = LayerMask.NameToLayer("Enemy") };
                target.AddComponent<BoxCollider2D>().size = Vector2.one;
                TrainingDummy dummy = target.AddComponent<TrainingDummy>();
                typeof(TrainingDummy).GetField("tuning", Private).SetValue(dummy, dummyTuning);
            }
            Physics2D.SyncTransforms();
            PlayerMotor motor = player.GetComponent<PlayerMotor>();
            for (int i = 0; i < 30 && !motor.IsGrounded; i++) yield return new WaitForFixedUpdate();
            Assert.That(motor.IsGrounded, Is.True, "actual Player prefab must be grounded before cadence input");
            yield return new WaitForFixedUpdate();
        }

        static void LogTimeline(string label, SwordAttack attack, PlayerAnimDriver driver, float damage)
        {
            Debug.Log($"[ComboTimeline:{label}] t={Time.realtimeSinceStartupAsDouble:F3} state={attack.State} step={attack.CurrentStep + 1} clip={driver.ActiveClipName ?? "-"} damage={damage:F2}", attack);
        }

        static void SaveSpriteFrame(Sprite sprite, int step)
        {
            Assert.That(sprite, Is.Not.Null, "active clip sprite frame");
            string texturePath = AssetDatabase.GetAssetPath(sprite.texture);
            string sourcePath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", texturePath));
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var cropped = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(source.LoadImage(File.ReadAllBytes(sourcePath)), Is.True, "load source sprite texture");
                Rect rect = sprite.textureRect;
                int x = Mathf.RoundToInt(rect.x), y = Mathf.RoundToInt(rect.y);
                int width = Mathf.RoundToInt(rect.width), height = Mathf.RoundToInt(rect.height);
                cropped.Reinitialize(width, height, TextureFormat.RGBA32, false);
                cropped.SetPixels(source.GetPixels(x, y, width, height));
                cropped.Apply(false, false);
                Directory.CreateDirectory(CaptureDirectory);
                File.WriteAllBytes(Path.Combine(CaptureDirectory, "combo-" + (step + 1) + "-hit-frame.png"), cropped.EncodeToPNG());
            }
            finally
            {
                Object.Destroy(source);
                Object.Destroy(cropped);
            }
        }
    }
}
#endif
