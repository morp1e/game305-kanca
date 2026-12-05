using Game.Enemies;
using NUnit.Framework;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Game.Tests
{
    public class EnemyDefinitionTests
    {
        [Test]
        public void WalkerAndSpitterTuningDefaultsMatchFormerBrainDefaults()
        {
            EnemyDefinition definition = ScriptableObject.CreateInstance<EnemyDefinition>();

            Assert.That(definition.attackRange, Is.EqualTo(4f));
            Assert.That(definition.tooCloseDistance, Is.EqualTo(1.2f));
            Assert.That(definition.chaseSpeedMultiplier, Is.EqualTo(1.3f));
            Assert.That(definition.backstepDuration, Is.EqualTo(.25f));
            Assert.That(definition.backstepSpeed, Is.EqualTo(2f));
            Assert.That(definition.noticeWaitDuration, Is.EqualTo(.15f));
            Assert.That(definition.timingVariation, Is.EqualTo(.2f));
            Assert.That(definition.attackOvershoot, Is.EqualTo(.25f));
            Assert.That(definition.fleeRadius, Is.EqualTo(3f));
            Assert.That(definition.retreatSpeed, Is.EqualTo(2f));
            Assert.That(definition.blinkDistance, Is.EqualTo(5f));
            Assert.That(definition.blinkCooldown, Is.EqualTo(4f));
            Assert.That(definition.blinkPreparationDuration, Is.EqualTo(.25f));
            Assert.That(definition.blinkGroundSearchHeight, Is.EqualTo(6f));
            Assert.That(definition.blinkGroundSearchDepth, Is.EqualTo(12f));
            Assert.That(definition.pushKnockback, Is.EqualTo(8f));
            Assert.That(definition.blinkPreparationColor, Is.EqualTo(new Color(1f, .85f, .25f)));

            Object.DestroyImmediate(definition);
        }

        [Test]
        public void V2DefinitionFieldsSurviveUnityAssetSerialization()
        {
#if UNITY_EDITOR
            const string path = "Assets/_Project/Tests/EditMode/Enemies/EnemyDefinitionRoundTrip_Temp.asset";
            try
            {
                EnemyDefinition definition = ScriptableObject.CreateInstance<EnemyDefinition>();
                definition.detectionRadius = 7f;
                definition.loseTargetRadius = 12f;
                definition.minPatrolSegment = 1.4f;
                definition.groundLayers = LayerMask.GetMask("Ground");
                definition.reengageCooldown = .9f;
                definition.stuckTime = 1.2f;
                definition.stuckMinProgress = .15f;
                definition.attackTokenCost = 2;
                definition.turnAroundDelay = .35f;
                AssetDatabase.CreateAsset(definition, path);
                AssetDatabase.SaveAssets();
                Resources.UnloadAsset(definition);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                EnemyDefinition loaded = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
                Assert.That(loaded, Is.Not.Null);
                Assert.That(loaded.minPatrolSegment, Is.EqualTo(1.4f));
                Assert.That(loaded.groundLayers.value, Is.EqualTo(LayerMask.GetMask("Ground")));
                Assert.That(loaded.loseTargetRadius, Is.EqualTo(12f));
                Assert.That(loaded.reengageCooldown, Is.EqualTo(.9f));
                Assert.That(loaded.stuckTime, Is.EqualTo(1.2f));
                Assert.That(loaded.stuckMinProgress, Is.EqualTo(.15f));
                Assert.That(loaded.attackTokenCost, Is.EqualTo(2));
                Assert.That(loaded.turnAroundDelay, Is.EqualTo(.35f));
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.Refresh();
            }
#else
            Assert.Ignore("Asset round-trip testi Editor gerektirir.");
#endif
        }
    }
}
