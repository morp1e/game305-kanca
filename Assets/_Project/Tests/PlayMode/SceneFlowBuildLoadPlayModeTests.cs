using System.Collections;
using System.Collections.Generic;
using Game.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests.Flow
{
    public sealed class SceneFlowBuildLoadPlayModeTests
    {
        static readonly string[] FlowScenes = { "Title", "Level_01", "End" };
        readonly HashSet<int> initiallyLoadedSceneHandles = new HashSet<int>();
        SceneFlow previousFlow;

        [SetUp]
        public void CapturePlayModeState()
        {
            previousFlow = SceneFlow.Instance;
            initiallyLoadedSceneHandles.Clear();
            for (int index = 0; index < SceneManager.sceneCount; index++)
                initiallyLoadedSceneHandles.Add(SceneManager.GetSceneAt(index).handle);
        }

        [UnityTest]
        public IEnumerator FlowScenes_LoadAdditivelyFromBuildSettings()
        {
            foreach (string sceneName in FlowScenes)
            {
                AsyncOperation load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
                Assert.That(load, Is.Not.Null, $"{sceneName} build listesinden yüklenemedi.");
                yield return load;

                Scene loaded = SceneManager.GetSceneByName(sceneName);
                Assert.That(loaded.IsValid() && loaded.isLoaded, Is.True, $"{sceneName} yüklenmedi.");

                AsyncOperation unload = SceneManager.UnloadSceneAsync(loaded);
                Assert.That(unload, Is.Not.Null, $"{sceneName} boşaltılamadı.");
                yield return unload;
            }
        }

        [UnityTearDown]
        public IEnumerator RestorePlayModeState()
        {
            for (int index = SceneManager.sceneCount - 1; index >= 0; index--)
            {
                Scene scene = SceneManager.GetSceneAt(index);
                if (!scene.isLoaded || initiallyLoadedSceneHandles.Contains(scene.handle)) continue;
                if (System.Array.IndexOf(FlowScenes, scene.name) < 0) continue;
                AsyncOperation unload = SceneManager.UnloadSceneAsync(scene);
                if (unload != null) yield return unload;
            }

            if (previousFlow == null && SceneFlow.Instance != null)
            {
                Object.Destroy(SceneFlow.Instance.gameObject);
                yield return null;
            }
        }
    }
}
