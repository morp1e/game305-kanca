using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Brute saldırı kararlarının saf hesapları.</summary>
    public static class BruteLogic
    {
        public static float EffectiveAttackRange(float authoredRange, float boxForward, Vector2 boxSize)
        {
            float boxReach = Mathf.Max(0f, boxForward) + Mathf.Max(0f, boxSize.x) * .5f;
            return Mathf.Min(Mathf.Max(0f, authoredRange), boxReach);
        }

        public static bool CanStartAttack(float distance, float effectiveRange, float cooldownRemaining)
        {
            return distance <= effectiveRange && cooldownRemaining <= 0f;
        }

        public static bool IsInsideAttackBox(Vector2 targetOffset, float effectiveRange, Vector2 boxSize)
        {
            return Mathf.Abs(targetOffset.x) <= effectiveRange &&
                Mathf.Abs(targetOffset.y) <= Mathf.Max(0f, boxSize.y) * .5f;
        }
    }
}
