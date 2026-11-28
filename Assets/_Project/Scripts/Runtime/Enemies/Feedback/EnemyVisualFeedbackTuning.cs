using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Düşman görsel isabet ve blok tepkilerinin ayarları.</summary>
    [CreateAssetMenu(menuName = "Game/Enemies/Enemy Visual Feedback Tuning")]
    public sealed class EnemyVisualFeedbackTuning : ScriptableObject
    {
        [Min(0f)] public float flashDuration = 2f / 60f;
        [Min(0f)] public float hitShakeDistance = 0.035f;
        [Min(0f)] public float hitShakeDuration = 0.09f;
        public Color flashColor = Color.white;
        [Min(0f)] public float shieldShakeDistance = 0.045f;
        [Min(0f)] public float shieldShakeDuration = 0.12f;
        [Min(0f)] public float sparkLifetime = 0.12f;
        [Min(0f)] public float sparkSpeed = 1.8f;
        [Min(0f)] public float deathKickDistance = 0.12f;
        [Min(0f)] public float deathKickDuration = 0.12f;
        [Range(0f, 1f)] public float lowHealthFraction = 0.25f;
        [Min(0f)] public float lowHealthShakeDistance = 0.012f;
        [Min(0f)] public float lowHealthShakeFrequency = 18f;
    }
}
