using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class BruteLogicTests
    {
        [Test]
        public void EffectiveAttackRangeUsesAttackBoxFrontAndAuthoredLimit()
        {
            Assert.That(BruteLogic.EffectiveAttackRange(4f, 1f, new Vector2(2f, 1.5f)), Is.EqualTo(2f));
            Assert.That(BruteLogic.EffectiveAttackRange(1.5f, 1f, new Vector2(2f, 1.5f)), Is.EqualTo(1.5f));
        }

        [Test]
        public void AttackStartsOnlyInRangeAfterCooldown()
        {
            Assert.That(BruteLogic.CanStartAttack(2f, 2f, 0f), Is.True);
            Assert.That(BruteLogic.CanStartAttack(2.01f, 2f, 0f), Is.False);
            Assert.That(BruteLogic.CanStartAttack(1f, 2f, .1f), Is.False);
        }

        [Test]
        public void AttackRangeRejectsTargetsOutsideVerticalBoxExtent()
        {
            Vector2 boxSize = new Vector2(2f, 1.5f);

            Assert.That(BruteLogic.IsInsideAttackBox(new Vector2(1.5f, .75f), 2f, boxSize), Is.True);
            Assert.That(BruteLogic.IsInsideAttackBox(new Vector2(1.5f, .76f), 2f, boxSize), Is.False);
        }
    }
}
