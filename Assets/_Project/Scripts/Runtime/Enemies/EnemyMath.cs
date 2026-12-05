using System;
using UnityEngine;
namespace Game.Enemies
{
    /// <summary>Düşmanların saf, test edilebilir karar hesapları.</summary>
    public static class EnemyMath
    {
        public static bool ShouldTurnAtEdge(bool hasGroundAhead) => !hasGroundAhead;
        public static bool ShouldTurnAtWall(bool wallAhead) => wallAhead;
        public static bool CanGrantAttackToken(int activeCount, int maximum, int waitingIndex, int waitingCount)
        {
            if (activeCount >= Mathf.Max(1, maximum)) return false;
            return waitingIndex >= 0 ? waitingIndex == 0 : waitingCount == 0;
        }
        public static bool CanGrantAttackToken(int activeCost, int requestedCost, int capacity, int waitingIndex, int waitingCount)
        {
            if (Mathf.Max(0, activeCost) + Mathf.Max(1, requestedCost) > Mathf.Max(1, capacity)) return false;
            return waitingIndex >= 0 ? waitingIndex == 0 : waitingCount == 0;
        }
        public static bool ShouldReleaseAttackToken(EnemyState previous, EnemyState next)
        {
            bool previousAttackPhase = IsAttackPhase(previous);
            bool nextAttackPhase = IsAttackPhase(next);
            if (previousAttackPhase && !nextAttackPhase) return true;
            if (previous == EnemyState.Notice && next != EnemyState.Telegraph && next != EnemyState.Wait) return true;
            return previous == EnemyState.Wait && next != EnemyState.Notice;
        }
        public static bool IsSearchPositionReached(Vector2 current, Vector2 target, bool grounded, float speed, float tolerance)
        {
            if (speed <= 0f) return true;
            Vector2 delta = target - current;
            float threshold = Mathf.Max(0f, tolerance);
            return grounded ? Mathf.Abs(delta.x) <= threshold : delta.sqrMagnitude <= threshold * threshold;
        }
        public static Vector2 SpacingDirection(Vector2 targetDelta, float preferredSpacing, float tolerance, bool twoDimensional, int facing)
        {
            float spacing = Mathf.Max(0f, preferredSpacing);
            float allowed = Mathf.Max(0f, tolerance);
            if (twoDimensional)
            {
                float distance = targetDelta.magnitude;
                if (distance >= spacing - allowed && distance <= spacing + allowed) return Vector2.zero;
                if (distance <= Mathf.Epsilon) return Vector2.right * -Mathf.Sign(facing == 0 ? 1 : facing);
                return targetDelta.normalized * (distance > spacing ? 1f : -1f);
            }

            float horizontalDistance = Mathf.Abs(targetDelta.x);
            if (horizontalDistance >= spacing - allowed && horizontalDistance <= spacing + allowed) return Vector2.zero;
            float towardTarget = Mathf.Abs(targetDelta.x) > Mathf.Epsilon
                ? Mathf.Sign(targetDelta.x)
                : Mathf.Sign(facing == 0 ? 1 : facing);
            float direction = horizontalDistance > spacing ? towardTarget : -towardTarget;
            return Vector2.right * direction;
        }
        public static int SearchFacing(int startingFacing, float elapsed, float interval)
        {
            int normalizedFacing = startingFacing < 0 ? -1 : 1;
            if (interval <= 0f) return normalizedFacing;
            int turns = Mathf.Max(0, Mathf.FloorToInt(Mathf.Max(0f, elapsed) / interval));
            return turns % 2 == 0 ? normalizedFacing : -normalizedFacing;
        }
        public static bool IsBlocked(Vector2 facing, Vector2 enemyPosition, Vector2 attackerPosition, float arcDegrees)
        {
            if (arcDegrees <= 0f) return false;
            Vector2 toAttacker = attackerPosition - enemyPosition;
            if (toAttacker.sqrMagnitude <= Mathf.Epsilon) return true;
            return Vector2.Angle(facing.normalized, toAttacker.normalized) <= arcDegrees * .5f;
        }
        public static Vector2 DeflectDirection(Vector2 hitDirection) => hitDirection.sqrMagnitude > 0f ? hitDirection.normalized : Vector2.right;
        public static float DeflectSpeed(float speed, float multiplier) => Mathf.Max(0f, speed) * Mathf.Max(0f, multiplier);
        public static bool CanTransition(Type archetype, EnemyState state, EnemyState next) =>
            EnemyTransitionTable.Allows(archetype, state, next);
        public static bool CanTransition(EnemyState state, EnemyState next) =>
            CanTransition(typeof(WalkerBrain), state, next);
        static bool IsAttackPhase(EnemyState state) => state == EnemyState.Telegraph || state == EnemyState.Attack || state == EnemyState.Recover;
    }
}
