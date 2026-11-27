using UnityEngine;

namespace Game.VFX
{
    [CreateAssetMenu(menuName = "Game/VFX/Feel Tuning", fileName = "FeelVfxTuning")]
    public sealed class FeelVfxTuning : ScriptableObject
    {
        [Header("Erişilebilirlik")]
        [Tooltip("Açıkken bu bileşenin bütün parçacık ve şekil efektleri kapanır.")] public bool reducedEffects;
        [Header("İniş")]
        [Min(0f)] public float lightLandingSpeed = 5f;
        [Min(0f)] public float heavyLandingSpeed = 12f;
        [Min(0f)] public float maximumSquash = 0.18f;
        [Min(0f)] public float horizontalSquashExpansion = 0.35f;
        [Min(0.01f)] public float squashDuration = 0.12f;
        [Min(0f)] public float takeoffStretch = 0.08f;
        [Min(0f)] public float takeoffStretchDuration = 0.09f;
        public AnimationCurve squashCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Header("Toz")]
        public Sprite dustSprite;
        public Sprite deathSprite;
        [Min(0f)] public float landingDustCount = 5f;
        [Min(0f)] public float runDustInterval = 0.24f;
        [Min(0f)] public float wallDustInterval = 0.18f;
        [Min(0f)] public float dustLifetime = 0.32f;
        [Min(0f)] public float dustSpeed = 0.75f;
        public Color dustColor = Color.white;
        [Min(0f)] public float runSpeedThreshold = 0.1f;
        [Min(0)] public int runDustCount = 2;
        [Min(0)] public int wallDustCount = 2;
        public Vector2 footOffset = new Vector2(0f, -0.28f);
        [Min(0f)] public float footCloudSeparation = 0.12f;
        [Min(0f)] public float wallDustOffset = 0.28f;
        [Min(0.01f)] public float particleSizeMin = 0.18f;
        [Min(0.01f)] public float particleSizeMax = 0.25f;
        public int particleSortingOrder = 8;
        [Min(0f)] public float particleOriginNudge = 0.02f;
        [Min(0f)] public float scaleRecoverySpeed = 18f;
        [Header("Düşman")]
        [Min(0f)] public float deathParticleCount = 12f;
        [Min(0f)] public float deathParticleLifetime = 0.45f;
        [Min(0f)] public float deathParticleSpeed = 2f;
        public Color deathParticleColor = new Color(0.8f, 0.72f, 0.5f);
        [Header("Kanca")]
        [Min(0f)] public float hookDustCount = 6f;
        public Color hookDustColor = new Color(0.68f, 0.62f, 0.54f);
    }
}
