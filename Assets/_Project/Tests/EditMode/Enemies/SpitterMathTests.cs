using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class SpitterMathTests
    {
        [Test]
        public void RetreatBeginsInsideFleeRadius()
        {
            Assert.That(SpitterMath.ShouldRetreat(3f, 3f), Is.True);
            Assert.That(SpitterMath.ShouldRetreat(3.01f, 3f), Is.False);
            Assert.That(SpitterMath.ShouldRetreat(1f, 0f), Is.False);
        }

        [Test]
        public void CornerMeansWallOrMissingGround()
        {
            Assert.That(SpitterMath.IsCornered(true, false), Is.False);
            Assert.That(SpitterMath.IsCornered(true, true), Is.True);
            Assert.That(SpitterMath.IsCornered(false, false), Is.True);
        }

        [Test]
        public void BlinkSelectsFarthestSafeCandidateThatAddsDistance()
        {
            Vector2[] candidates =
            {
                new Vector2(-4f, 0f),
                new Vector2(8f, 0f),
                new Vector2(12f, 0f)
            };
            bool[] safe = { true, false, true };

            bool found = SpitterMath.TryChooseBlinkTarget(Vector2.zero, Vector2.right,
                candidates, safe, out Vector2 target);

            Assert.That(found, Is.True);
            Assert.That(target, Is.EqualTo(new Vector2(12f, 0f)));
        }

        [Test]
        public void BlinkRejectsUnsafeOrCloserCandidates()
        {
            Vector2[] candidates = { new Vector2(1f, 0f), new Vector2(3f, 0f) };
            bool[] safe = { true, false };

            bool found = SpitterMath.TryChooseBlinkTarget(Vector2.zero, Vector2.right,
                candidates, safe, out Vector2 target);

            Assert.That(found, Is.False);
            Assert.That(target, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void BlinkCooldownUsesReadyTimestamp()
        {
            float readyTime = SpitterMath.NextReadyTime(10f, 4f);

            Assert.That(SpitterMath.IsReady(13.99f, readyTime), Is.False);
            Assert.That(SpitterMath.IsReady(14f, readyTime), Is.True);
            Assert.That(SpitterMath.NextReadyTime(10f, -2f), Is.EqualTo(10f));
        }
    }
}
