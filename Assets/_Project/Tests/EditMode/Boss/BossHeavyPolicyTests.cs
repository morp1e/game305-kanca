using Game.Boss;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class BossHeavyPolicyTests
    {
        [TestCase(1, 60f, true)]
        [TestCase(1, 61f, false)]
        [TestCase(-1, -60f, true)]
        [TestCase(-1, -61f, false)]
        public void AttachedGuardUsesConfiguredFrontArc(int facing, float angle, bool expected)
        {
            Vector2 source = Quaternion.Euler(0f, 0f, angle) * Vector2.right * facing;
            Assert.AreEqual(expected, BossCombatMath.IsInsideGuardArc(source, Vector2.zero, facing, 120f));
        }

        [Test]
        public void PatrolTurnsAtConfiguredBounds()
        {
            Assert.AreEqual(-1f, BossCombatMath.PatrolDirection(6f, 0f, 6f, 1));
            Assert.AreEqual(1f, BossCombatMath.PatrolDirection(-6f, 0f, 6f, -1));
            Assert.AreEqual(-1f, BossCombatMath.PatrolDirection(2f, 0f, 6f, -1));
        }

        [Test]
        public void PhaseTwoTelegraphHonorsMinimumAndWaveUsesSpeedTimesLifetime()
        {
            Assert.AreEqual(.65f, BossCombatMath.Telegraph(.5f, 1f, .65f), .0001f);
            Assert.AreEqual(16.8f, BossAttackMath.WaveMaximumDistance(8f, 2.1f), .0001f);
            Assert.AreEqual(21f, BossAttackMath.WaveMaximumDistance(10f, 2.1f), .0001f);
            Assert.IsTrue(BossAttackMath.LifetimeElapsed(2.1f, 2.1f));
        }

        [Test]
        public void PhaseQueueWaitsForHealthStrictlyBelowThreshold()
        {
            Assert.IsFalse(BossCombatMath.ShouldQueuePhase(12f, 12f, 0, 2));
            Assert.IsTrue(BossCombatMath.ShouldQueuePhase(11.99f, 12f, 0, 2));
        }
    }
}
