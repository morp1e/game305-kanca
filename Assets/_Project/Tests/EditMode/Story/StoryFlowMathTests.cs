using Game.Story;
using NUnit.Framework;

namespace Game.Tests.EditMode.Story
{
    public class StoryFlowMathTests
    {
        [TestCase(0, 4, 1)]
        [TestCase(3, 4, 3)]
        [TestCase(-1, 4, 0)]
        [TestCase(0, 0, -1)]
        public void AdvancesAndClampsCardIndex(int current, int count, int expected)
        {
            Assert.That(StoryFlowMath.NextCardIndex(current, count), Is.EqualTo(expected));
        }

        [Test]
        public void SecondPhaseUsesHealthRatio()
        {
            Assert.That(StoryFlowMath.ShouldShowSecondPhase(50f, 100f, 0.5f), Is.True);
            Assert.That(StoryFlowMath.ShouldShowSecondPhase(51f, 100f, 0.5f), Is.False);
            Assert.That(StoryFlowMath.ShouldShowSecondPhase(1f, 0f, 0.5f), Is.False);
        }

        [Test]
        public void FirstEncounterOnlyRunsOnce()
        {
            Assert.That(StoryFlowMath.IsFirstEncounter(false), Is.True);
            Assert.That(StoryFlowMath.IsFirstEncounter(true), Is.False);
        }
    }
}
