using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Import
{
    /// <summary>
    /// MCP'nin Roslyn derleyicisi (Assets/Plugins/Roslyn) yalnız Editor'de çalışır; oyuncu build'ine girerse
    /// ~12 MB ölü ağırlık taşır. Yeni içe aktarmada ayarı uygular, içerik kurucusu ise .meta'ya yazdırır.
    /// </summary>
    public sealed class EditorOnlyPluginPolicy : AssetPostprocessor
    {
        public const string Folder = "Assets/Plugins/Roslyn";

        static readonly BuildTarget[] PlayerTargets =
        {
            BuildTarget.StandaloneOSX, BuildTarget.StandaloneWindows, BuildTarget.StandaloneWindows64,
            BuildTarget.StandaloneLinux64, BuildTarget.WebGL, BuildTarget.iOS, BuildTarget.Android
        };

        public static bool IsEditorOnlyPath(string assetPath) =>
            assetPath.Replace('\\', '/').StartsWith(Folder + "/") && assetPath.EndsWith(".dll");

        void OnPreprocessAsset()
        {
            if (assetImporter is PluginImporter plugin && IsEditorOnlyPath(assetPath) && !IsEditorOnly(plugin))
                Apply(plugin);
        }

        public static bool IsEditorOnly(PluginImporter plugin)
        {
            if (plugin.GetCompatibleWithAnyPlatform() || !plugin.GetCompatibleWithEditor()) return false;
            foreach (BuildTarget target in PlayerTargets)
                if (plugin.GetCompatibleWithPlatform(target)) return false;
            return true;
        }

        public static void Apply(PluginImporter plugin)
        {
            plugin.SetCompatibleWithAnyPlatform(false);
            plugin.SetCompatibleWithEditor(true);
            foreach (BuildTarget target in PlayerTargets) plugin.SetCompatibleWithPlatform(target, false);
        }

        /// <summary>İçerik kurucusu adımı: klasördeki her DLL'i yalnız Editor yapar ve .meta'yı kaydeder.</summary>
        [MenuItem("Tools/Necrosword/Setup/Roslyn Yalniz Editor")]
        public static void ApplyAll()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) return;
            foreach (string guid in AssetDatabase.FindAssets(string.Empty, new[] { Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!IsEditorOnlyPath(path)) continue;
                if (AssetImporter.GetAtPath(path) is not PluginImporter plugin) continue;
                if (IsEditorOnly(plugin)) continue;
                Apply(plugin);
                plugin.SaveAndReimport();
                Debug.Log("[EditorOnlyPluginPolicy] Yalnız Editor: " + Path.GetFileName(path));
            }
        }
    }
}
