using Game.Enemies;
using UnityEngine;

namespace Game.VFX
{
    /// <summary>EnemyHealth ölüm durumunu izleyip mevcut ölüm klibine parçacık ekler.</summary>
    public sealed class EnemyDeathVfx : MonoBehaviour
    {
        [SerializeField] FeelVfxTuning tuning;
        [SerializeField] Sprite particleSprite;
        EnemyHealth health;
        ParticleBurst burst;
        bool wasDead;
        public ParticleBurst Burst => burst;

        void Awake()
        {
            health = GetComponentInParent<EnemyHealth>();
            burst = GetComponent<ParticleBurst>() ?? gameObject.AddComponent<ParticleBurst>();
        }

        void Update()
        {
            if (health == null || wasDead || !health.IsDead) return;
            wasDead = true;
            Sprite sprite = particleSprite != null ? particleSprite : tuning != null
                ? (tuning.deathSprite != null ? tuning.deathSprite : tuning.dustSprite)
                : null;
            if (tuning == null || tuning.reducedEffects) return;
            burst.Emit(sprite, transform.position, Mathf.RoundToInt(tuning.deathParticleCount),
                tuning.deathParticleLifetime, tuning.deathParticleSpeed, tuning.deathParticleColor,
                tuning.particleSizeMin, tuning.particleSizeMax, tuning.particleSortingOrder);
        }
    }
}
