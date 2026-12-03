using System;
using System.Reflection;
using Game.Dialogue;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public class DialogueFrequencyTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        const string SwordLinesPath = "Assets/_Project/Data/Dialogue/SwordLines.asset";
        SwordLineSet set;
        GameObject voiceObject;
        [SetUp] public void SetUp() => set = ScriptableObject.CreateInstance<SwordLineSet>();
        [TearDown] public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(set);
            if (voiceObject != null) UnityEngine.Object.DestroyImmediate(voiceObject);
        }

        static SwordLineSet.CueLines Cue(SwordCue cue, SwordCueGroup group, float chance = 1f, float cooldown = 0f, int repeats = 0) =>
            new SwordLineSet.CueLines { cue = cue, group = group, chance = chance, cooldown = cooldown, maxRepeats = repeats, lines = new[] { cue.ToString() } };
        void SetCues(params SwordLineSet.CueLines[] cues) => typeof(SwordLineSet).GetField("cues", Private).SetValue(set, cues);

        [Test] public void CombatGroup_CannotSelectTwiceWithinTwentySeconds()
        {
            SetCues(Cue(SwordCue.HitLanded, SwordCueGroup.Combat), Cue(SwordCue.SwingMissed, SwordCueGroup.Combat));
            var selector = new LineSelector(() => 0f);
            Assert.That(selector.Select(set, SwordCue.HitLanded, 10f), Is.Not.Null);
            Assert.That(selector.Select(set, SwordCue.SwingMissed, 29.99f), Is.Null);
            Assert.That(selector.Select(set, SwordCue.SwingMissed, 30f), Is.Not.Null);
        }

        [Test] public void HookGroup_CannotSelectTwiceWithinThirtySeconds()
        {
            SetCues(Cue(SwordCue.Stick, SwordCueGroup.Hook), Cue(SwordCue.Miss, SwordCueGroup.Hook));
            var selector = new LineSelector(() => 0f);
            Assert.That(selector.Select(set, SwordCue.Stick, 1f), Is.Not.Null);
            Assert.That(selector.Select(set, SwordCue.Miss, 30.99f), Is.Null);
            Assert.That(selector.Select(set, SwordCue.Miss, 31f), Is.Not.Null);
        }

        [Test] public void GlobalCooldown_IsSixSeconds()
        {
            set.globalCooldown = 6f;
            SetCues(Cue(SwordCue.Death, SwordCueGroup.None), Cue(SwordCue.Respawn, SwordCueGroup.None));
            var selector = new LineSelector(() => 0f);
            Assert.That(selector.Select(set, SwordCue.Death, 1f), Is.Not.Null);
            Assert.That(selector.Select(set, SwordCue.Respawn, 6.99f), Is.Null);
            Assert.That(selector.Select(set, SwordCue.Respawn, 7f), Is.Not.Null);
        }

        [Test] public void OneTimeEvent_BypassesGlobalCooldown()
        {
            set.globalCooldown = 6f;
            SetCues(Cue(SwordCue.Death, SwordCueGroup.None), Cue(SwordCue.FirstBrute, SwordCueGroup.None, 1f, 0f, 1));
            var selector = new LineSelector(() => 0f);
            Assert.That(selector.Select(set, SwordCue.Death, 1f), Is.Not.Null);
            Assert.That(selector.Select(set, SwordCue.FirstBrute, 2f, true), Is.Not.Null);
        }

        [TestCase(SwordCue.FirstThrow)]
        [TestCase(SwordCue.FirstBrute)]
        [TestCase(SwordCue.FirstBanshee)]
        [TestCase(SwordCue.FirstBloodAcolyte)]
        [TestCase(SwordCue.FirstBreakableWall)]
        [TestCase(SwordCue.FirstLaunchSuccess)]
        [TestCase(SwordCue.BossEntrance)]
        [TestCase(SwordCue.BossSecondPhase)]
        [TestCase(SwordCue.BossDefeated)]
        public void OneTimeCue_RealSwordLinesAssetCannotSelectTwice(SwordCue cue)
        {
            var realSet = AssetDatabase.LoadAssetAtPath<SwordLineSet>(SwordLinesPath);
            Assert.That(realSet, Is.Not.Null);
            var selector = new LineSelector(() => 0f);

            Assert.That(selector.Select(realSet, cue, 1f, true), Is.Not.Null, $"{cue} should be available on first request.");
            Assert.That(selector.Select(realSet, cue, 2f, true), Is.Null, $"{cue} should be exhausted after its first selection.");
        }

        [Test] public void Idle_DoesNotSpeakBefore45SecondsThenWaitsThrough89Seconds()
        {
            var voice = CreateVoiceWithRealLines();
            var selector = GetSelector(voice);

            TickIdle(voice, 44.9f);
            Assert.That(IdleSelectionCount(selector), Is.Zero);
            TickIdle(voice, 0.1f);
            Assert.That(IdleSelectionCount(selector), Is.EqualTo(1));

            TickIdle(voice, 89f);
            Assert.That(IdleSelectionCount(selector), Is.EqualTo(1));
        }

        [Test] public void Idle_MovementResetsTheFortyFiveSecondTimer()
        {
            var voice = CreateVoiceWithRealLines();
            var selector = GetSelector(voice);

            TickIdle(voice, 30f);
            voiceObject.transform.position += Vector3.right * 0.02f;
            TickIdle(voice, 0.01f);
            TickIdle(voice, 44.9f);
            Assert.That(IdleSelectionCount(selector), Is.Zero);
            TickIdle(voice, 0.1f);
            Assert.That(IdleSelectionCount(selector), Is.EqualTo(1));
        }

        SwordVoice CreateVoiceWithRealLines()
        {
            voiceObject = new GameObject("SwordVoice idle test");
            var voice = voiceObject.AddComponent<SwordVoice>();
            typeof(SwordVoice).GetField("lines", Private).SetValue(voice, AssetDatabase.LoadAssetAtPath<SwordLineSet>(SwordLinesPath));
            typeof(SwordVoice).GetField("player", Private).SetValue(voice, voiceObject.transform);
            typeof(SwordVoice).GetField("selector", Private).SetValue(voice, new LineSelector(() => 0f));
            return voice;
        }

        static LineSelector GetSelector(SwordVoice voice) => (LineSelector)typeof(SwordVoice).GetField("selector", Private).GetValue(voice);

        static int IdleSelectionCount(LineSelector selector)
        {
            var counts = (System.Collections.Generic.Dictionary<SwordCue, int>)typeof(LineSelector)
                .GetField("cueCounts", Private).GetValue(selector);
            return counts.TryGetValue(SwordCue.Idle, out var count) ? count : 0;
        }

        static void TickIdle(SwordVoice voice, float seconds) => typeof(SwordVoice)
            .GetMethod("UpdateIdle", Private).Invoke(voice, new object[] { seconds });

        [Test] public void Death_CueCooldownBlocksSecondDeathBeforeFortyFiveSeconds()
        {
            SetCues(Cue(SwordCue.Death, SwordCueGroup.None, 1f, 45f));
            var selector = new LineSelector(() => 0f);
            Assert.That(selector.Select(set, SwordCue.Death, 1f), Is.Not.Null);
            Assert.That(selector.Select(set, SwordCue.Death, 45.99f, true), Is.Null);
            Assert.That(selector.Select(set, SwordCue.Death, 46f, true), Is.Not.Null);
        }

        [Test] public void MultipleTargetsInSameSwing_OnlyEvaluateCombatChanceOnce()
        {
            SetCues(Cue(SwordCue.HitLanded, SwordCueGroup.Combat));
            int rolls = 0;
            var selector = new LineSelector(() => { rolls++; return 0f; });
            Assert.That(selector.Select(set, SwordCue.HitLanded, 1f), Is.Not.Null);
            Assert.That(selector.Select(set, SwordCue.HitLanded, 1f), Is.Null);
            Assert.That(rolls, Is.EqualTo(2), "Only the first target should consume chance and line rolls.");
        }

        [Test] public void SubtitleDuration_ClampsBothLimits()
        {
            var settings = set.Subtitles;
            Assert.That(NeroSubtitleBar.GetDuration(settings, 0), Is.EqualTo(2f));
            Assert.That(NeroSubtitleBar.GetDuration(settings, 100), Is.EqualTo(4.5f));
            Assert.That(NeroSubtitleBar.GetDuration(settings, 20), Is.EqualTo(2.3f).Within(0.001f));
        }

        [Test] public void CueLinesWithoutGroupField_LoadWithSafeNoneDefault()
        {
            var legacyJson = "{\"cue\":1,\"lines\":[\"legacy\"],\"chance\":1,\"cooldown\":0,\"priority\":0,\"maxRepeats\":0}";
            var legacy = JsonUtility.FromJson<SwordLineSet.CueLines>(legacyJson);
            Assert.That(legacy.group, Is.EqualTo(SwordCueGroup.None));
            SetCues(legacy);
            Assert.That(new LineSelector(() => 0f).Select(set, SwordCue.Stick, 1f), Is.Not.Null);
        }
    }
}
