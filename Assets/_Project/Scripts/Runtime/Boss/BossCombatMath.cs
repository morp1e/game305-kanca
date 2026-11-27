using UnityEngine;

namespace Game.Boss
{
    /// <summary>Boss vuruş yönü, telegraph süresi ve faz eşiği hesapları.</summary>
    public static class BossCombatMath
    {
        public static bool IsFromFront(float sourceX, float bossX, int facing) => (sourceX - bossX) * facing > 0f;
        public static float Telegraph(float duration, float scale, float minimum) => Mathf.Max(minimum, duration * scale);
        public static bool IsInsideGuardArc(Vector2 source, Vector2 bossPosition, int facing, float arcDegrees)
        {
            Vector2 toSource = source - bossPosition;
            if (toSource.sqrMagnitude <= Mathf.Epsilon) return true;
            Vector2 forward = Vector2.right * (facing < 0 ? -1 : 1);
            return Vector2.Angle(forward, toSource) <= Mathf.Clamp(arcDegrees, 0f, 360f) * 0.5f + .0001f;
        }

        public static float PatrolDirection(float position, float center, float halfRange, int currentDirection)
        {
            if (position >= center + halfRange) return -1f;
            if (position <= center - halfRange) return 1f;
            return currentDirection < 0 ? -1f : 1f;
        }

        public static bool ShouldQueuePhase(float health, float threshold, int phaseIndex, int phaseCount)
        {
            return phaseIndex + 1 < phaseCount && health < threshold;
        }
    }
}
