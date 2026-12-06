using System.Collections;
using System.Text.RegularExpressions;
using Game.Boss;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class BossArenaEntryPlayModeTests
    {
        [UnityTest]
        public IEnumerator PlayerEnteringRealBossArenaStartsTheFight()
        {
            LogAssert.Expect(LogType.Exception, new Regex("Arial\\.ttf is no longer a valid built in font.*"));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Bosses/BossArena_KalkanliAgir.prefab");
            Assert.That(prefab, Is.Not.Null, "Real Kalkanli Agir arena prefab is missing");
            GameObject arenaRoot = Object.Instantiate(prefab);
            GameObject player = null;
            try
            {
                BossArena arena = arenaRoot.GetComponent<BossArena>();
                BossBrain boss = arenaRoot.GetComponentInChildren<BossBrain>();
                Collider2D entry = arenaRoot.transform.Find("EntryTrigger").GetComponent<Collider2D>();
                Assert.That(arena, Is.Not.Null);
                Assert.That(boss, Is.Not.Null);
                Assert.That(entry, Is.Not.Null);
                Assert.That(boss.State, Is.EqualTo(BossState.Dormant));

                player = new GameObject("TriggerTestPlayer") { layer = LayerMask.NameToLayer("Player") };
                var body = player.AddComponent<Rigidbody2D>();
                body.gravityScale = 0f;
                player.AddComponent<CapsuleCollider2D>();
                player.transform.position = entry.bounds.center;
                Physics2D.SyncTransforms();

                for (int i = 0; i < 4 && boss.State == BossState.Dormant; i++) yield return new WaitForFixedUpdate();
                Assert.That(boss.State, Is.Not.EqualTo(BossState.Dormant), "Entering the arena did not start its real boss");
            }
            finally
            {
                if (player != null) Object.Destroy(player);
                if (arenaRoot != null) Object.Destroy(arenaRoot);
            }
        }
    }
}
