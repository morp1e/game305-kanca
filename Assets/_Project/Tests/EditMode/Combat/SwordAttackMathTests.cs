using Game.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class SwordAttackMathTests
    {
        [Test]
        public void GroundComboUsesClipFramesAndResponsivePlaybackSpeeds()
        {
            var tuning = ScriptableObject.CreateInstance<SwordTuning>();
            try
            {
                Assert.AreEqual(3, tuning.groundComboSteps.Length);
                var first = tuning.groundComboSteps[0];
                for (int i = 0; i < tuning.groundComboSteps.Length; i++)
                {
                    var step = tuning.groundComboSteps[i];
                    Assert.That(step.startupFrames / (step.clipFps * step.playbackSpeed), Is.LessThanOrEqualTo(.15f));
                    Assert.That(step.activeFrames, Is.GreaterThanOrEqualTo(1));
                    Assert.That(step.cancelFrame, Is.LessThan(step.recoveryFrames));
                }
                var finisher = tuning.groundComboSteps[2];
                Assert.That(finisher.cancelFrame, Is.EqualTo(-1));
                Assert.That(finisher.arcDegrees, Is.GreaterThan(first.arcDegrees));
                Assert.That(finisher.damage, Is.GreaterThan(first.damage));
                Assert.That(finisher.hitstop, Is.GreaterThan(first.hitstop));
            }
            finally { Object.DestroyImmediate(tuning); }
        }

        [Test]
        public void SwingAngleSmoothlySweepsInEitherDirection()
        {
            Assert.AreEqual(50f, SwordAttack.SwingAngle(0f, 100f, 0f, 1), 0.001f);
            Assert.AreEqual(0f, SwordAttack.SwingAngle(0f, 100f, 0.5f, 1), 0.001f);
            Assert.AreEqual(-50f, SwordAttack.SwingAngle(0f, 100f, 1f, 1), 0.001f);
            Assert.AreEqual(-50f, SwordAttack.SwingAngle(0f, 100f, 0f, -1), 0.001f);
            Assert.AreEqual(50f, SwordAttack.SwingAngle(0f, 100f, 1f, -1), 0.001f);
        }

        [Test]
        public void BladeEndpointsStartAtPivotAndReachTip()
        {
            SwordAttack.BladeEndpoints(new Vector2(2f, 3f), 90f, 1.5f, out Vector2 start, out Vector2 tip);
            Assert.AreEqual(new Vector2(2f, 3f), start);
            Assert.That(tip.x, Is.EqualTo(2f).Within(0.001f));
            Assert.That(tip.y, Is.EqualTo(4.5f).Within(0.001f));
        }

        [TestCase(1.4f)]
        [TestCase(2.3f)]
        [TestCase(3.7f)]
        public void SmearStartsAtTheHandAndScalesWithBladeLength(float bladeLength)
        {
            float handTipDistance = 0.25f;
            SwordVisual.GetSmearRadii(bladeLength, handTipDistance, out float inner, out float outer);

            Assert.That(inner, Is.EqualTo(Mathf.Min(handTipDistance, bladeLength * 0.12f)).Within(0.0001f));
            Assert.That(outer, Is.EqualTo(bladeLength).Within(0.0001f));
        }

        [Test]
        public void SweepSamplesCoverTheIntermediateArc()
        {
            var angles = SwordAttack.SweepSampleAngles(0f, 100f, 0f, 1f, 1, 5f);
            Assert.That(angles.Count, Is.GreaterThanOrEqualTo(21));
            Assert.AreEqual(50f, angles[0], 0.001f);
            Assert.AreEqual(-50f, angles[angles.Count - 1], 0.001f);
        }
    }
}
