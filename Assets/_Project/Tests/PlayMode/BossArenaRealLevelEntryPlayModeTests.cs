using System.Collections;
using System;
using System.IO;
using System.Reflection;
using Game.Core;
using Game.Audio;
using Game.Boss;
using Game.Input;
using Game.Player;
using Game.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public sealed class BossArenaRealLevelEntryPlayModeTests
    {
        const string LevelPath = "Assets/_Project/Scenes/Levels/Level_01.unity";

        [UnityTest]
        public IEnumerator RealPlayerWalkingIntoLevel01ArenaStartsEntireBossPresentation()
        {
            Assert.That(File.Exists(LevelPath), Is.True);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(LevelPath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            PlayerMotor player = Object.FindFirstObjectByType<PlayerMotor>();
            BossArena arena = Object.FindFirstObjectByType<BossArena>();
            Assert.That(player, Is.Not.Null, "Level_01 production PlayerRig was not loaded.");
            Assert.That(arena, Is.Not.Null, "Level_01 boss arena was not loaded.");
            BossBrain boss = arena.GetComponentInChildren<BossBrain>(true);
            Collider2D entry = arena.transform.Find("EntryTrigger")?.GetComponent<Collider2D>();
            Assert.That(boss, Is.Not.Null);
            Assert.That(entry, Is.Not.Null);

            Collider2D playerCollider = player.BodyCollider;
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            PlayerInputReader input = player.GetComponent<PlayerInputReader>();
            Assert.That(input, Is.Not.Null, "Production PlayerInputReader is missing.");
            float groundLevelPlayerY = entry.bounds.min.y + playerCollider.bounds.extents.y + 0.05f;
            Vector2 start = new Vector2(entry.bounds.min.x - playerCollider.bounds.extents.x - 0.2f, groundLevelPlayerY);
            player.ExternalControl = false;
            body.linearVelocity = Vector2.zero;
            body.position = start;
            player.transform.position = start;
            Physics2D.SyncTransforms();
            Assert.That(entry.OverlapPoint(new Vector2(entry.bounds.min.x + 0.05f, groundLevelPlayerY)), Is.True,
                $"Player path does not intersect trigger vertically. entry={entry.bounds}, player={playerCollider.bounds}");

            Debug.Log($"BOSS_REAL_ENTRY start={start} collider={playerCollider.bounds.size} entry={entry.bounds} layer={entry.gameObject.layer}");
            input.SetMoveXOverride(1f);
            float deadline = Time.realtimeSinceStartup + 3f;
            while (boss.State == BossState.Dormant && Time.realtimeSinceStartup < deadline)
                yield return new WaitForFixedUpdate();
            input.SetMoveXOverride(0f);

            Assert.That(boss.State, Is.Not.EqualTo(BossState.Dormant),
                $"Real Player entering from outside did not start the fight. player={player.Position}, trigger={entry.bounds}, start={start}");
            Assert.That(ReadDoors(arena), Is.True, "Arena doors did not close when the fight started.");
            BossHealthBar healthBar = Object.FindFirstObjectByType<BossHealthBar>(FindObjectsInactive.Include);
            Assert.That(healthBar, Is.Not.Null);
            Assert.That(healthBar.IsVisible, Is.True, "Boss name/health bar did not appear.");
            Assert.That(MusicPlayer.Instance, Is.Not.Null);
            float musicDeadline = Time.realtimeSinceStartup + 3f;
            while (MusicPlayer.Instance.CurrentTrack != MusicTrack.Boss && Time.realtimeSinceStartup < musicDeadline)
                yield return null;
            Assert.That(MusicPlayer.Instance.CurrentTrack, Is.EqualTo(MusicTrack.Boss), "Boss music did not start.");

        }

        [UnityTest]
        public IEnumerator ReloadingLevel01WithoutDomainReloadStartsBossOnBothPlayLikeCycles()
        {
            for (int cycle = 1; cycle <= 2; cycle++)
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(LevelPath,
                    new LoadSceneParameters(LoadSceneMode.Single));
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();

                PlayerMotor player = Object.FindFirstObjectByType<PlayerMotor>();
                BossArena arena = Object.FindFirstObjectByType<BossArena>();
                Assert.That(player, Is.Not.Null, $"Cycle {cycle}: production PlayerRig was not loaded.");
                Assert.That(arena, Is.Not.Null, $"Cycle {cycle}: boss arena was not loaded.");
                BossBrain boss = arena.GetComponentInChildren<BossBrain>(true);
                Collider2D entry = arena.transform.Find("EntryTrigger")?.GetComponent<Collider2D>();
                Assert.That(boss, Is.Not.Null);
                Assert.That(boss.State, Is.EqualTo(BossState.Dormant), $"Cycle {cycle}: boss inherited prior state.");
                Assert.That(entry, Is.Not.Null);

                Collider2D playerCollider = player.BodyCollider;
                Rigidbody2D body = player.GetComponent<Rigidbody2D>();
                PlayerInputReader input = player.GetComponent<PlayerInputReader>();
                Assert.That(input, Is.Not.Null);
                Vector2 start = new Vector2(entry.bounds.min.x - playerCollider.bounds.extents.x - 0.2f,
                    entry.bounds.min.y + playerCollider.bounds.extents.y + 0.05f);
                player.ExternalControl = false;
                body.linearVelocity = Vector2.zero;
                body.position = start;
                player.transform.position = start;
                Physics2D.SyncTransforms();
                input.SetMoveXOverride(1f);

                float deadline = Time.realtimeSinceStartup + 3f;
                while (boss.State == BossState.Dormant && Time.realtimeSinceStartup < deadline)
                    yield return new WaitForFixedUpdate();
                input.SetMoveXOverride(0f);

                Assert.That(boss.State, Is.Not.EqualTo(BossState.Dormant),
                    $"Cycle {cycle}: real Player failed to start boss from outside trigger at {start}; trigger={entry.bounds}.");
                Assert.That(ReadDoors(arena), Is.True, $"Cycle {cycle}: arena doors remained open.");
                BossHealthBar healthBar = Object.FindFirstObjectByType<BossHealthBar>(FindObjectsInactive.Include);
                Assert.That(healthBar != null && healthBar.IsVisible, Is.True, $"Cycle {cycle}: boss HUD/name did not appear.");

                float musicDeadline = Time.realtimeSinceStartup + 3f;
                while (MusicPlayer.Instance != null && MusicPlayer.Instance.CurrentTrack != MusicTrack.Boss &&
                       Time.realtimeSinceStartup < musicDeadline)
                    yield return null;
                Assert.That(MusicPlayer.Instance, Is.Not.Null, $"Cycle {cycle}: music singleton was not initialized.");
                Assert.That(MusicPlayer.Instance.CurrentTrack, Is.EqualTo(MusicTrack.Boss),
                    $"Cycle {cycle}: boss music did not complete its crossfade.");

                StringEvent started = AssetDatabase.LoadAssetAtPath<StringEvent>(
                    "Assets/_Project/Data/Events/Event_BossFightStarted.asset");
                Assert.That(started, Is.Not.Null);
                AssertNoDestroyedListeners(started, cycle);
                Debug.Log($"BOSS_RELOAD_CYCLE cycle={cycle} state={boss.State} player={player.Position} trigger={entry.bounds}");
            }
        }

        static bool ReadDoors(BossArena arena)
        {
            var field = typeof(BossArena).GetField("doors", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            var doors = (GameObject[])field.GetValue(arena);
            Assert.That(doors, Is.Not.Null.And.Not.Empty);
            foreach (GameObject door in doors)
                if (door == null || !door.activeInHierarchy) return false;
            return true;
        }

        static void AssertNoDestroyedListeners(StringEvent channel, int cycle)
        {
            FieldInfo listenersField = typeof(StringEvent).GetField("listeners", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(listenersField, Is.Not.Null);
            Delegate listeners = listenersField.GetValue(channel) as Delegate;
            if (listeners == null) return;
            foreach (Delegate listener in listeners.GetInvocationList())
                if (listener.Target is UnityEngine.Object unityTarget)
                    Assert.That(unityTarget != null, Is.True,
                        $"Cycle {cycle}: {listener.Method.DeclaringType?.Name}.{listener.Method.Name} remains on the event channel after its Unity object was destroyed.");
        }

        [UnityTearDown]
        public IEnumerator UnloadLevel()
        {
            Scene level = SceneManager.GetSceneByPath(LevelPath);
            if (!level.IsValid() || !level.isLoaded) yield break;
            SceneManager.SetActiveScene(SceneManager.CreateScene("AfterBossArenaEntryTest"));
            yield return SceneManager.UnloadSceneAsync(level);
        }
    }
}
