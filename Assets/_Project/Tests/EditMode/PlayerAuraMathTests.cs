using Game.VFX.PlayerAura;
using NUnit.Framework;

namespace Game.Tests.VFX
{
    public sealed class PlayerAuraMathTests
    {
        [Test]
        public void ReducedEffectsDisablePulseAndEventBoosts()
        {
            float a = PlayerAuraMath.ResolveAlpha(0.16f, 0.09f, 0.08f, 0f, 0.14f, 0.1f, true, false, false, 0f);
            float b = PlayerAuraMath.ResolveAlpha(0.16f, 0.09f, 0.08f, 1f, 0.14f, 0.1f, true, true, true, 0.2f);
            Assert.That(a, Is.EqualTo(0.09f));
            Assert.That(b, Is.EqualTo(a));
        }

        [Test]
        public void LaunchVoiceAndDamageIncreaseAuraIntensity()
        {
            float idle = PlayerAuraMath.ResolveAlpha(0.16f, 0.09f, 0.025f, 0f, 0.14f, 0.1f, false, false, false, 0f);
            float launch = PlayerAuraMath.ResolveAlpha(0.16f, 0.09f, 0.025f, 0f, 0.14f, 0.1f, false, true, false, 0f);
            float voice = PlayerAuraMath.ResolveAlpha(0.16f, 0.09f, 0.025f, 0f, 0.14f, 0.1f, false, false, true, 0f);
            float damage = PlayerAuraMath.ResolveAlpha(0.16f, 0.09f, 0.025f, 0f, 0.14f, 0.1f, false, false, false, 0.16f);
            Assert.That(launch, Is.GreaterThan(idle));
            Assert.That(voice, Is.GreaterThan(idle));
            Assert.That(damage, Is.GreaterThan(idle));
        }
    }
}
