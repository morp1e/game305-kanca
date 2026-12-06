using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests
{
    public class SpitterTransitionTests
    {
        [Test]
        public void FleeAndBlinkAreAppendedWithoutChangingExistingStateValues()
        {
            Assert.That((int)EnemyState.Patrol, Is.EqualTo(0));
            Assert.That((int)EnemyState.Dead, Is.EqualTo(12));
            Assert.That((int)EnemyState.Flee, Is.EqualTo(13));
            Assert.That((int)EnemyState.Blink, Is.EqualTo(14));
        }

        [Test]
        public void FleeAndBlinkTransitionsBelongOnlyToSpitter()
        {
            System.Type[] otherArchetypes = { typeof(WalkerBrain), typeof(BruteBrain), typeof(FlyerBrain) };
            foreach (System.Type archetype in otherArchetypes)
            {
                Assert.That(EnemyTransitionTable.Allows(archetype, EnemyState.Notice, EnemyState.Flee), Is.False);
                Assert.That(EnemyTransitionTable.Allows(archetype, EnemyState.Flee, EnemyState.Blink), Is.False);
                Assert.That(EnemyTransitionTable.Allows(archetype, EnemyState.Hurt, EnemyState.Flee), Is.False);
            }

            Assert.That(EnemyTransitionTable.Allows(typeof(SpitterBrain), EnemyState.Notice, EnemyState.Flee), Is.True);
            Assert.That(EnemyTransitionTable.Allows(typeof(SpitterBrain), EnemyState.Flee, EnemyState.Blink), Is.True);
            Assert.That(EnemyTransitionTable.Allows(typeof(SpitterBrain), EnemyState.Flee, EnemyState.Telegraph), Is.True);
            Assert.That(EnemyTransitionTable.Allows(typeof(SpitterBrain), EnemyState.Hurt, EnemyState.Flee), Is.True);
            Assert.That(EnemyTransitionTable.Allows(typeof(SpitterBrain), EnemyState.Stunned, EnemyState.Blink), Is.True);
            Assert.That(EnemyTransitionTable.Allows(typeof(SpitterBrain), EnemyState.Blink, EnemyState.Dead), Is.True);
        }
    }
}
