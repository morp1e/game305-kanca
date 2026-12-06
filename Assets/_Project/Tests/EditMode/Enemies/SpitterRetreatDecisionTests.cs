using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests
{
    public class SpitterRetreatDecisionTests
    {
        [Test]
        public void RetreatActionSweepsGroundWallBlinkAndPushAvailability()
        {
            foreach (bool groundAhead in new[] { false, true })
            foreach (bool wallAhead in new[] { false, true })
            foreach (bool blinkReady in new[] { false, true })
            foreach (bool safeBlinkLanding in new[] { false, true })
            foreach (bool attackReady in new[] { false, true })
            foreach (bool pushAvailable in new[] { false, true })
            {
                bool cornered = !groundAhead || wallAhead;
                SpitterMath.RetreatAction expected = !cornered
                    ? SpitterMath.RetreatAction.Move
                    : blinkReady && safeBlinkLanding
                        ? SpitterMath.RetreatAction.Blink
                        : pushAvailable
                        ? attackReady ? SpitterMath.RetreatAction.PushAndFire : SpitterMath.RetreatAction.Push
                        : attackReady ? SpitterMath.RetreatAction.Fire : SpitterMath.RetreatAction.Hold;

                Assert.That(SpitterMath.ChooseRetreatAction(groundAhead, wallAhead,
                        blinkReady, safeBlinkLanding, attackReady, pushAvailable),
                    Is.EqualTo(expected),
                    $"ground={groundAhead}, wall={wallAhead}, blinkReady={blinkReady}, landing={safeBlinkLanding}, " +
                    $"attackReady={attackReady}, push={pushAvailable}");
            }
        }
    }
}
