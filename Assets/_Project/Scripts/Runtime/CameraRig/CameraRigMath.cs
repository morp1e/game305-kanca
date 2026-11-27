using UnityEngine;

namespace Game.CameraRig
{
    /// <summary>Kamera takibinin saf hesapları.</summary>
    public static class CameraRigMath
    {
        public static float LookAheadCurve(float normalizedSpeed)
        {
            float t = Mathf.Clamp01(normalizedSpeed);
            return t * t * (3f - 2f * t);
        }

        public static float LookAheadDistance(float speed, float fullSpeed, float maxDistance) =>
            LookAheadCurve(Mathf.Abs(speed) / Mathf.Max(0.01f, fullSpeed)) * Mathf.Max(0f, maxDistance);

        public static float DeadZoneCenter(float center, float target, float halfHeight)
        {
            float edge = Mathf.Max(0f, halfHeight);
            if (target > center + edge) return target - edge;
            if (target < center - edge) return target + edge;
            return center;
        }

        public static float Smooth(float current, float target, float response, float deltaTime)
        {
            float amount = 1f - Mathf.Exp(-Mathf.Max(0f, response) * Mathf.Max(0f, deltaTime));
            return Mathf.Lerp(current, target, amount);
        }
    }
}
