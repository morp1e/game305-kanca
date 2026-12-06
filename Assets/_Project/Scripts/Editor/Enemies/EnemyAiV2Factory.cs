using UnityEditor;
using UnityEngine;
using Game.Enemies;

namespace Game.Editor.Enemies
{
    /// <summary>Var olan düşman tanımlarına v2 alanlarını editör serializer'ı ile yazar.</summary>
    public static class EnemyAiV2Factory
    {
        const string MigrationLabel = "game305.enemy-ai-v2.migrated.1";

        [MenuItem("Tools/Kanca/Dusman AI v2 Ayarlarini Yaz")]
        public static void ConfigureDefinitions()
        {
            foreach (string name in new[] { "Walker", "Brute", "Flyer", "Spitter" })
            {
                string path = $"Assets/_Project/Data/Enemies/EnemyDef_{name}.asset";
                EnemyDefinition definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
                if (definition == null) continue;
                EnsureMigrated(name, definition, false);
                EditorUtility.SetDirty(definition);
            }
            string settingsPath = "Assets/_Project/Data/Enemies/EnemyDebugSettings.asset";
            if (AssetDatabase.LoadAssetAtPath<EnemyDebugSettings>(settingsPath) == null)
            {
                EnemyDebugSettings settings = ScriptableObject.CreateInstance<EnemyDebugSettings>();
                AssetDatabase.CreateAsset(settings, settingsPath);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        /// <summary>Eski tanıma v2 başlangıç ayarlarını yalnız bir defa yazar; sonrasında asset kaynağıdır.</summary>
        public static void EnsureMigrated(string name, EnemyDefinition definition, bool initializeDefaults)
        {
            if (definition == null || System.Array.IndexOf(AssetDatabase.GetLabels(definition), MigrationLabel) >= 0) return;

            if (initializeDefaults)
            {
                definition.minPatrolSegment = 1f;
                definition.patrolEndDwell = .6f;
                definition.minTurnInterval = 1f;
                definition.stationaryPatrolRangeThreshold = .05f;
                definition.patrolProbeStep = .2f;
                definition.patrolArrivalEpsilon = .06f;
                definition.patrolGroundProbeDistance = .5f;
                definition.patrolWallProbeDistance = .2f;
                definition.patrolWallInset = .03f;
                definition.patrolGroundInset = .05f;
                definition.probeMinWidth = .08f;
                definition.probeWidthRatio = .1f;
                definition.probeHeight = .02f;
                definition.reprobeInterval = .4f;
                definition.rearDetectionRadius = name == "Walker" ? 4f : Mathf.Min(2f, definition.detectionRadius);
                definition.reactionDelay = .08f;
                definition.loseGrace = .5f;
                definition.memoryDuration = 3f;
                definition.leashDistance = 10f;
                definition.reengageCooldown = .75f;
                definition.stuckTime = 1f;
                definition.stuckMinProgress = .1f;
                definition.attackTokenCost = name == "Brute" ? 2 : 1;
                definition.turnAroundDelay = name == "Brute" ? .35f : 0f;
                definition.flyerCastSkin = .02f;
                definition.flyerReturnBlockedTimeout = .75f;
                definition.groundLayers = LayerMask.GetMask("Ground");
            }
            else if (name == "Walker") definition.rearDetectionRadius = 4f;

            string[] labels = AssetDatabase.GetLabels(definition);
            System.Array.Resize(ref labels, labels.Length + 1);
            labels[labels.Length - 1] = MigrationLabel;
            AssetDatabase.SetLabels(definition, labels);
            EditorUtility.SetDirty(definition);
        }
    }
}
