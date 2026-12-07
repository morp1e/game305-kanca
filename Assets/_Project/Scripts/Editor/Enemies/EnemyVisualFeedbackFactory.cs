#if UNITY_EDITOR
using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Enemies
{
    /// <summary>Düşman animatörlerine görsel vuruş geri bildirimi ekler.</summary>
    public static class EnemyVisualFeedbackFactory
    {
        const string EnemyPrefabFolder = "Assets/_Project/Prefabs/Enemies";
        const string TuningFolder = "Assets/_Project/Data/Tuning";
        const string TuningPath = TuningFolder + "/EnemyVisualFeedbackTuning.asset";

        [MenuItem("Tools/Necrosword/Content/Dusman Vurus Hissi Kur")]
        public static void BuildAll()
        {
            EnemyVisualFeedbackTuning tuning = AssetDatabase.LoadAssetAtPath<EnemyVisualFeedbackTuning>(TuningPath);
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<EnemyVisualFeedbackTuning>();
                AssetDatabase.CreateAsset(tuning, TuningPath);
            }
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { EnemyPrefabFolder });
            int updated = 0;
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;
                try
                {
                    EnemyAnimator animator = root.GetComponentInChildren<EnemyAnimator>(true);
                    if (animator == null) continue;
                    EnemyVisualFeedback feedback = animator.GetComponent<EnemyVisualFeedback>();
                    bool changed = false;
                    if (feedback == null)
                    {
                        feedback = animator.gameObject.AddComponent<EnemyVisualFeedback>();
                        changed = true;
                    }
                    SerializedObject serialized = new SerializedObject(feedback);
                    SerializedProperty tuningProperty = serialized.FindProperty("tuning");
                    if (tuningProperty.objectReferenceValue != tuning)
                    {
                        tuningProperty.objectReferenceValue = tuning;
                        serialized.ApplyModifiedPropertiesWithoutUndo();
                        changed = true;
                    }
                    if (changed)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        updated++;
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[EnemyVisualFeedbackFactory] Güncellenen düşman prefabı: " + updated);
        }
    }
}
#endif
