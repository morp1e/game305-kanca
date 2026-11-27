using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Enemies
{
    /// <summary>Spitter'ın yeni yay atışı ayarlarını prefab'a güvenle aktarır.</summary>
    public static class EnemyAiPolishFactory
    {
        const string SpitterPrefabPath = "Assets/_Project/Prefabs/Enemies/Spitter.prefab";
        static readonly string[] NormalDefinitionPaths =
        {
            "Assets/_Project/Data/Enemies/EnemyDef_Walker.asset",
            "Assets/_Project/Data/Enemies/EnemyDef_Flyer.asset",
            "Assets/_Project/Data/Enemies/EnemyDef_Spitter.asset"
        };

        [MenuItem("Tools/Kanca/Dusman AI Cilasi")]
        public static void BuildAll()
        {
            for (int i = 0; i < NormalDefinitionPaths.Length; i++)
            {
                EnemyDefinition definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(NormalDefinitionPaths[i]);
                if (definition == null) continue;
                definition.telegraphDuration = Mathf.Max(.35f, definition.telegraphDuration);
                EditorUtility.SetDirty(definition);
            }
            AssetDatabase.SaveAssets();

            GameObject root = PrefabUtility.LoadPrefabContents(SpitterPrefabPath);
            try
            {
                SpitterBrain brain = root.GetComponent<SpitterBrain>();
                if (brain == null)
                {
                    Debug.LogError("Spitter prefab'ında SpitterBrain bulunamadı.");
                    return;
                }

                SerializedObject serialized = new SerializedObject(brain);
                serialized.FindProperty("projectileCount").intValue = 3;
                serialized.FindProperty("projectileSpreadDegrees").floatValue = 16f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, SpitterPrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("Spitter yay atışı ayarları prefab'a aktarıldı.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
