using Game.UI;
using NUnit.Framework;

namespace Game.Tests.UI
{
    public sealed class TextPixelSnapTests
    {
        [TestCase(101f)]
        [TestCase(173.5f)]
        [TestCase(246.5f)]
        public void CenteredTextPenSnapsToAnIntegerVirtualPixel(float centeredPen)
        {
            float snappedPen = TextPixelSnap.SnapCanvasCoordinate(centeredPen);
            Assert.That(snappedPen, Is.EqualTo(UnityEngine.Mathf.Round(snappedPen)));
            Assert.That(snappedPen - centeredPen, Is.InRange(-0.5f, 0.5f));
        }

        [Test]
        public void LeftAlignedPixelSnapRemainsRoundToNearestVirtualPixel()
        {
            Assert.That(TextPixelSnap.SnapCanvasCoordinate(42.25f), Is.EqualTo(42f));
            Assert.That(TextPixelSnap.SnapCanvasCoordinate(42.75f), Is.EqualTo(43f));
        }
    }
}
