using Game.Audio;
using NUnit.Framework;

namespace Game.Tests.Audio
{
    public class MusicStateLogicTests
    {
        [Test]
        public void CrossfadeStartsAndEndsAtExpectedWeights()
        {
            Assert.AreEqual(0f, MusicStateLogic.IncomingWeight(0f), 0.0001f);
            Assert.AreEqual(1f, MusicStateLogic.IncomingWeight(1f), 0.0001f);
            Assert.AreEqual(1f, MusicStateLogic.OutgoingWeight(0f), 0.0001f);
            Assert.AreEqual(0f, MusicStateLogic.OutgoingWeight(1f), 0.0001f);
        }

        [Test]
        public void CrossfadeUsesEqualPowerAtMidpoint()
        {
            float incoming = MusicStateLogic.IncomingWeight(0.5f);
            float outgoing = MusicStateLogic.OutgoingWeight(0.5f);

            Assert.AreEqual(incoming, outgoing, 0.0001f);
            Assert.AreEqual(1f, incoming * incoming + outgoing * outgoing, 0.0001f);
        }

        [Test]
        public void BossAndResetEventsResolveToExpectedTrack()
        {
            Assert.AreEqual(MusicTrack.Boss, MusicStateLogic.OnBossStarted());
            Assert.AreEqual(MusicTrack.Church, MusicStateLogic.OnBossDefeated());
            Assert.AreEqual(MusicTrack.Church, MusicStateLogic.OnPlayerRespawned());
        }
    }
}
