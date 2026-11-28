using Game.VFX.Ambient;
using NUnit.Framework;

namespace Game.Tests.VFX
{
    public sealed class AmbientVfxMathTests
    {
        [Test]
        public void ReducedEffectsScaleRateAndKeepPoolBounded()
        {
            Assert.That(AmbientVfxMath.EffectiveRate(2f, 0.25f, true), Is.EqualTo(0.5f));
            Assert.That(AmbientVfxMath.EffectiveRate(2f, 0.25f, false), Is.EqualTo(2f));
            Assert.That(AmbientVfxMath.EffectiveCapacity(20, 0.25f, true), Is.EqualTo(5));
            Assert.That(AmbientVfxMath.EffectiveCapacity(20, 0.25f, false), Is.EqualTo(20));
        }

        [Test]
        public void ParticleSizeMapsOneAndTwoPixelsAtSixteenPpu()
        {
            Assert.That(AmbientVfxMath.WorldParticleSize(1f, 16f), Is.EqualTo(1f / 16f).Within(0.0001f));
            Assert.That(AmbientVfxMath.WorldParticleSize(2f, 16f), Is.EqualTo(2f / 16f).Within(0.0001f));
        }

        [Test]
        public void InvalidValuesAreClampedToVisibleMinimums()
        {
            Assert.That(AmbientVfxMath.EffectiveRate(-2f, 4f, true), Is.Zero);
            Assert.That(AmbientVfxMath.EffectiveCapacity(0, -1f, true), Is.EqualTo(1));
            Assert.That(AmbientVfxMath.WorldParticleSize(0f, 0f), Is.EqualTo(1f));
        }
    }
}
