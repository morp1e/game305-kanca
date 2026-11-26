using Game.Level;
using NUnit.Framework;

namespace Game.Tests.Level
{
    public class CrumbleLogicTests
    {
        [Test]
        public void Trigger_ShakesThenHidesAndWaitsForClearPlayer()
        {
            var logic = new CrumbleLogic(0.5f, 3f);
            logic.Trigger();
            logic.Tick(0.49f, false);
            Assert.That(logic.State, Is.EqualTo(CrumbleState.Shaking));
            logic.Tick(0.01f, false);
            Assert.That(logic.State, Is.EqualTo(CrumbleState.Hidden));
            logic.Tick(3f, true);
            Assert.That(logic.State, Is.EqualTo(CrumbleState.Hidden));
            logic.Tick(0f, false);
            Assert.That(logic.State, Is.EqualTo(CrumbleState.Stable));
        }

        [Test]
        public void Trigger_WhileActiveDoesNotRestartTimer()
        {
            var logic = new CrumbleLogic(0.5f, 3f);
            logic.Trigger();
            logic.Tick(0.3f, false);
            logic.Trigger();
            logic.Tick(0.2f, false);
            Assert.That(logic.State, Is.EqualTo(CrumbleState.Hidden));
        }
    }
}
