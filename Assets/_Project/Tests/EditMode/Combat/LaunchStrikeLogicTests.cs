using Game.Combat;
using NUnit.Framework;

namespace Game.Tests
{
    public class LaunchStrikeLogicTests
    {
        [Test]
        public void OpenExpiresAfterConfiguredWindow()
        {
            var logic = new LaunchStrikeLogic();
            logic.Open(0.45f);
            logic.Tick(0.44f);
            Assert.IsTrue(logic.IsActive);
            logic.Tick(0.01f);
            Assert.IsFalse(logic.IsActive);
            Assert.IsFalse(logic.Consume());
        }

        [Test]
        public void FirstContactConsumesOpportunityOnce()
        {
            var logic = new LaunchStrikeLogic();
            logic.Open(0.45f);
            Assert.IsTrue(logic.Consume());
            Assert.IsFalse(logic.Consume());
        }

        [Test]
        public void BonusUsesTunedDamageAndAddsResponseValues()
        {
            LaunchStrikeBonus bonus = LaunchStrikeLogic.CalculateBonus(2f, 8f, 0.055f, 0.18f,
                0.2f, 0.15f, 1.5f, 1.5f, 0.035f, 0.08f, 1.5f, 1.5f);
            Assert.AreEqual(3f, bonus.Damage, 0.0001f);
            Assert.AreEqual(12f, bonus.Knockback, 0.0001f);
            Assert.AreEqual(0.09f, bonus.Hitstop, 0.0001f);
            Assert.AreEqual(0.26f, bonus.Stun, 0.0001f);
            Assert.AreEqual(0.3f, bonus.Trauma, 0.0001f);
            Assert.AreEqual(0.225f, bonus.CameraKick, 0.0001f);
        }

        [Test]
        public void ClosingOpportunityPreventsBonus()
        {
            var logic = new LaunchStrikeLogic();
            logic.Open(0.45f);
            logic.Close();
            Assert.IsFalse(logic.IsActive);
            Assert.IsFalse(logic.Consume());
        }
    }
}
