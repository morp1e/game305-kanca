using Game.Settings;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.UI
{
    public sealed class SettingsLogicTests
    {
        [SetUp]
        public void ClearPrefs()
        {
            PlayerPrefs.DeleteKey(SettingsLogic.MasterKey);
            PlayerPrefs.DeleteKey(SettingsLogic.MusicKey);
            PlayerPrefs.DeleteKey(SettingsLogic.SfxKey);
        }

        [Test]
        public void Volume_SaveAndLoad_ClampsToSupportedRange()
        {
            SettingsLogic.SaveFloat(SettingsLogic.MasterKey, 1.4f);
            Assert.That(SettingsLogic.LoadFloat(SettingsLogic.MasterKey, 0f), Is.EqualTo(1f));
            SettingsLogic.SaveFloat(SettingsLogic.MusicKey, -0.2f);
            Assert.That(SettingsLogic.LoadFloat(SettingsLogic.MusicKey, 1f), Is.EqualTo(0f));
        }

        [Test]
        public void IntegerScaleOptionsAreWholeNumbersThatFitScreen()
        {
            var options = IntegerScaleSettings.GetOptions(1920, 1080);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, options);
            foreach (int scale in options)
            {
                Assert.That(IntegerScaleSettings.BaseWidth * scale, Is.LessThanOrEqualTo(1920));
                Assert.That(IntegerScaleSettings.BaseHeight * scale, Is.LessThanOrEqualTo(1080));
            }
            CollectionAssert.AreEqual(new[] { 1, 2 }, IntegerScaleSettings.GetOptions(1280, 720));
        }

        [TestCase(0, -1, 4, 3)]
        [TestCase(3, 1, 4, 0)]
        [TestCase(2, -5, 4, 1)]
        [TestCase(0, 1, 0, -1)]
        public void MenuSelection_WrapsAndHandlesEmptyMenu(int current, int delta, int count, int expected)
        {
            Assert.That(SettingsLogic.MoveSelection(current, delta, count), Is.EqualTo(expected));
        }
    }
}
