using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class BruteLogicTests
    {
        [Test]
        public void EveryPlannedStopDistanceIsInsideAttackReachAcrossTuningRanges()
        {
            float[] attackRanges = { 0f, .5f, 2f, 5f };
            float[] preferredSpacings = { 0f, .5f, 3.5f, 6f };
            float[] bruteWidths = { .2f, 1.3f, 3f };
            float[] targetWidths = { .2f, .8f, 2f };
            Vector2 attackBoxSize = new Vector2(2f, 1.5f);
            const float attackBoxForward = 1f;

            foreach (float attackRange in attackRanges)
            foreach (float preferredSpacing in preferredSpacings)
            foreach (float bruteWidth in bruteWidths)
            foreach (float targetWidth in targetWidths)
            {
                float boxReachFromCenter = attackBoxForward + attackBoxSize.x * .5f;
                float effectiveReach = Mathf.Min(attackRange,
                    Mathf.Max(0f, boxReachFromCenter - bruteWidth * .5f));
                float boxNearEdgeFromBruteFront = attackBoxForward - attackBoxSize.x * .5f - bruteWidth * .5f;
                float firstAttackableGap = Mathf.Max(0f, boxNearEdgeFromBruteFront - targetWidth);
                float preferredEdgeSpacing = Mathf.Max(0f,
                    preferredSpacing - (bruteWidth + targetWidth) * .5f);
                float stoppingDistance = Mathf.Clamp(preferredEdgeSpacing,
                    firstAttackableGap, effectiveReach);

                for (float edgeDistance = -.25f; edgeDistance <= 6f; edgeDistance += .05f)
                {
                    BruteLogic.ChaseDecision decision = BruteLogic.DecideChase(edgeDistance,
                        attackRange, attackBoxForward, attackBoxSize, bruteWidth, targetWidth,
                        preferredSpacing, true, 0f);

                    if (decision != BruteLogic.ChaseDecision.Approach)
                    {
                        Assert.That(edgeDistance, Is.LessThanOrEqualTo(effectiveReach + .001f),
                            $"Saldırı erişimi dışında durdu: range={attackRange}, spacing={preferredSpacing}, " +
                            $"Brute={bruteWidth}, hedef={targetWidth}, kenar={edgeDistance}");
                        Assert.That(edgeDistance + targetWidth,
                            Is.GreaterThanOrEqualTo(boxNearEdgeFromBruteFront - .001f),
                            "hedef collider'ı saldırı kutusunun yakın kenarıyla örtüşmeli");
                    }
                }

                Assert.That(BruteLogic.DecideChase(stoppingDistance, attackRange,
                    attackBoxForward, attackBoxSize, bruteWidth, targetWidth,
                    preferredSpacing, true, 0f), Is.EqualTo(BruteLogic.ChaseDecision.Attack));
                Assert.That(BruteLogic.DecideChase(stoppingDistance, attackRange,
                    attackBoxForward, attackBoxSize, bruteWidth, targetWidth,
                    preferredSpacing, true, .1f), Is.EqualTo(BruteLogic.ChaseDecision.HoldForCooldown));
            }
        }

        [Test]
        public void BruteKeepsApproachingUntilTargetEntersAttackHeight()
        {
            BruteLogic.ChaseDecision decision = BruteLogic.DecideChase(0f, 2f, 1f,
                new Vector2(2f, 1.5f), 1.3f, .8f, 3.5f, false, 0f);

            Assert.That(decision, Is.EqualTo(BruteLogic.ChaseDecision.Approach));
        }
    }
}
