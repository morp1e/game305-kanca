using UnityEngine;

namespace Game.VFX.PlayerAura
{
    [CreateAssetMenu(menuName = "Kanca/VFX/Player Aura Tuning")]
    public sealed class PlayerAuraTuning : ScriptableObject
    {
        [Min(0f)] public float baseAlpha = 0.16f;
        [Min(0f)] public float pulseAmplitude = 0.025f;
        [Min(0f)] public float pulseFrequency = 0.7f;
        [Min(0f)] public float launchBoost = 0.14f;
        [Min(0f)] public float voiceBoost = 0.1f;
        [Min(0f)] public float damageBoost = 0.16f;
        [Min(0f)] public float damageDuration = 0.22f;
        [Min(0f)] public float reducedAlpha = 0.09f;
        [Min(0f)] public float outlinePixels = 1.25f;
        public Color color = new Color(0.9f, 0.04f, 0.09f, 1f);
    }
}
