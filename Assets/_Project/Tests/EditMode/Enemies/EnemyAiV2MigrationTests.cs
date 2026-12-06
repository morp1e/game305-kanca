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
        public void EnemyFactoryBuildAllTwicePreservesSerializedDesignerValue()
        {
            const string walkerPath = "Assets/_Project/Data/Enemies/EnemyDef_Walker.asset";
            EnemyDefinition walker = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(walkerPath);
            float originalValue = walker.reactionDelay;
            try
            {
                walker.reactionDelay = .27f;
                EditorUtility.SetDirty(walker);
                AssetDatabase.SaveAssets();
                EnemyFactory.BuildAll();
                EnemyFactory.BuildAll();

                Resources.UnloadAsset(walker);
                AssetDatabase.ImportAsset(walkerPath, ImportAssetOptions.ForceSynchronousImport);
                walker = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(walkerPath);
                Assert.That(walker.reactionDelay, Is.EqualTo(.27f));
                Assert.That(walker.rearDetectionRadius, Is.EqualTo(4f));
            }
            finally
            {
                if (walker != null)
                {
                    walker.reactionDelay = originalValue;
                    EditorUtility.SetDirty(walker);
                    AssetDatabase.SaveAssets();
                }
            }
        }

        [Test]
        public void RepeatedMigrationBuildsPreserveSerializedDesignerValues()
        {
            try
            {
                EnemyDefinition definition = ScriptableObject.CreateInstance<EnemyDefinition>();
                definition.detectionRadius = 6f;
                AssetDatabase.CreateAsset(definition, AssetPath);
                EnemyAiV2Factory.EnsureMigrated("Brute", definition, true);
                definition.rearDetectionRadius = 4.25f;
                definition.reactionDelay = .23f;
                EditorUtility.SetDirty(definition);
                AssetDatabase.SaveAssets();
                Resources.UnloadAsset(definition);
                AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceSynchronousImport);

                for (int i = 0; i < 2; i++)
                {
                    definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetPath);
                    EnemyAiV2Factory.EnsureMigrated("Brute", definition, false);
                    EditorUtility.SetDirty(definition);
                    AssetDatabase.SaveAssets();
                    Resources.UnloadAsset(definition);
                    AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceSynchronousImport);
                }

                definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetPath);
                Assert.That(definition.rearDetectionRadius, Is.EqualTo(4.25f));
                Assert.That(definition.reactionDelay, Is.EqualTo(.23f));
                Assert.That(definition.patrolEndDwell, Is.EqualTo(.6f));
            }
            finally
            {
                AssetDatabase.DeleteAsset(AssetPath);
            }
        }
    }
}
