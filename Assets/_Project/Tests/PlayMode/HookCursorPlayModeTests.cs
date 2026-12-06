using System.Collections;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class HookCursorPlayModeTests
    {
        GameObject menuObject;

        [UnityTest]
        public IEnumerator SystemCursorShowsDuringPauseAndHidesOnResume()
        {
            var previousVisible = Cursor.visible;
            var previousScale = Time.timeScale;
            menuObject = new GameObject("PauseMenuCursorTest");
            var menu = menuObject.AddComponent<PauseMenu>();
            Assert.That(Cursor.visible, Is.False);
            menu.Pause();
            Assert.That(Cursor.visible, Is.True);
            menu.Resume();
            Assert.That(Cursor.visible, Is.False);
            Object.Destroy(menuObject);
            menuObject = null;
            Cursor.visible = previousVisible;
            Time.timeScale = previousScale;
            yield return null;
        }

        [TearDown]
        public void Cleanup()
        {
            if (menuObject != null) Object.Destroy(menuObject);
            Cursor.visible = true;
            Time.timeScale = 1f;
        }
    }
}
