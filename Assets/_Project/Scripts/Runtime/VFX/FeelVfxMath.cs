using UnityEngine;

namespace Game.VFX
{
    /// <summary>İniş tepkisi için saf eşik ve eğri hesapları.</summary>
    public static class FeelVfxMath
    {
        public static float LandingSeverity(float downwardSpeed, float lightThreshold, float heavyThreshold)
        {
            if (downwardSpeed < Mathf.Max(0f, lightThreshold)) return 0f;
            float range = Mathf.Max(0.0001f, heavyThreshold - lightThreshold);
            return Mathf.Clamp01((downwardSpeed - lightThreshold) / range);
        }

        public static float SquashAmount(float severity, float maximumSquash, AnimationCurve curve)
        {
            float shaped = curve != null ? curve.Evaluate(Mathf.Clamp01(severity)) : Mathf.Clamp01(severity);
            return Mathf.Clamp01(shaped) * Mathf.Clamp(maximumSquash, 0f, 0.8f);
        }

        public static Vector3 SquashScale(float amount, float horizontalExpansion) =>
            new Vector3(1f + Mathf.Clamp01(amount) * Mathf.Max(0f, horizontalExpansion),
                1f - Mathf.Clamp01(amount), 1f);
    }
}
