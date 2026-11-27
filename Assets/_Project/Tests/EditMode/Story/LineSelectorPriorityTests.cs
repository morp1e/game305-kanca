using Game.Dialogue;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Story
{
    public class LineSelectorPriorityTests
    {
        [Test]
        public void SelectsHighestPriorityAmongSimultaneousCues()
        {
            var set = ScriptableObject.CreateInstance<SwordLineSet>();
            set.EnsureCombatCues();
            set.EnsureStoryCues();
            set.globalCooldown = 0f;
            var low = set.GetCue(SwordCue.FirstBrute);
            var high = set.GetCue(SwordCue.BossDefeated);
            low.priority = 1;
            high.priority = 10;
            var selector = new LineSelector(() => 0f);

            var selected = selector.SelectHighest(set, new[] { SwordCue.FirstBrute, SwordCue.BossDefeated }, 1f);

            Assert.That(selected, Is.EqualTo("Düştü. Şimdi çıkışa, rahip."));
            Object.DestroyImmediate(set);
        }

        [Test]
        public void RepeatLimitStopsCueAfterConfiguredCount()
        {
            var set = ScriptableObject.CreateInstance<SwordLineSet>();
            set.EnsureCombatCues();
            set.EnsureStoryCues();
            set.globalCooldown = 0f;
            var selector = new LineSelector(() => 0f);

            Assert.That(selector.Select(set, SwordCue.FirstBrute, 1f), Is.Not.Null);
            Assert.That(selector.Select(set, SwordCue.FirstBrute, 2f), Is.Null);
            Object.DestroyImmediate(set);
        }
    }
}
