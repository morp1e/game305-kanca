using UnityEditor;
using UnityEngine;
using Game.Enemies;

namespace Game.Editor.Enemies
{
    /// <summary>Düşman tanımlarını serileştirilmiş şema sürümleri arasında taşır.</summary>
    public static class EnemyAiV2Factory
    {
        const int CurrentSchemaVersion = 3;
        static readonly string[] LegacyMigrationLabels =
        {
            "game305.enemy-ai-v2.migrated.1",
            "game305.enemy-ai-v2.flyer-follow.1",
            "game305.enemy-ai-v2.flyer-follow.2",
            "game305.enemy-ai-v2.flyer-leash.1"
        };

        [MenuItem("Tools/Necrosword/Content/Dusman AI v2 Ayarlarini Yaz")]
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

        /// <summary>Eski asset'leri adım adım taşır. Etiketler yalnız eski projelerden temizlenir.</summary>
        public static void EnsureMigrated(string name, EnemyDefinition definition, bool initializeDefaults)
        {
            if (definition == null) return;
            RemoveLegacyLabels(definition);
            while (definition.schemaVersion < CurrentSchemaVersion)
            {
                switch (definition.schemaVersion)
                {
                    case 0: MigrateV0ToV1(name, definition); break;
                    case 1: MigrateV1ToV2(name, definition); break;
                    case 2: MigrateV2ToV3(name, definition); break;
                    default: throw new System.InvalidOperationException($"Bilinmeyen EnemyDefinition şema sürümü: {definition.schemaVersion}");
                }
            }
            EditorUtility.SetDirty(definition);
        }

        static void MigrateV0ToV1(string name, EnemyDefinition d)
        {
            SetIfUnset(ref d.minPatrolSegment, 1f);
            SetIfUnset(ref d.patrolEndDwell, .6f);
            SetIfUnset(ref d.minTurnInterval, 1f);
            SetIfUnset(ref d.stationaryPatrolRangeThreshold, .05f);
            SetIfUnset(ref d.patrolProbeStep, .2f);
            SetIfUnset(ref d.patrolArrivalEpsilon, .06f);
            SetIfUnset(ref d.patrolGroundProbeDistance, .5f);
            SetIfUnset(ref d.patrolWallProbeDistance, .2f);
            SetIfUnset(ref d.patrolWallInset, .03f);
            SetIfUnset(ref d.patrolGroundInset, .05f);
            SetIfUnset(ref d.probeMinWidth, .08f);
            SetIfUnset(ref d.probeWidthRatio, .1f);
            SetIfUnset(ref d.probeHeight, .02f);
            SetIfUnset(ref d.reprobeInterval, .4f);
            SetIfUnset(ref d.rearDetectionRadius, name == "Walker" ? 4f : Mathf.Min(2f, d.detectionRadius));
            SetIfUnset(ref d.reactionDelay, .08f);
            SetIfUnset(ref d.loseGrace, .5f);
            SetIfUnset(ref d.memoryDuration, 3f);
            if (Mathf.Approximately(d.leashDistance, 10f)) d.leashDistance = name == "Flyer" ? 14f : 10f;
            SetIfUnset(ref d.reengageCooldown, .75f);
            SetIfUnset(ref d.stuckTime, 1f);
            SetIfUnset(ref d.stuckMinProgress, .1f);
            if (d.attackTokenCost <= 0) d.attackTokenCost = name == "Brute" ? 2 : 1;
            SetIfUnset(ref d.turnAroundDelay, name == "Brute" ? .35f : 0f);
            if (d.groundLayers.value == 0) d.groundLayers = LayerMask.GetMask("Ground");
            d.schemaVersion = 1;
        }

        static void MigrateV1ToV2(string name, EnemyDefinition d)
        {
            if (name == "Flyer")
            {
                SetIfUnset(ref d.flyerFollowSideOffset, 2f);
                SetIfUnset(ref d.flyerFollowHeight, 2.5f);
                SetIfUnset(ref d.flyerFollowArrivalTolerance, .3f);
                SetIfUnset(ref d.flyerFollowSideHysteresis, .75f);
                SetIfUnset(ref d.flyerFollowRetryInterval, .5f);
                SetIfUnset(ref d.flyerFollowBlockedTimeout, 2f);
            }
            d.schemaVersion = 2;
        }

        static void MigrateV2ToV3(string name, EnemyDefinition d)
        {
            if (name == "Flyer")
            {
                SetIfUnset(ref d.flyerCastSkin, .02f);
                SetIfUnset(ref d.flyerReturnBlockedTimeout, .75f);
            }
            d.schemaVersion = 3;
        }

        static void SetIfUnset(ref float value, float defaultValue)
        {
            if (Mathf.Approximately(value, 0f)) value = defaultValue;
        }

        static void RemoveLegacyLabels(EnemyDefinition definition)
        {
            string[] labels = AssetDatabase.GetLabels(definition);
            var kept = new System.Collections.Generic.List<string>(labels.Length);
            foreach (string label in labels)
                if (System.Array.IndexOf(LegacyMigrationLabels, label) < 0) kept.Add(label);
            if (kept.Count != labels.Length) AssetDatabase.SetLabels(definition, kept.ToArray());
        }
    }
}
