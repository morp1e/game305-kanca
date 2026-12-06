using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Spitter kaçış ve blink kararları için saf yardımcılar.</summary>
    public static class SpitterMath
    {
        public enum RetreatAction { Move, Blink, Push, PushAndFire, Fire, Hold }

        public static Vector2[] CreateShotDirections(Vector2 aimDirection, int count, float spreadDegrees)
        {
            int safeCount = Mathf.Clamp(count, 1, 9);
            Vector2 forward = aimDirection.sqrMagnitude > Mathf.Epsilon ? aimDirection.normalized : Vector2.right;
            Vector2[] directions = new Vector2[safeCount];
            if (safeCount == 1)
            {
                directions[0] = forward;
                return directions;
            }

            float spread = Mathf.Clamp(spreadDegrees, 0f, 180f);
            float start = -spread * .5f;
            float step = spread / (safeCount - 1);
            for (int i = 0; i < safeCount; i++)
                directions[i] = Quaternion.Euler(0f, 0f, start + step * i) * forward;
            return directions;
        }

        public static bool ShouldRetreat(float distance, float fleeRadius)
        {
            return fleeRadius > 0f && distance <= fleeRadius;
        }

        public static bool IsCornered(bool groundAhead, bool wallAhead)
        {
            return !groundAhead || wallAhead;
        }

        public static RetreatAction ChooseRetreatAction(bool groundAhead, bool wallAhead,
            bool blinkReady, bool safeBlinkLanding, bool attackReady, bool pushAvailable)
        {
            if (!IsCornered(groundAhead, wallAhead)) return RetreatAction.Move;
            if (blinkReady && safeBlinkLanding) return RetreatAction.Blink;
            if (pushAvailable) return attackReady ? RetreatAction.PushAndFire : RetreatAction.Push;
            return attackReady ? RetreatAction.Fire : RetreatAction.Hold;
        }

        public static bool TryChooseBlinkTarget(Vector2 currentPosition, Vector2 playerPosition,
            Vector2[] candidates, bool[] safeCandidates, out Vector2 target)
        {
            target = currentPosition;
            if (candidates == null || safeCandidates == null) return false;

            float currentDistance = Vector2.Distance(currentPosition, playerPosition);
            float bestDistance = currentDistance;
            bool found = false;
            int count = Mathf.Min(candidates.Length, safeCandidates.Length);

            for (int i = 0; i < count; i++)
            {
                if (!safeCandidates[i]) continue;

                float distance = Vector2.Distance(candidates[i], playerPosition);
                if (distance <= bestDistance) continue;

                bestDistance = distance;
                target = candidates[i];
                found = true;
            }

            return found;
        }

        public static bool IsReady(float currentTime, float readyTime)
        {
            return currentTime >= readyTime;
        }

        public static float NextReadyTime(float currentTime, float cooldown)
        {
            return currentTime + Mathf.Max(0f, cooldown);
        }
    }
}
