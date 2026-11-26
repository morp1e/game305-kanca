using Game.Atmosphere;
using NUnit.Framework;

namespace Game.Tests.Atmosphere
{
    public sealed class TorchFlickerMathTests
    {
        [Test]
        public void SameTimeAndSeed_ProduceSameLightValues()
        {
            float first = TorchFlickerMath.Intensity(4.25f, 123, 1f, 0.08f, 3f);
            float second = TorchFlickerMath.Intensity(4.25f, 123, 1f, 0.08f, 3f);

            Assert.That(first, Is.EqualTo(second));
            Assert.That(first, Is.InRange(0.92f, 1.08f));
        }

        [Test]
        public void Flicker_ChangesWithTimeButStaysNearBaseRadius()
        {
            float first = TorchFlickerMath.Radius(0f, 7, 5f, 0.08f, 3f);
            float second = TorchFlickerMath.Radius(1f, 7, 5f, 0.08f, 3f);

            Assert.That(first, Is.Not.EqualTo(second));
            Assert.That(first, Is.InRange(4.6f, 5.4f));
            Assert.That(second, Is.InRange(4.6f, 5.4f));
        }
    }
}
