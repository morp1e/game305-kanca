using System.Collections;
using System.Reflection;
using Game.Settings;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Tests.UI
{
    public sealed class SettingsMenuPlayModeTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator ChangingSlider_UpdatesPlayerPrefs()
        {
            PlayerPrefs.DeleteKey(SettingsLogic.MasterKey);
            var root = new GameObject("Settings", typeof(RectTransform));
            root.SetActive(false);
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            var sliderObject = new GameObject("Master", typeof(RectTransform), typeof(Slider));
            sliderObject.transform.SetParent(panel.transform, false);
            var slider = sliderObject.GetComponent<Slider>();
            var settings = root.AddComponent<SettingsMenu>();
            typeof(SettingsMenu).GetField("panel", Private).SetValue(settings, panel);
            typeof(SettingsMenu).GetField("master", Private).SetValue(settings, slider);
            root.SetActive(true);
            yield return null;

            slider.value = 0.37f;
            Assert.That(PlayerPrefs.GetFloat(SettingsLogic.MasterKey, -1f), Is.EqualTo(0.37f).Within(0.01f));
            Object.Destroy(root);
            yield return null;
        }
    }
}
