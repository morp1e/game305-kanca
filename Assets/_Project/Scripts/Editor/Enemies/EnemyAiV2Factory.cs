using UnityEditor;
using UnityEngine;
using Game.Enemies;

namespace Game.Editor.Enemies
{
    /// <summary>Var olan düşman tanımlarına v2 alanlarını editör serializer'ı ile yazar.</summary>
    public static class EnemyAiV2Factory
    {
        const string MigrationLabel = "game305.enemy-ai-v2.migrated.1";
        const string FlyerMigrationLabel = "game305.enemy-ai-v2.flyer-follow.2";
        const string FlyerLeashMigrationLabel = "game305.enemy-ai-v2.flyer-leash.1";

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
            if (definition == null) return;

            string[] existingLabels = AssetDatabase.GetLabels(definition);
            bool migrated = System.Array.IndexOf(existingLabels, MigrationLabel) >= 0;
            if (migrated && name != "Flyer") return;

            if (initializeDefaults && !migrated)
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
            else if (name == "Walker" && !migrated) definition.rearDetectionRadius = 4f;

            if (name == "Flyer" && System.Array.IndexOf(existingLabels, FlyerMigrationLabel) < 0)
            {
                if (definition.flyerFollowSideOffset <= 0f) definition.flyerFollowSideOffset = 2f;
                if (definition.flyerFollowHeight <= 0f) definition.flyerFollowHeight = 2.5f;
                if (definition.flyerFollowArrivalTolerance <= 0f) definition.flyerFollowArrivalTolerance = .3f;
                if (definition.flyerFollowSideHysteresis <= 0f) definition.flyerFollowSideHysteresis = .75f;
                if (definition.flyerFollowRetryInterval <= 0f) definition.flyerFollowRetryInterval = .5f;
                if (definition.flyerFollowBlockedTimeout <= 0f) definition.flyerFollowBlockedTimeout = 2f;
                if (Mathf.Approximately(definition.loseGrace, .5f)) definition.loseGrace = definition.memoryDuration;
                if (Mathf.Approximately(definition.stuckTime, 1f)) definition.stuckTime = 3f;
                System.Array.Resize(ref existingLabels, existingLabels.Length + 1);
                existingLabels[existingLabels.Length - 1] = FlyerMigrationLabel;
                AssetDatabase.SetLabels(definition, existingLabels);
            }

            if (name == "Flyer" && System.Array.IndexOf(existingLabels, FlyerLeashMigrationLabel) < 0)
            {
                if (Mathf.Approximately(definition.leashDistance, 10f)) definition.leashDistance = 14f;
                System.Array.Resize(ref existingLabels, existingLabels.Length + 1);
                existingLabels[existingLabels.Length - 1] = FlyerLeashMigrationLabel;
                AssetDatabase.SetLabels(definition, existingLabels);
            }

            if (!migrated)
            {
                string[] labels = AssetDatabase.GetLabels(definition);
                System.Array.Resize(ref labels, labels.Length + 1);
                labels[labels.Length - 1] = MigrationLabel;
                AssetDatabase.SetLabels(definition, labels);
            }
            EditorUtility.SetDirty(definition);
        }
    }
}
