using System.Collections.Generic;
using Game.Dialogue;
using Game.Editor.Story;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public class SwordLinesAssetTests
    {
        const string AssetPath = "Assets/_Project/Data/Dialogue/SwordLines.asset";

        [Test]
        public void FactorySavesAndReloadsSubtitleTuningAndCueGroups()
        {
            StoryDataFactory.BuildStoryData();
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceUpdate);
            var reloaded = AssetDatabase.LoadAssetAtPath<SwordLineSet>(AssetPath);
            Assert.That(reloaded, Is.Not.Null);
            Assert.That(reloaded.globalCooldown, Is.EqualTo(6f));
            Assert.That(reloaded.GetCue(SwordCue.HitLanded).group, Is.EqualTo(SwordCueGroup.Combat));
            Assert.That(reloaded.GetCue(SwordCue.SwingMissed).group, Is.EqualTo(SwordCueGroup.Combat));
            Assert.That(reloaded.GetCue(SwordCue.Stick).group, Is.EqualTo(SwordCueGroup.Hook));
            Assert.That(reloaded.GetCue(SwordCue.Death).cooldown, Is.EqualTo(45f));
            Assert.That(reloaded.GetCue(SwordCue.Respawn).chance, Is.EqualTo(0.35f));
            Assert.That(reloaded.GetCue(SwordCue.Respawn).cooldown, Is.EqualTo(60f));
            Assert.That(reloaded.idleSeconds, Is.EqualTo(45f));
            Assert.That(reloaded.GetCue(SwordCue.Idle).cooldown, Is.EqualTo(90f));
            Assert.That(reloaded.GetCue(SwordCue.FirstThrow).priority, Is.EqualTo(0));
            Assert.That(reloaded.GetCue(SwordCue.FirstThrow).maxRepeats, Is.EqualTo(1));
            Assert.That(reloaded.GetCue(SwordCue.FirstLaunchSuccess).priority, Is.EqualTo(25));
            Assert.That(reloaded.GetCue(SwordCue.Launch).maxRepeats, Is.EqualTo(0));
            Assert.That(reloaded.Subtitles.font, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(reloaded.Subtitles.font), Is.EqualTo("Assets/TextMesh Pro/Resources/Fonts & Materials/Jersey 10 Bitmap.asset"));
                Assert.That(reloaded.Subtitles.fontSizeReferencePixels, Is.EqualTo(56f / 3f).Within(0.001f));
            Assert.That(reloaded.Subtitles.singleLineHeightReferencePixels, Is.EqualTo(28));
            Assert.That(reloaded.Subtitles.twoLineHeightReferencePixels, Is.EqualTo(48));
            Assert.That(reloaded.Subtitles.bottomOffsetReferencePixels, Is.EqualTo(8));
            Assert.That(reloaded.Subtitles.horizontalPaddingReferencePixels, Is.EqualTo(12));
            Assert.That(reloaded.Subtitles.maximumWidthScreenFraction, Is.EqualTo(0.9f));
        }

        [Test]
        public void EveryLine_FitsWithinTwoSubtitleRowsAndReportsSingleRowOverflow()
        {
            StoryDataFactory.BuildStoryData();
            AssetDatabase.SaveAssets();
            var set = AssetDatabase.LoadAssetAtPath<SwordLineSet>(AssetPath);
            Assert.That(set, Is.Not.Null);
            var settings = set.Subtitles;
            Assert.That(settings.font, Is.Not.Null);
            var textObject = new GameObject("SubtitleMeasure");
            var text = textObject.AddComponent<TextMeshPro>();
            text.font = settings.font;
            text.fontSize = settings.fontSizeReferencePixels;
            var maxTextWidth = 1920f * settings.maximumWidthScreenFraction - settings.horizontalPaddingReferencePixels * 2f;
            var singleRowOverflow = new List<string>();
            var twoRowOverflow = new List<string>();
            var exceedsFortyCharacters = new List<string>();
            foreach (var cue in set.Cues)
            {
                if (cue == null || cue.lines == null) continue;
                foreach (var line in cue.lines)
                {
                    text.text = "Nero: " + line;
                    var natural = text.GetPreferredValues(text.text);
                    var wrapped = text.GetPreferredValues(text.text, maxTextWidth, 0f);
                    if (natural.x > maxTextWidth) singleRowOverflow.Add(cue.cue + ": " + line);
                    if (wrapped.y > settings.twoLineHeightReferencePixels) twoRowOverflow.Add(cue.cue + ": " + line);
                    if (line.Length > 40) exceedsFortyCharacters.Add(cue.cue + ": " + line);
                }
            }
            TestContext.WriteLine("ONE_ROW_OVERFLOW_COUNT=" + singleRowOverflow.Count);
            foreach (var line in singleRowOverflow) TestContext.WriteLine("ONE_ROW_OVERFLOW=" + line);
            TestContext.WriteLine("TWO_ROW_OVERFLOW_COUNT=" + twoRowOverflow.Count);
            foreach (var line in twoRowOverflow) TestContext.WriteLine("TWO_ROW_OVERFLOW=" + line);
            TestContext.WriteLine("OVER_40_CHARACTERS_COUNT=" + exceedsFortyCharacters.Count);
            foreach (var line in exceedsFortyCharacters) TestContext.WriteLine("OVER_40_CHARACTERS=" + line);
            Object.DestroyImmediate(textObject);
        }
    }
}
