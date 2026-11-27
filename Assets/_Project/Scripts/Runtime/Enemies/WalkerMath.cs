using UnityEngine;

namespace Game.Enemies
{
    public enum WalkerBehavior
    {
        Chase,
        Attack,
        Backstep
    }

    /// <summary>Walker'ın mesafe ve zaman kararlarını sahne nesnesi olmadan hesaplar.</summary>
    public static class WalkerMath
    {
        public static WalkerBehavior DecideBehavior(float distance, float attackRange, float tooCloseDistance)
        {
            if (distance <= Mathf.Max(0f, tooCloseDistance))
                return WalkerBehavior.Backstep;
            if (distance <= Mathf.Max(0f, attackRange))
                return WalkerBehavior.Attack;
            return WalkerBehavior.Chase;
        }

        /// <summary>Durma, yaklaşma ve saldırı hazırlığı aynı mesafe eşiğini kullanır.</summary>
        public static bool ShouldPositionForAttack(float distance, float attackRange, float tooCloseDistance)
        {
            return DecideBehavior(distance, attackRange, tooCloseDistance) == WalkerBehavior.Attack;
        }

        /// <summary>variationSample -1 ile 1 arasında olmalıdır; uç değerler güvenle sınırlanır.</summary>
        public static float VaryDuration(float duration, float variation, float variationSample)
        {
            float safeDuration = Mathf.Max(0f, duration);
            float safeVariation = Mathf.Clamp01(variation);
            float sample = Mathf.Clamp(variationSample, -1f, 1f);
            return safeDuration * (1f + safeVariation * sample);
        }

        public static bool ShouldEndAttack(
            float walkerX,
            float targetX,
            int facing,
            float overshoot,
            float elapsed,
            float attackDuration,
            bool hasTarget)
        {
            if (elapsed >= Mathf.Max(0f, attackDuration))
                return true;
            if (!hasTarget)
                return false;

            float margin = Mathf.Max(0f, overshoot);
            return facing >= 0 ? walkerX >= targetX + margin : walkerX <= targetX - margin;
        }
    }
}
