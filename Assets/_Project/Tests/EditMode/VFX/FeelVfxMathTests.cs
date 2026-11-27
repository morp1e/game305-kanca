using Game.VFX;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.VFX
{
    public class FeelVfxMathTests
    {
        [TestCase(0f, 5f, 12f, 0f)]
        [TestCase(4.99f, 5f, 12f, 0f)]
        [TestCase(5f, 5f, 12f, 0f)]
        [TestCase(8.5f, 5f, 12f, 0.5f)]
        [TestCase(20f, 5f, 12f, 1f)]
        public void LandingSeverity_UsesConfiguredSpeedThresholds(float speed, float light, float heavy, float expected)
        {
            Assert.That(FeelVfxMath.LandingSeverity(speed, light, heavy), Is.EqualTo(expected).Within(0.001f));
        }

        [Test]
        public void SquashCurve_ScalesBySeverityAndNeverExceedsConfiguredMaximum()
        {
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            Assert.That(FeelVfxMath.SquashAmount(0.5f, 0.2f, curve), Is.EqualTo(0.1f).Within(0.001f));
            Assert.That(FeelVfxMath.SquashAmount(1f, 0.9f, curve), Is.EqualTo(0.8f).Within(0.001f));
            Assert.That(FeelVfxMath.SquashScale(0.2f, 0.35f).y, Is.EqualTo(0.8f).Within(0.001f));
        }
    }
}
