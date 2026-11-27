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
        public void ShotDirectionsSupportStraightAndSymmetricArcPatterns()
        {
            Vector2[] straight = SpitterMath.CreateShotDirections(Vector2.right, 1, 30f);
            Assert.That(straight, Has.Length.EqualTo(1));
            Assert.That(straight[0], Is.EqualTo(Vector2.right));

            Vector2[] arc = SpitterMath.CreateShotDirections(Vector2.right, 3, 20f);
            Assert.That(arc, Has.Length.EqualTo(3));
            Assert.That(arc[0].y, Is.EqualTo(-arc[2].y).Within(.0001f));
            Assert.That(Vector2.Distance(arc[1], Vector2.right), Is.LessThan(.0001f));
            Assert.That(SpitterMath.CreateShotDirections(Vector2.zero, 0, -5f), Has.Length.EqualTo(1));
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
