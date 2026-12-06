using UnityEngine;

namespace Game.Hook
{
    public static class HookAimMath
    {
        public static Vector2 PreserveDirection(Vector2 stick, Vector2 previousDirection)
        {
            if (stick.sqrMagnitude > 0f) return stick.normalized;
            return previousDirection.sqrMagnitude > 0f ? previousDirection.normalized : Vector2.right;
        }

        public static Vector2 GamepadAimPoint(Vector2 shoulder, Vector2 direction, float radius) =>
            shoulder + PreserveDirection(direction, Vector2.right) * radius;

        public static Vector2 ClampReticleScreenPoint(Vector2 point, Vector2 screenSize, float inset) =>
            new Vector2(Mathf.Clamp(point.x, inset, screenSize.x - inset),
                Mathf.Clamp(point.y, inset, screenSize.y - inset));

        public static Vector2 ScaleRadialDeadzone(Vector2 value, float inner, float outer)
        {
            var magnitude = value.magnitude;
            inner = Mathf.Clamp01(inner);
            outer = Mathf.Clamp(outer, inner + Mathf.Epsilon, 1f);
            if (magnitude <= inner) return Vector2.zero;
            var scaled = Mathf.Clamp01((Mathf.Min(magnitude, outer) - inner) / (outer - inner));
            return value / magnitude * scaled;
        }

        public static int SelectAssistTarget(Vector2 origin, Vector2 aimDirection, float maxRange,
            float coneDegrees, float angleWeight, float distanceWeight, Vector2[] candidates, bool[] visible)
        {
            var best = -1;
            var bestScore = float.NegativeInfinity;
            var halfCone = Mathf.Max(0.001f, coneDegrees * 0.5f);
            for (var i = 0; i < candidates.Length; i++)
            {
                var delta = candidates[i] - origin;
                var distance = delta.magnitude;
                var angle = Vector2.Angle(aimDirection, delta);
                if (!visible[i] || angle > halfCone || distance > maxRange) continue;
                var score = angleWeight * (1f - angle / halfCone) +
                            distanceWeight * (1f - distance / Mathf.Max(0.001f, maxRange));
                if (score > bestScore)
                {
                    best = i;
                    bestScore = score;
                }
            }
            return best;
        }
    }
}
