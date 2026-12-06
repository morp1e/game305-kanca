using Game.Editor.Enemies;
using Game.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public sealed class EnemyAiV2MigrationTests
    {
        const string AssetPath = "Assets/_Project/Tests/EditMode/Enemies/EnemyAiV2Migration_Temp.asset";

        [Test]
        public void NewAssetRunsEverySchemaStepAndDropsLegacyLabels()
        {
            try
            {
                EnemyDefinition definition = ScriptableObject.CreateInstance<EnemyDefinition>();
                definition.detectionRadius = 6f;
                AssetDatabase.CreateAsset(definition, AssetPath);
                AssetDatabase.SetLabels(definition, new[] { "game305.enemy-ai-v2.migrated.1", "designer-note" });
                EnemyAiV2Factory.EnsureMigrated("Flyer", definition, true);

                Assert.That(definition.schemaVersion, Is.EqualTo(3));
                Assert.That(definition.patrolEndDwell, Is.EqualTo(.6f));
                Assert.That(definition.flyerFollowSideOffset, Is.EqualTo(2f));
                Assert.That(definition.flyerFollowHeight, Is.EqualTo(2.5f));
                Assert.That(definition.leashDistance, Is.EqualTo(14f));
                Assert.That(definition.flyerCastSkin, Is.EqualTo(.02f));
                Assert.That(definition.flyerReturnBlockedTimeout, Is.EqualTo(.75f));
                Assert.That(AssetDatabase.GetLabels(definition), Is.EqualTo(new[] { "designer-note" }));
            }
            finally { AssetDatabase.DeleteAsset(AssetPath); }
        }

        [Test]
        public void VersionOneAssetRunsOnlyMissingStepsAndKeepsConfiguredValues()
        {
            try
            {
                EnemyDefinition definition = ScriptableObject.CreateInstance<EnemyDefinition>();
                definition.schemaVersion = 1;
                definition.flyerFollowSideOffset = 3.25f;
                definition.leashDistance = 11f;
                AssetDatabase.CreateAsset(definition, AssetPath);
                EnemyAiV2Factory.EnsureMigrated("Flyer", definition, false);

                Assert.That(definition.schemaVersion, Is.EqualTo(3));
                Assert.That(definition.flyerFollowSideOffset, Is.EqualTo(3.25f));
                Assert.That(definition.flyerFollowHeight, Is.EqualTo(2.5f));
                Assert.That(definition.leashDistance, Is.EqualTo(11f));
            }
            finally { AssetDatabase.DeleteAsset(AssetPath); }
        }

        [Test]
        public void LabelFreeOldAssetMigratesAndConfiguredValuesSurviveRepeatedBuildAll()
        {
            const string walkerPath = "Assets/_Project/Data/Enemies/EnemyDef_Walker.asset";
            EnemyDefinition walker = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(walkerPath);
            float originalDelay = walker.reactionDelay;
            try
            {
                EnemyDefinition definition = ScriptableObject.CreateInstance<EnemyDefinition>();
                definition.detectionRadius = 6f;
                definition.reactionDelay = .23f;
                definition.groundLayers = LayerMask.GetMask("Ground");
                AssetDatabase.CreateAsset(definition, AssetPath);
                Assert.That(AssetDatabase.GetLabels(definition), Is.Empty);
                EnemyAiV2Factory.EnsureMigrated("Brute", definition, true);
                Assert.That(definition.schemaVersion, Is.EqualTo(3));
                Assert.That(definition.reactionDelay, Is.EqualTo(.23f));
                Assert.That(AssetDatabase.GetLabels(definition), Is.Empty);

                walker.schemaVersion = 3;
                walker.reactionDelay = .27f;
                EditorUtility.SetDirty(walker);
                AssetDatabase.SaveAssets();
                EnemyFactory.BuildAll();
                EnemyFactory.BuildAll();
                Resources.UnloadAsset(walker);
                AssetDatabase.ImportAsset(walkerPath, ImportAssetOptions.ForceSynchronousImport);
                walker = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(walkerPath);
                Assert.That(walker.schemaVersion, Is.EqualTo(3));
                Assert.That(walker.reactionDelay, Is.EqualTo(.27f));
            }
            finally
            {
                AssetDatabase.DeleteAsset(AssetPath);
                if (walker != null)
                {
                    walker.reactionDelay = originalDelay;
                    EditorUtility.SetDirty(walker);
                    AssetDatabase.SaveAssets();
                }
            }
        }
    }
}
