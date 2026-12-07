#if UNITY_EDITOR
using System;
using Game.Flow;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor.Tests.Smoke
{
    /// <summary>QA duman testlerinin gerçek sahne ve akış girdilerini denetler.</summary>
    public static class SmokeFactory
    {
        const string TitlePath = "Assets/_Project/Scenes/Menus/Title.unity";
        const string LevelPath = "Assets/_Project/Scenes/Levels/Level_01.unity";
        const string EndPath = "Assets/_Project/Scenes/Menus/End.unity";
        const string CatalogPath = "Assets/_Project/Data/Flow/SceneCatalog.asset";

        [MenuItem("Tools/Necrosword/QA/Duman Testi Girdilerini Denetle")]
        public static void BuildAll()
        {
            ValidateInputs();
            Debug.Log("QA duman testi girdileri hazır.");
        }

        public static void ValidateInputs()
        {
            RequireScene(TitlePath);
            RequireScene(LevelPath);
            RequireScene(EndPath);
            SceneCatalog catalog = AssetDatabase.LoadAssetAtPath<SceneCatalog>(CatalogPath);
            if (catalog == null) throw new InvalidOperationException("SceneCatalog bulunamadı: " + CatalogPath);
            if (catalog.FirstLevel != "Level_01" || catalog.endScene != "End" || catalog.titleScene != "Title")
                throw new InvalidOperationException("SceneCatalog sırası Title → Level_01 → End beklentisiyle uyuşmuyor.");
            RequireEnabledScene(TitlePath);
            RequireEnabledScene(LevelPath);
            RequireEnabledScene(EndPath);
        }

        static void RequireScene(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                throw new InvalidOperationException("Duman testi sahnesi bulunamadı: " + path);
        }

        static void RequireEnabledScene(string path)
        {
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
                if (scene.enabled && scene.path == path) return;
            throw new InvalidOperationException("Sahne Build Settings'te etkin değil: " + path);
        }
    }
}
#endif
