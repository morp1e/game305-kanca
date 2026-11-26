using UnityEngine;

namespace Game.Level
{
    /// <summary>Tabela görünürlüğü ve alfa geçişi için saf hesap.</summary>
    public static class TutorialSignVisibility
    {
        public static bool IsInRange(Vector2 signPosition, Vector2 playerPosition, float radius)
        {
            float safeRadius = Mathf.Max(0f, radius);
            return (signPosition - playerPosition).sqrMagnitude <= safeRadius * safeRadius;
        }

        public static float StepAlpha(float current, bool inRange, float fadeSpeed, float deltaTime)
        {
            float target = inRange ? 1f : 0f;
            return Mathf.MoveTowards(current, target, Mathf.Max(0f, fadeSpeed) * Mathf.Max(0f, deltaTime));
        }
    }
}
