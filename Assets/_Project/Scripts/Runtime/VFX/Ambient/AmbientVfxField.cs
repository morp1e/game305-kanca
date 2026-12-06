using UnityEngine;

namespace Game.VFX.Ambient
{
    [DisallowMultipleComponent]
    public sealed class AmbientVfxField : MonoBehaviour
    {
        [SerializeField] AmbientVfxTuning tuning;
        [SerializeField] Sprite particleSprite;

        ParticleSystem particles;
        Camera trackedCamera;
        bool lastReduced;

        public AmbientVfxTuning Tuning => tuning;
        public ParticleSystem System => particles;

        public void SimulateForEditorCapture(float seconds)
        {
            if (particles == null) particles = GetComponent<ParticleSystem>();
            if (particles != null) particles.Simulate(seconds, true, true, false);
        }

        public void Configure(AmbientVfxTuning settings, Sprite sprite)
        {
            tuning = settings;
            particleSprite = sprite;
            RebuildSystem();
        }

        void Awake()
        {
            if (tuning != null) RebuildSystem();
        }

        void OnEnable()
        {
            if (tuning != null && particles == null) RebuildSystem();
            ApplyReducedSetting(true);
        }

        void LateUpdate()
        {
            if (tuning == null || particles == null) return;
            if (tuning.followCamera)
            {
                if (trackedCamera == null) trackedCamera = Camera.main;
                if (trackedCamera != null) transform.position = trackedCamera.transform.position;
            }

            bool reduced = PlayerPrefs.GetInt(Game.Settings.SettingsLogic.ReducedKey, 0) == 1;
            if (reduced != lastReduced) ApplyReducedSetting(reduced);
        }

        void RebuildSystem()
        {
            if (tuning == null || particleSprite == null) return;
            if (particles == null) particles = GetComponent<ParticleSystem>();
            if (particles == null) particles = gameObject.AddComponent<ParticleSystem>();

            var main = particles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = AmbientVfxMath.EffectiveCapacity(tuning.poolCapacity, tuning.reducedRateMultiplier, false);
            main.startLifetime = tuning.lifetime;
            main.startSpeed = tuning.startSpeed;
            main.startSize = AmbientVfxMath.WorldParticleSize(tuning.sizePixels, tuning.pixelsPerUnit);
            main.startColor = tuning.tint;
            main.gravityModifier = tuning.gravity;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            var emission = particles.emission;
            emission.enabled = true;
            emission.rateOverTime = tuning.emissionRate;

            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(tuning.emissionArea.x, tuning.emissionArea.y, 0f);

            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = tuning.drift.x;
            velocity.y = tuning.drift.y;

            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.OldestInFront;
            renderer.sortingOrder = tuning.sortingOrder;
            renderer.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position,
                ParticleSystemVertexStream.Color,
                ParticleSystemVertexStream.UV
            });
            var textureSheet = particles.textureSheetAnimation;
            textureSheet.enabled = true;
            textureSheet.mode = ParticleSystemAnimationMode.Sprites;
            while (textureSheet.spriteCount > 0)
                textureSheet.RemoveSprite(textureSheet.spriteCount - 1);
            textureSheet.AddSprite(particleSprite);

            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ApplyReducedSetting(true);
        }

        void ApplyReducedSetting(bool force)
        {
            if (particles == null || tuning == null) return;
            bool reduced = PlayerPrefs.GetInt(Game.Settings.SettingsLogic.ReducedKey, 0) == 1;
            if (!force && reduced == lastReduced) return;
            lastReduced = reduced;
            var main = particles.main;
            main.maxParticles = AmbientVfxMath.EffectiveCapacity(tuning.poolCapacity, tuning.reducedRateMultiplier, reduced);
            var emission = particles.emission;
            emission.rateOverTime = AmbientVfxMath.EffectiveRate(tuning.emissionRate, tuning.reducedRateMultiplier, reduced);
            if (reduced && tuning.reducedRateMultiplier <= 0f)
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            else if (isActiveAndEnabled && !particles.isPlaying)
                particles.Play(true);
        }
    }
}
