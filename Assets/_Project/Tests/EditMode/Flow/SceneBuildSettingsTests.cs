using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests.Flow
{
    public sealed class SceneBuildSettingsTests
    {
        [TestCase("Title", "Assets/_Project/Scenes/Menus/Title.unity")]
        [TestCase("Level_01", "Assets/_Project/Scenes/Levels/Level_01.unity")]
        [TestCase("End", "Assets/_Project/Scenes/Menus/End.unity")]
        public void FlowScene_IsEnabledInBuildSettingsAndAssetExists(string sceneName, string scenePath)
        {
            EditorBuildSettingsScene entry = EditorBuildSettings.scenes
                .FirstOrDefault(scene => scene.path == scenePath);

            Assert.That(entry, Is.Not.Null, $"{sceneName} build listesinde yok.");
            Assert.That(entry.enabled, Is.True, $"{sceneName} build listesinde etkin değil.");
            Assert.That(File.Exists(scenePath), Is.True, $"{sceneName} sahne dosyası yok.");
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath), Is.Not.Null,
                $"{sceneName} sahnesi AssetDatabase tarafından yüklenemedi.");
        }
    }
}
