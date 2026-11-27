using Game.Enemies;
using Game.Editor.VFX;
using Game.Player;
using Game.VFX;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.VFX
{
    public class FeelVfxPrefabBinderTests
    {
        const string PlayerPath = "Assets/_Project/Prefabs/Player.prefab";
        const string PlayerRigPath = "Assets/_Project/Prefabs/PlayerRig.prefab";

        [Test]
        public void Apply_BindsOneEffectAndTuningToActorPrefabs_Idempotently()
        {
            FeelVfxPrefabBinder.Apply();
            FeelVfxTuning tuning = AssetDatabase.LoadAssetAtPath<FeelVfxTuning>(
                "Assets/_Project/Data/Tuning/FeelVfxTuning.asset");
            Assert.That(tuning, Is.Not.Null);

            AssertPlayerBinding(tuning);
            AssertEnemyBindings(tuning);

            FeelVfxPrefabBinder.Apply();

            AssertPlayerBinding(tuning);
            AssertEnemyBindings(tuning);
        }

        static void AssertPlayerBinding(FeelVfxTuning tuning)
        {
            int playerCount = 0;
            foreach (string path in new[] { PlayerPath, PlayerRigPath })
            {
                if (!HasPlayerMotor(path)) continue;
                playerCount++;
                GameObject prefab = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    PlayerFeelVfx[] effects = prefab.GetComponentsInChildren<PlayerFeelVfx>(true);
                    Assert.That(effects.Length, Is.EqualTo(1), path);
                    AssertTuning(effects[0], tuning, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(prefab); }
            }
            Assert.That(playerCount, Is.GreaterThan(0));
        }

        static void AssertEnemyBindings(FeelVfxTuning tuning)
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Enemies" });
            int enemyCount = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (prefab.GetComponentInChildren<EnemyHealth>(true) == null) continue;
                    enemyCount++;
                    EnemyDeathVfx[] effects = prefab.GetComponentsInChildren<EnemyDeathVfx>(true);
                    Assert.That(effects.Length, Is.EqualTo(1), path);
                    AssertTuning(effects[0], tuning, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(prefab); }
            }
            Assert.That(enemyCount, Is.GreaterThan(0));
        }

        static bool HasPlayerMotor(string path)
        {
            GameObject prefab = PrefabUtility.LoadPrefabContents(path);
            try { return prefab.GetComponentInChildren<PlayerMotor>(true) != null; }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }

        static void AssertTuning(Component component, FeelVfxTuning tuning, string context)
        {
            var serialized = new SerializedObject(component);
            Assert.That(serialized.FindProperty("tuning").objectReferenceValue, Is.SameAs(tuning), context);
        }
    }
}
