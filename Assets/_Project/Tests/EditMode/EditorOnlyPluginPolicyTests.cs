using Game.Editor.Import;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests.EditMode
{
    public class EditorOnlyPluginPolicyTests
    {
        [Test]
        public void RoslynDlls_AreEditorOnly()
        {
            if (!AssetDatabase.IsValidFolder(EditorOnlyPluginPolicy.Folder)) Assert.Ignore("Roslyn klasörü yok.");
            int checkedCount = 0;
            foreach (string guid in AssetDatabase.FindAssets(string.Empty, new[] { EditorOnlyPluginPolicy.Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!EditorOnlyPluginPolicy.IsEditorOnlyPath(path)) continue;
                var plugin = AssetImporter.GetAtPath(path) as PluginImporter;
                Assert.That(plugin, Is.Not.Null, path);
                Assert.That(EditorOnlyPluginPolicy.IsEditorOnly(plugin), Is.True, path + " oyuncu build'ine giriyor");
                Assert.That(plugin.GetCompatibleWithPlatform(BuildTarget.StandaloneOSX), Is.False, path);
                checkedCount++;
            }
            Assert.That(checkedCount, Is.GreaterThan(0));
        }
    }
}
