using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Spitter kaçış ve blink kararları için saf yardımcılar.</summary>
    public static class SpitterMath
    {
        public static bool ShouldRetreat(float distance, float fleeRadius)
        {
            return fleeRadius > 0f && distance <= fleeRadius;
        }

        public static bool IsCornered(bool groundAhead, bool wallAhead)
        {
            return !groundAhead || wallAhead;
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
