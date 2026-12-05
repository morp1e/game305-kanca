using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests
{
    public class EnemyTransitionTableTests
    {
        static readonly System.Type[] Archetypes = { typeof(WalkerBrain), typeof(BruteBrain), typeof(FlyerBrain), typeof(SpitterBrain) };

        [TestCaseSource(nameof(Archetypes))]
        public void EveryArchetypeRejectsInvalidAttackFromPatrol(System.Type archetype)
        {
            Assert.That(EnemyTransitionTable.Allows(archetype, EnemyState.Patrol, EnemyState.Attack), Is.False);
        }

        [TestCaseSource(nameof(Archetypes))]
        public void EveryArchetypeAcceptsAllInterruptionsFromEveryState(System.Type archetype)
        {
            foreach (EnemyState state in System.Enum.GetValues(typeof(EnemyState)))
            {
                Assert.That(EnemyTransitionTable.Allows(archetype, state, EnemyState.Hurt), Is.True, $"{state}->Hurt");
                Assert.That(EnemyTransitionTable.Allows(archetype, state, EnemyState.Stunned), Is.True, $"{state}->Stunned");
                Assert.That(EnemyTransitionTable.Allows(archetype, state, EnemyState.Pulled), Is.True, $"{state}->Pulled");
                Assert.That(EnemyTransitionTable.Allows(archetype, state, EnemyState.Dead), Is.True, $"{state}->Dead");
            }
        }

        [TestCaseSource(nameof(Archetypes))]
        public void ArchetypeTransitionTableAllowsCoreAttackCycle(System.Type archetype)
        {
            Assert.That(EnemyTransitionTable.Allows(archetype, EnemyState.Patrol, EnemyState.Notice), Is.True);
            Assert.That(EnemyTransitionTable.Allows(archetype, EnemyState.Notice, EnemyState.Telegraph), Is.True);
            Assert.That(EnemyTransitionTable.Allows(archetype, EnemyState.Telegraph, EnemyState.Attack), Is.True);
            Assert.That(EnemyTransitionTable.Allows(archetype, EnemyState.Attack, EnemyState.Recover), Is.True);
        }
    }
}
