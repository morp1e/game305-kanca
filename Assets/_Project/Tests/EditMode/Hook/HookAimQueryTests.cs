using Game.Hook;
using NUnit.Framework;

namespace Game.Tests
{
    public class HookAimQueryTests
    {
        [TestCase(true, false, false, false, true, false, HookAimState.Hookable)]
        [TestCase(true, true, false, false, true, false, HookAimState.NonHookable)]
        [TestCase(true, false, true, false, true, false, HookAimState.Heavy)]
        [TestCase(true, false, true, true, false, false, HookAimState.Light)]
        [TestCase(false, false, false, false, false, false, HookAimState.None)]
        [TestCase(false, false, false, false, false, true, HookAimState.OutOfRange)]
        public void SelectState_UsesHitKindAndPriority(
            bool hasHit,
            bool nonHookable,
            bool pullable,
            bool light,
            bool hookable,
            bool beyondRange,
            HookAimState expected)
        {
            Assert.That(HookAimQuery.SelectState(hasHit, nonHookable, pullable, light, hookable, beyondRange), Is.EqualTo(expected));
        }

        [Test]
        public void NonHookableObstacle_TakesPriorityOverPullableAndHookableFlags()
        {
            var state = HookAimQuery.SelectState(true, true, true, true, true, false);

            Assert.That(state, Is.EqualTo(HookAimState.NonHookable));
        }

        [Test]
        public void Range_ClampsCastAndOnlyMarksAimBeyondMaximum()
        {
            Assert.That(HookAimQuery.CastDistance(12f, 8f), Is.EqualTo(8f));
            Assert.That(HookAimQuery.CastDistance(5f, 8f), Is.EqualTo(5f));
            Assert.That(HookAimQuery.IsBeyondRange(8.01f, 8f), Is.True);
            Assert.That(HookAimQuery.IsBeyondRange(8f, 8f), Is.False);
        }
    }
}
