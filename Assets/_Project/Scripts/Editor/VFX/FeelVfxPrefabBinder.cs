using System;
using Game.Enemies;
using Game.Player;
using Game.VFX;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.VFX
{
    /// <summary>Oyuncu ve düşman prefab'larına oyun hissi bileşenlerini bağlar.</summary>
    public static class FeelVfxPrefabBinder
    {
        const string TuningPath = "Assets/_Project/Data/Tuning/FeelVfxTuning.asset";
        const string PlayerPath = "Assets/_Project/Prefabs/Player.prefab";
        const string PlayerRigPath = "Assets/_Project/Prefabs/PlayerRig.prefab";
        const string EnemyFolder = "Assets/_Project/Prefabs/Enemies";

        public static void Apply()
        {
            FeelVfxTuning tuning = AssetDatabase.LoadAssetAtPath<FeelVfxTuning>(TuningPath);
            if (tuning == null)
            {
                FeelVfxFactory.CreateTuning();
                tuning = AssetDatabase.LoadAssetAtPath<FeelVfxTuning>(TuningPath);
            }
            if (tuning == null)
            {
                Debug.LogError("[FeelVfxPrefabBinder] FeelVfxTuning oluşturulamadı.");
                return;
            }

            bool playerFound = ApplyPlayer(PlayerPath, tuning);
            playerFound |= ApplyPlayer(PlayerRigPath, tuning);
            if (!playerFound)
                Debug.LogError("[FeelVfxPrefabBinder] PlayerMotor içeren Player.prefab veya PlayerRig.prefab bulunamadı.");

            string[] enemyGuids = AssetDatabase.FindAssets("t:Prefab", new[] { EnemyFolder });
            foreach (string guid in enemyGuids)
                ApplyEnemy(AssetDatabase.GUIDToAssetPath(guid), tuning);

            AssetDatabase.SaveAssets();
        }

        static bool ApplyPlayer(string path, FeelVfxTuning tuning)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            if (contents == null) return false;
            try
            {
                PlayerMotor motor = contents.GetComponentInChildren<PlayerMotor>(true);
                if (motor == null) return false;
                PlayerFeelVfx effect = contents.GetComponentInChildren<PlayerFeelVfx>(true);
                bool changed = false;
                if (effect == null)
                {
                    effect = motor.gameObject.AddComponent<PlayerFeelVfx>();
                    changed = true;
                }
                changed |= BindTuning(effect, tuning);
                if (changed) PrefabUtility.SaveAsPrefabAsset(contents, path);
                return true;
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }

        static void ApplyEnemy(string path, FeelVfxTuning tuning)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            if (contents == null) return;
            try
            {
                EnemyHealth health = contents.GetComponentInChildren<EnemyHealth>(true);
                if (health == null) return;
                EnemyDeathVfx effect = contents.GetComponentInChildren<EnemyDeathVfx>(true);
                bool changed = false;
                if (effect == null)
                {
                    effect = health.gameObject.AddComponent<EnemyDeathVfx>();
                    changed = true;
                }
                changed |= BindTuning(effect, tuning);
                if (changed) PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }

        static bool BindTuning(Component component, FeelVfxTuning tuning)
        {
            var serialized = new SerializedObject(component);
            SerializedProperty property = serialized.FindProperty("tuning");
            if (property == null || property.objectReferenceValue == tuning) return false;
            property.objectReferenceValue = tuning;
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(component);
            return true;
        }
    }
}
