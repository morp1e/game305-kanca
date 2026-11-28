using UnityEngine;

namespace Game.VFX.Ambient
{
    public static class AmbientVfxMath
    {
        public static float EffectiveRate(float rate, float reducedMultiplier, bool reduced) =>
            Mathf.Max(0f, rate) * (reduced ? Mathf.Clamp01(reducedMultiplier) : 1f);

        public static int EffectiveCapacity(int capacity, float reducedMultiplier, bool reduced)
        {
            int safeCapacity = Mathf.Max(1, capacity);
            return reduced
                ? Mathf.Clamp(Mathf.CeilToInt(safeCapacity * Mathf.Clamp01(reducedMultiplier)), 1, safeCapacity)
                : safeCapacity;
        }

        public static float WorldParticleSize(float pixels, float pixelsPerUnit) =>
            Mathf.Max(1f, pixels) / Mathf.Max(1f, pixelsPerUnit);
    }
}
