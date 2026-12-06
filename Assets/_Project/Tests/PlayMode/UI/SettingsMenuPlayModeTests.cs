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

        [UnityTest]
        public IEnumerator ReduceFlashingToggleWritesAccessibilityPreference()
        {
            PlayerPrefs.DeleteKey(SettingsLogic.ReduceFlashingKey);
            var root = new GameObject("Settings", typeof(RectTransform));
            root.SetActive(false);
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            var flashingObject = new GameObject("ReduceFlashing", typeof(RectTransform), typeof(Toggle));
            flashingObject.transform.SetParent(panel.transform, false);
            var toggle = flashingObject.GetComponent<Toggle>();
            var settings = root.AddComponent<SettingsMenu>();
            typeof(SettingsMenu).GetField("panel", Private).SetValue(settings, panel);
            typeof(SettingsMenu).GetField("reduceFlashing", Private).SetValue(settings, toggle);
            root.SetActive(true);
            yield return null;

            toggle.isOn = true;
            Assert.That(PlayerPrefs.GetInt("a11y.reduceFlashing", 0), Is.EqualTo(1));
            Object.Destroy(root);
            yield return null;
        }
    }
}
