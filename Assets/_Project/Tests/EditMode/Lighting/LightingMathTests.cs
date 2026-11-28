using Game.Lighting;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.Lighting
{
    public sealed class LightingMathTests
    {
        [Test]
        public void FindZoneIndex_UsesHalfOpenRangesAndClampsOutside()
        {
            LightingZone[] zones =
            {
                new LightingZone { minimumX = 0f, maximumX = 10f },
                new LightingZone { minimumX = 10f, maximumX = 20f }
            };

            Assert.That(LightingMath.FindZoneIndex(zones, -2f), Is.EqualTo(0));
            Assert.That(LightingMath.FindZoneIndex(zones, 9.99f), Is.EqualTo(0));
            Assert.That(LightingMath.FindZoneIndex(zones, 10f), Is.EqualTo(1));
            Assert.That(LightingMath.FindZoneIndex(zones, 22f), Is.EqualTo(1));
        }

        [Test]
        public void FindZoneIndex_ReturnsNegativeOneForMissingZones()
        {
            Assert.That(LightingMath.FindZoneIndex(null, 0f), Is.EqualTo(-1));
            Assert.That(LightingMath.FindZoneIndex(System.Array.Empty<LightingZone>(), 0f), Is.EqualTo(-1));
        }

        [Test]
        public void Blend_ClampsTheInterpolationAmount()
        {
            Color from = Color.black;
            Color to = Color.white;

            Assert.That(LightingMath.Blend(from, to, -1f), Is.EqualTo(from));
            Assert.That(LightingMath.Blend(from, to, 2f), Is.EqualTo(to));
        }

        [Test]
        public void NearestRepeatedAnchor_AlignsToBackgroundWindowGridAcrossTiles()
        {
            Assert.That(LightingMath.NearestRepeatedAnchor(68f, 32f, 4f, 8f), Is.EqualTo(68f));
            Assert.That(LightingMath.NearestRepeatedAnchor(123f, 32f, 4f, 8f), Is.EqualTo(124f));
            Assert.That(LightingMath.NearestRepeatedAnchor(2f, 32f, 4f, 8f), Is.EqualTo(4f));
            Assert.That(LightingMath.NearestRepeatedAnchor(34f, 32f, 4f, 8f), Is.EqualTo(36f));
        }
    }
}
