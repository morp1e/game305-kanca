using Game.Level;
using NUnit.Framework;

namespace Game.Tests.Level
{
    public class BreakableWallLogicTests
    {
        [Test]
        public void ApplyHit_BreaksOnThirdHitAndStaysBroken()
        {
            var logic = new BreakableWallLogic(3);
            Assert.That(logic.ApplyHit(), Is.False);
            Assert.That(logic.ApplyHit(), Is.False);
            Assert.That(logic.ApplyHit(), Is.True);
            Assert.That(logic.IsBroken, Is.True);
            Assert.That(logic.ApplyHit(), Is.False);
            Assert.That(logic.HitPoints, Is.Zero);
        }
    }
}
