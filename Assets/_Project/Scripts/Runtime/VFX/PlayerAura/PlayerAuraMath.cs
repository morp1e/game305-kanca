using UnityEngine;

namespace Game.VFX.PlayerAura
{
    public static class PlayerAuraMath
    {
        public static float ResolveAlpha(float baseAlpha, float reducedAlpha, float pulseAmplitude, float pulse,
            float launchBoost, float voiceBoost, bool reduced, bool launchActive, bool voiceActive, float damageAmount)
        {
            if (reduced) return Mathf.Max(0f, reducedAlpha);
            float boost = (launchActive ? Mathf.Max(0f, launchBoost) : 0f)
                + (voiceActive ? Mathf.Max(0f, voiceBoost) : 0f) + Mathf.Max(0f, damageAmount);
            return Mathf.Clamp01(baseAlpha + Mathf.Max(0f, pulseAmplitude) * Mathf.Clamp01(pulse) + boost);
        }

        public static float Pulse(float time, float frequency) =>
            0.5f + 0.5f * Mathf.Sin(time * Mathf.Max(0f, frequency) * Mathf.PI * 2f);
    }
}
