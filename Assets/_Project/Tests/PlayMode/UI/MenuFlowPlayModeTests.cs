using System.Collections;
using Game.Flow;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests.UI
{
    public sealed class MenuFlowPlayModeTests
    {
        string previousScene;
        float previousScale;

        [SetUp]
        public void CaptureScene()
        {
            previousScene = SceneManager.GetActiveScene().name;
            previousScale = Time.timeScale;
        }

        [UnityTest]
        public IEnumerator TitleStart_LoadsLevel01_AndPauseResumes()
        {
            yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
            var flow = SceneFlow.Ensure();
            flow.StartGame();
            float deadline = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != "Level_01" && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Level_01"));

            var root = new GameObject("PauseMenuTest");
            var pause = root.AddComponent<PauseMenu>();
            pause.Pause();
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            pause.Resume();
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Object.Destroy(root);
        }

        [UnityTearDown]
        public IEnumerator RestoreScene()
        {
            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(previousScene) && SceneManager.GetSceneByName(previousScene).IsValid())
                yield return SceneManager.LoadSceneAsync(previousScene, LoadSceneMode.Single);
            Time.timeScale = previousScale;
        }
    }
}
