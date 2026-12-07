using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Enemies
{
    /// <summary>Spitter'ın yeni yay atışı ayarlarını prefab'a güvenle aktarır.</summary>
    public static class EnemyAiPolishFactory
    {
        const string SpitterPrefabPath = "Assets/_Project/Prefabs/Enemies/Spitter.prefab";
        const string SpitterDefinitionPath = "Assets/_Project/Data/Enemies/EnemyDef_Spitter.asset";
        static readonly string[] NormalDefinitionPaths =
        {
            "Assets/_Project/Data/Enemies/EnemyDef_Walker.asset",
            "Assets/_Project/Data/Enemies/EnemyDef_Flyer.asset",
            "Assets/_Project/Data/Enemies/EnemyDef_Spitter.asset"
        };

        [MenuItem("Tools/Necrosword/Content/Dusman AI Cilasi")]
        public static void BuildAll()
        {
            for (int i = 0; i < NormalDefinitionPaths.Length; i++)
            {
                EnemyDefinition definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(NormalDefinitionPaths[i]);
                if (definition == null) continue;
                float telegraphDuration = Mathf.Max(.35f, definition.telegraphDuration);
                if (!Mathf.Approximately(telegraphDuration, definition.telegraphDuration))
                {
                    definition.telegraphDuration = telegraphDuration;
                    EditorUtility.SetDirty(definition);
                }
            }
            AssetDatabase.SaveAssets();

            BuildSpitter();
        }

        public static void BuildSpitter()
        {
            EnemyDefinition definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(SpitterDefinitionPath);
            if (definition == null)
            {
                Debug.LogError("Spitter tanımı bulunamadı.");
                return;
            }

            if (definition.projectile != null)
            {
                definition.projectile.groundLayers = definition.groundLayers;
                EditorUtility.SetDirty(definition.projectile);
            }
            EditorUtility.SetDirty(definition);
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

                PrefabUtility.SaveAsPrefabAsset(root, SpitterPrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("Spitter tanımı ve mermi katman maskesi kaydedildi.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
