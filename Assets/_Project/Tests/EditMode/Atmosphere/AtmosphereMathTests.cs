using Game.Atmosphere;
using NUnit.Framework;

namespace Game.Tests.Atmosphere
{
    public sealed class AtmosphereMathTests
    {
        [TestCase(0f, 100f, 15f, 130f)]
        [TestCase(0.3f, 100f, 15f, 100f)]
        [TestCase(0.65f, 100f, 15f, 65f)]
        [TestCase(0.9f, 100f, 15f, 40f)]
        [TestCase(1f, 100f, 15f, 30f)]
        [TestCase(0.25f, 10f, 15f, 37.5f)]
        public void TiledLayerWidth_CoversViewAcrossCameraTravel(float factor, float sectionWidth, float halfView, float expected)
        {
            Assert.That(AtmosphereMath.TiledLayerWidth(sectionWidth, halfView, factor), Is.EqualTo(expected).Within(0.001f));
        }

        [TestCase(0.9f, 9.5f)]
        [TestCase(0.65f, 20.75f)]
        [TestCase(0.3f, 36.5f)]
        public void LayerPosition_OffsetsStartForParallaxCameraTravel(float factor, float expectedX)
        {
            var section = new UnityEngine.RectInt(0, 4, 100, 40);

            UnityEngine.Vector3 position = AtmosphereMath.LayerPosition(section, 12f, 2f, factor, 5f);

            Assert.That(position.x, Is.EqualTo(expectedX).Within(0.001f));
            Assert.That(position.y, Is.EqualTo(12f));
        }

        [Test]
        public void LayerStartY_AlignsExplicitVerticalParallaxToCameraStart()
        {
            var section = new UnityEngine.RectInt(0, 4, 100, 40);

            float followsCamera = AtmosphereMath.LayerStartY(section, 12f, 2f, 18f, true);
            float keepsSectionAnchor = AtmosphereMath.LayerStartY(section, 12f, 2f, 18f, false);

            Assert.That(followsCamera, Is.EqualTo(20f));
            Assert.That(keepsSectionAnchor, Is.EqualTo(12f));
        }
    }
}
