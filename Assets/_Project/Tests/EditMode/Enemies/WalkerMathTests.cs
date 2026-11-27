using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests
{
    public class WalkerMathTests
    {
        [Test]
        public void DistanceSelectsChaseAttackOrBackstep()
        {
            Assert.That(WalkerMath.DecideBehavior(5f, 4f, 1.2f), Is.EqualTo(WalkerBehavior.Chase));
            Assert.That(WalkerMath.DecideBehavior(2f, 4f, 1.2f), Is.EqualTo(WalkerBehavior.Attack));
            Assert.That(WalkerMath.DecideBehavior(1f, 4f, 1.2f), Is.EqualTo(WalkerBehavior.Backstep));
        }

        [Test]
        public void PositioningAndAttackPreparationShareDecisionAcrossTuningSweep()
        {
            float[] attackRanges = { 0f, .5f, 1.2f, 2f, 4f, 8f };
            float[] tooCloseDistances = { 0f, .25f, 1.2f, 3f, 9f };

            foreach (float attackRange in attackRanges)
            foreach (float tooClose in tooCloseDistances)
            for (float distance = 0f; distance <= 10f; distance += .025f)
            {
                WalkerBehavior decision = WalkerMath.DecideBehavior(distance,
                    attackRange, tooClose);
                bool shouldPosition = WalkerMath.ShouldPositionForAttack(distance,
                    attackRange, tooClose);
                Assert.That(shouldPosition, Is.EqualTo(decision == WalkerBehavior.Attack),
                    $"range={attackRange}, tooClose={tooClose}, distance={distance}");
            }
        }

        [Test]
        public void TimingVariationStaysWithinConfiguredBounds()
        {
            Assert.That(WalkerMath.VaryDuration(1f, .2f, -1f), Is.EqualTo(.8f).Within(.0001f));
            Assert.That(WalkerMath.VaryDuration(1f, .2f, 1f), Is.EqualTo(1.2f).Within(.0001f));
            Assert.That(WalkerMath.VaryDuration(1f, .2f, 0f), Is.EqualTo(1f).Within(.0001f));
        }

        [Test]
        public void AttackEndsAfterPassingTargetOrAtDuration()
        {
            Assert.That(WalkerMath.ShouldEndAttack(4.3f, 4f, 1, .25f, .4f, 1f, true), Is.True);
            Assert.That(WalkerMath.ShouldEndAttack(4.2f, 4f, 1, .25f, .4f, 1f, true), Is.False);
            Assert.That(WalkerMath.ShouldEndAttack(0f, 4f, 1, .25f, 1f, 1f, true), Is.True);
            Assert.That(WalkerMath.ShouldEndAttack(0f, 4f, 1, .25f, .4f, 1f, false), Is.False);
        }
    }
}
