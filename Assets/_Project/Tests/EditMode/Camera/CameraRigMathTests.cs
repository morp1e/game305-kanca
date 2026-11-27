using Game.CameraRig;
using NUnit.Framework;

namespace Game.Tests.EditMode.Camera
{
    public class CameraRigMathTests
    {
        [TestCase(0f, 0f)]
        [TestCase(0.5f, 0.5f)]
        [TestCase(1f, 1f)]
        [TestCase(2f, 1f)]
        public void LookAheadCurveIsSmoothAndClamped(float speed, float expected)
        {
            Assert.That(CameraRigMath.LookAheadCurve(speed), Is.EqualTo(expected).Within(0.0001f));
        }

        [Test]
        public void DeadZoneKeepsCameraStillInsideBand()
        {
            Assert.That(CameraRigMath.DeadZoneCenter(4f, 4.75f, 1f), Is.EqualTo(4f));
        }

        [Test]
        public void DeadZoneMovesOnlyPastUpperEdge()
        {
            Assert.That(CameraRigMath.DeadZoneCenter(4f, 6f, 1f), Is.EqualTo(5f));
        }

        [Test]
        public void DeadZoneMovesOnlyPastLowerEdge()
        {
            Assert.That(CameraRigMath.DeadZoneCenter(4f, 2f, 1f), Is.EqualTo(3f));
        }
    }
}
