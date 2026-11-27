using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Brute takip ve saldırı kararlarının saf hesapları.</summary>
    public static class BruteLogic
    {
        public enum ChaseDecision
        {
            Approach,
            HoldForCooldown,
            Attack
        }

        /// <summary>Bir fizik adımında yaklaş, bekle veya saldır kararı verir.</summary>
        public static ChaseDecision DecideChase(
            float edgeDistance,
            float authoredAttackRange,
            float attackBoxForward,
            Vector2 attackBoxSize,
            float bruteWidth,
            float targetWidth,
            float preferredSpacing,
            bool targetOverlapsAttackHeight,
            float cooldownRemaining)
        {
            float bruteHalfWidth = Mathf.Max(0f, bruteWidth) * .5f;
            float targetBodyWidth = Mathf.Max(0f, targetWidth);
            float boxHalfWidth = Mathf.Max(0f, attackBoxSize.x) * .5f;
            float boxForward = Mathf.Max(0f, attackBoxForward);
            float boxNearEdgeFromBruteFront = boxForward - boxHalfWidth - bruteHalfWidth;
            float firstAttackableGap = Mathf.Max(0f, boxNearEdgeFromBruteFront - targetBodyWidth);
            float lastAttackableGap = Mathf.Min(Mathf.Max(0f, authoredAttackRange),
                Mathf.Max(0f, boxForward + boxHalfWidth - bruteHalfWidth));

            if (lastAttackableGap < firstAttackableGap)
                return ChaseDecision.Approach;

            bool targetOverlapsAttackBox = edgeDistance <= lastAttackableGap &&
                edgeDistance + targetBodyWidth >= boxNearEdgeFromBruteFront;
            if (!targetOverlapsAttackHeight || !targetOverlapsAttackBox)
                return ChaseDecision.Approach;

            float preferredEdgeSpacing = Mathf.Max(0f, preferredSpacing) -
                (Mathf.Max(0f, bruteWidth) + targetBodyWidth) * .5f;
            float stopDistance = Mathf.Clamp(preferredEdgeSpacing, firstAttackableGap, lastAttackableGap);

            if (edgeDistance > stopDistance)
                return ChaseDecision.Approach;

            return cooldownRemaining <= 0f ? ChaseDecision.Attack : ChaseDecision.HoldForCooldown;
        }
    }
}
