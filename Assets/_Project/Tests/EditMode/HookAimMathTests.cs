using Game.Hook;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class HookAimMathTests
    {
        [TestCase(0f, 0f, 0f)]
        [TestCase(0.1f, 0f, 0f)]
        [TestCase(0.125f, 0f, 0f)]
        [TestCase(1f, 0f, 1f)]
        [TestCase(0f, 1f, 1f)]
        [TestCase(0.7071068f, 0.7071068f, 1f)]
        [TestCase(0.5f, 0f, 0.46875f)]
        public void RadialDeadzone_ScalesAcrossConfiguredRange(float x, float y, float magnitude)
        {
            var value = HookAimMath.ScaleRadialDeadzone(new Vector2(x, y), 0.125f, 0.925f);
            Assert.That(value.magnitude, Is.EqualTo(magnitude).Within(0.0001f));
            if (magnitude > 0f) Assert.That(value.normalized, Is.EqualTo(new Vector2(x, y).normalized));
        }

        [Test]
        public void AssistSelection_ScoresAngleAndDistanceAndDropsInvisibleCandidates()
        {
            var candidates = new[] { new Vector2(4f, 0.7f), new Vector2(3f, 0.2f), new Vector2(2f, 0f) };
            var visible = new[] { true, false, true };
            var selected = HookAimMath.SelectAssistTarget(Vector2.zero, Vector2.right, 10f, 30f, 0.7f, 0.3f, candidates, visible);
            Assert.That(selected, Is.EqualTo(2));
        }

        [TestCase(101f, 50f, 100f, 100f, 8f, 92f, 50f)]
        [TestCase(-10f, 150f, 100f, 100f, 8f, 8f, 92f)]
        public void ReticleScreenPoint_ClampsToPixelCanvas(float x, float y, float width, float height,
            float inset, float expectedX, float expectedY)
        {
            Assert.That(HookAimMath.ClampReticleScreenPoint(new Vector2(x, y), new Vector2(width, height), inset),
                Is.EqualTo(new Vector2(expectedX, expectedY)));
        }

        [Test]
        public void GamepadAimPoint_UsesAimRadiusAndKeepsLastDirectionWhenReleased()
        {
            var shoulder = new Vector2(3f, 4f);
            var direction = HookAimMath.PreserveDirection(Vector2.right, Vector2.up);
            direction = HookAimMath.PreserveDirection(Vector2.zero, direction);
            var point = HookAimMath.GamepadAimPoint(shoulder, direction, 2.5f);
            Assert.That(point, Is.EqualTo(new Vector2(5.5f, 4f)));
        }

        [TestCase(0f, 0f, 0f, 0f, 1f)]
        [TestCase(0f, 2f, 0f, 0f, 1f)]
        [TestCase(0.4f, 0f, 0f, 0.2f, 2f)]
        [TestCase(0.7f, 0f, 0.1f, 0f, 2f)]
        [TestCase(0.7f, 1f, -0.5f, 0f, 1f)]
        [TestCase(1f, 0.5f, 0f, -0.1f, 2f)]
        public void AssistSearch_ParameterSweepIsDeterministic(float angleWeight, float distanceWeight,
            float candidateX, float candidateY, float range)
        {
            var candidate = new[] { new Vector2(1f + candidateX, candidateY) };
            var selected = HookAimMath.SelectAssistTarget(Vector2.zero, Vector2.right, range, 30f,
                angleWeight, distanceWeight, candidate, new[] { true });
            Assert.That(selected, Is.EqualTo(0));
        }
    }
}
