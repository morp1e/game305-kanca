using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class FlyerMathTests
    {
        [Test]
        public void HoverOscillatesWithinAuthoredAmplitude()
        {
            for (float time = 0f; time < 4f; time += .01f)
            {
                float offset = FlyerMath.HoverOffset(time, .35f, 1.5f);
                Assert.That(Mathf.Abs(offset), Is.LessThanOrEqualTo(.3501f));
            }

            Assert.That(FlyerMath.HoverOffset(.25f, .35f, 1f), Is.EqualTo(.35f).Within(.0001f));
        }

        [Test]
        public void DiveEndsAtTargetOrAtConfiguredDuration()
        {
            Assert.That(FlyerMath.ShouldEndDive(Vector2.zero, new Vector2(.1f, .1f), .1f, 1f), Is.True);
            Assert.That(FlyerMath.ShouldEndDive(Vector2.zero, Vector2.right, .99f, 1f), Is.False);
            Assert.That(FlyerMath.ShouldEndDive(Vector2.zero, Vector2.right, 1f, 1f), Is.True);
        }
    }
}
