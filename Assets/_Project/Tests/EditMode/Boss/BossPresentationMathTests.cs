using Game.Boss.Presentation;
using NUnit.Framework;

namespace Game.Tests.Boss
{
    public class BossPresentationMathTests
    {
        [TestCase(13f, 12f, 12f, false)]
        [TestCase(12f, 11f, 12f, true)]
        [TestCase(14f, 13f, 12f, false)]
        [TestCase(13f, 14f, 12f, false)]
        public void PhaseCueOnlyFiresWhenHealthCrossesThreshold(float before, float after, float threshold, bool expected)
        {
            Assert.AreEqual(expected, BossPresentationMath.CrossedPhaseThreshold(before, after, threshold));
        }

        [Test]
        public void QaAndPreviouslySeenIntrosAreSkipped()
        {
            Assert.IsTrue(BossPresentationMath.ShouldSkipForQualityAssurance(true, false, null));
            Assert.IsTrue(BossPresentationMath.ShouldSkipForQualityAssurance(false, true, null));
            Assert.IsTrue(BossPresentationMath.ShouldSkipForQualityAssurance(false, false, new[] { "-runTests" }));
            Assert.IsTrue(BossPresentationMath.ShouldSkipForQualityAssurance(false, false, new[] { "-qa-capture" }));
            Assert.IsFalse(BossPresentationMath.ShouldSkipForQualityAssurance(false, false, new[] { "-windowed" }));
        }
    }
}
