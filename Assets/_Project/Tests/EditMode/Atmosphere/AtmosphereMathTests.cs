using Game.Atmosphere;
using NUnit.Framework;
using UnityEngine;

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
        [TestCase(0.5f)]
        [TestCase(0f)]
        [TestCase(1f)]
        public void ViewBottom_PlacesLayerPivotAtCameraBottom(float pivot)
        {
            float bottom = AtmosphereMath.LayerBottomY(0f, 8.4375f, 0f);
            float transformY = AtmosphereMath.LayerPivotY(bottom, 17f, pivot);

            Assert.That(transformY - pivot * 17f, Is.EqualTo(-8.4375f).Within(0.001f));
            float top = AtmosphereMath.LayerPivotY(bottom, 17f, pivot) + (1f - pivot) * 17f;
            Assert.That(17f, Is.GreaterThanOrEqualTo(16.875f));
            Assert.That(bottom, Is.EqualTo(-8.4375f).Within(0.001f));
            Assert.That(top, Is.GreaterThanOrEqualTo(8.4375f));
        }

        [Test]
        public void WorldLayerPosition_RespectsSpritePivot()
        {
            var section = new UnityEngine.RectInt(0, 4, 100, 40);
            UnityEngine.Vector3 bottomPivot = AtmosphereMath.LayerPosition(section, 12f, 0f, 2f, 0.3f, 5f);
            UnityEngine.Vector3 centerPivot = AtmosphereMath.LayerPosition(section, 12f, 0.5f, 2f, 0.3f, 5f);

            Assert.That(bottomPivot.y, Is.EqualTo(6f).Within(0.001f));
            Assert.That(centerPivot.y, Is.EqualTo(12f).Within(0.001f));
        }

        [TestCase(16f / 9f)]
        [TestCase(16f / 10f)]
        [TestCase(21f / 9f)]
        [TestCase(857f / 483f)]
        public void ViewBottomLayer_CoversCameraBottomAcrossAspectAndVerticalTravel(float aspect)
        {
            const float spriteHeight = 18f;
            const float pivot = 0.25f;
            const float offset = -0.2f;
            const float orthographicSize = 8.4375f;
            float height = Mathf.Max(spriteHeight, orthographicSize * 2f);
            float halfWidth = orthographicSize * aspect;
            float tiledWidth = AtmosphereMath.TiledLayerWidth(80f, halfWidth, 0.9f);
            Assert.That(tiledWidth, Is.GreaterThanOrEqualTo(halfWidth * 2f));

            foreach (float cameraY in new[] { -40f, 0f, 27.5f })
            {
                float cameraBottom = AtmosphereMath.LayerBottomY(cameraY, orthographicSize, offset);
                float transformY = AtmosphereMath.LayerPivotY(cameraBottom, height, pivot);
                float renderedBottom = transformY - height * pivot;
                float renderedTop = transformY + height * (1f - pivot);
                float cameraTop = cameraY + orthographicSize;

                Assert.That(renderedBottom, Is.EqualTo(cameraBottom).Within(0.001f));
                Assert.That(renderedTop, Is.GreaterThanOrEqualTo(cameraTop - offset));
            }
        }

        [Test]
        public void PixelImportCheck_ReimportsOnlyWhenSettingsDiffer()
        {
            Assert.That(AtmosphereMath.NeedsPixelImportChange(16f, true, true, true, false, true, true), Is.False);
            Assert.That(AtmosphereMath.NeedsPixelImportChange(24f, true, true, true, false, true, true), Is.True);
            Assert.That(AtmosphereMath.NeedsPixelImportChange(16f, true, true, true, false, true, false), Is.True);
        }
    }
}
