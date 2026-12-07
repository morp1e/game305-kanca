using Game.VFX;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.VFX
{
    /// <summary>VFX ayarını üretir ve seçili oyuncu ya da düşmana bağlar.</summary>
    public static class FeelVfxFactory
    {
        const string TuningPath = "Assets/_Project/Data/Tuning/FeelVfxTuning.asset";
        const string DustPath = "Assets/_Project/Art/VFX/pixel-dust.png";
        const string DeathPath = "Assets/_Project/Art/VFX/pixel-shard.png";

        [MenuItem("Tools/Necrosword/Content/VFX Ayarini Kur")]
        public static void CreateTuning()
        {
            FeelVfxTuning tuning = AssetDatabase.LoadAssetAtPath<FeelVfxTuning>(TuningPath);
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<FeelVfxTuning>();
                AssetDatabase.CreateAsset(tuning, TuningPath);
            }
            ConfigurePixelSprite(DustPath);
            ConfigurePixelSprite(DeathPath);
            tuning.dustSprite = AssetDatabase.LoadAssetAtPath<Sprite>(DustPath);
            tuning.deathSprite = AssetDatabase.LoadAssetAtPath<Sprite>(DeathPath);
            EditorUtility.SetDirty(tuning);
            AssetDatabase.SaveAssets();
            Selection.activeObject = tuning;
        }

        static void ConfigurePixelSprite(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        [MenuItem("Tools/Necrosword/Content/Secili Nesneye Oyuncu VFX Ekle")]
        public static void AddPlayerVfx()
        {
            if (Selection.activeGameObject == null) return;
            EnsureTuning();
            AddAndAssign<PlayerFeelVfx>(Selection.activeGameObject);
        }

        [MenuItem("Tools/Necrosword/Content/Secili Nesneye Dusman Olum VFX Ekle")]
        public static void AddEnemyVfx()
        {
            if (Selection.activeGameObject == null) return;
            EnsureTuning();
            AddAndAssign<EnemyDeathVfx>(Selection.activeGameObject);
        }

        static void EnsureTuning()
        {
            if (AssetDatabase.LoadAssetAtPath<FeelVfxTuning>(TuningPath) == null) CreateTuning();
        }

        static void AddAndAssign<T>(GameObject target) where T : Component
        {
            T component = Undo.AddComponent<T>(target);
            var serialized = new SerializedObject(component);
            SerializedProperty tuning = serialized.FindProperty("tuning");
            if (tuning != null) tuning.objectReferenceValue = AssetDatabase.LoadAssetAtPath<FeelVfxTuning>(TuningPath);
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
        }
    }
}
