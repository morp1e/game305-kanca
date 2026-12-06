using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Flyer süzülme ve dalış hesaplarının saf mantığı.</summary>
    public static class FlyerMath
    {
        public static float HoverOffset(float time, float amplitude, float frequency)
        {
            return Mathf.Sin(time * Mathf.Max(0f, frequency) * Mathf.PI * 2f) * Mathf.Max(0f, amplitude);
        }

        public static bool ShouldEndDive(Vector2 position, Vector2 target, float elapsed, float duration)
        {
            return elapsed >= Mathf.Max(0f, duration) || (position - target).sqrMagnitude <= .04f;
        }

        public static int SelectFollowSide(float flyerX, float playerX, int currentSide, float hysteresis, bool mayChange)
        {
            if (!mayChange) return currentSide >= 0 ? 1 : -1;
            float distance = Mathf.Max(0f, hysteresis);
            if (flyerX > playerX + distance) return 1;
            if (flyerX < playerX - distance) return -1;
            return currentSide >= 0 ? 1 : -1;
        }

        public static Vector2 FollowOffset(int side, int alternative, float sideOffset, float height)
        {
            int safeSide = side >= 0 ? 1 : -1;
            switch (Mathf.Abs(alternative) % 4)
            {
                case 1: return new Vector2(safeSide * sideOffset, height * .7f);
                case 2: return new Vector2(-safeSide * sideOffset, height);
                case 3: return new Vector2(-safeSide * sideOffset, height * .7f);
                default: return new Vector2(safeSide * sideOffset, height);
            }
        }
    }
}
