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
    }
}
