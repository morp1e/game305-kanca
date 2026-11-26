using UnityEngine;

namespace Game.Atmosphere
{
    public static class TorchFlickerMath
    {
        public static float Intensity(float time, int seed, float baseIntensity, float amount, float frequency)
        {
            float noise = Mathf.PerlinNoise(seed * 0.173f, time * Mathf.Max(0f, frequency));
            return Mathf.Max(0f, baseIntensity * (1f + (noise * 2f - 1f) * Mathf.Clamp01(amount)));
        }

        public static float Radius(float time, int seed, float baseRadius, float amount, float frequency)
        {
            return Mathf.Max(0f, Intensity(time + 17.31f, seed + 41, baseRadius, amount, frequency));
        }
    }
}
