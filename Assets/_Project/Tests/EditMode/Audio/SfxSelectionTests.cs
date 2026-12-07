using System;
using Game.Audio;
using NUnit.Framework;

namespace Game.Tests.Audio
{
    public class SfxSelectionTests
    {
        [Test]
        public void VariantDoesNotRepeatImmediately()
        {
            var random = new Random(41);
            int previous = -1;
            for (int i = 0; i < 100; i++)
            {
                int next = SfxSelection.PickVariant(4, previous, random);
                Assert.That(next, Is.InRange(0, 3));
                Assert.That(next, Is.Not.EqualTo(previous));
                previous = next;
            }
        }

        [Test]
        public void RepeatIntervalBlocksEarlyEvent()
        {
            Assert.That(SfxSelection.CanPlay(2.09f, 2f, 0.1f), Is.False);
            Assert.That(SfxSelection.CanPlay(2.1f, 2f, 0.1f), Is.True);
        }

        [Test]
        public void ShieldHintUsesCooldownAndChapterLimit()
        {
            Assert.That(SfxSelection.CanSpeakShieldHint(0f, float.NegativeInfinity, 0, 20f, 3), Is.True);
            Assert.That(SfxSelection.CanSpeakShieldHint(19f, 0f, 1, 20f, 3), Is.False);
            Assert.That(SfxSelection.CanSpeakShieldHint(20f, 0f, 1, 20f, 3), Is.True);
            Assert.That(SfxSelection.CanSpeakShieldHint(80f, 60f, 3, 20f, 3), Is.False);
        }

        [Test]
        public void LibraryCoversSprintEvents()
        {
            var library = UnityEngine.Resources.Load<SfxLibrary>("Audio/SfxLibrary");
            Assert.That(library, Is.Not.Null, "Tools/Necrosword/Content/Build All Content kutuphaneyi olusturur.");
            string[] expected = { "hook_throw", "hook_stick_stone", "hook_deflect_metal", "hook_deflect_wood", "hook_pull", "hook_retract", "sword_swing", "sword_hit_flesh", "sword_hit_shield", "sword_hit_stone", "footstep_stone", "jump", "land_soft", "land_heavy", "player_hurt", "player_death", "enemy_hurt", "brute_telegraph", "boss_slam", "shockwave_rumble", "shield_bash", "ui_select", "ui_back" };
            foreach (string eventName in expected)
            {
                var entry = library.Find(eventName);
                Assert.That(entry, Is.Not.Null, eventName);
                Assert.That(entry.clips, Is.Not.Empty, eventName);
            }
        }

        [TestCase(1f, 0f)]
        [TestCase(0.5f, -6.0206f)]
        [TestCase(0f, -80f)]
        public void VolumeConvertsLinearSliderToMixerDecibels(float value, float expected)
        {
            Assert.That(SfxPlayer.VolumeToDecibels(value), Is.EqualTo(expected).Within(0.001f));
        }
    }
}
