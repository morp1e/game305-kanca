using Game.Settings;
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
