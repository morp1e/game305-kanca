using System.Collections.Generic;
using UnityEngine.Pool;
using UnityEngine;

namespace Game.VFX
{
    /// <summary>SpriteRenderer tabanlı tek seferlik piksel parçacıklarını sürer.</summary>
    public sealed class ParticleBurst : MonoBehaviour
    {
        sealed class Particle
        {
            public GameObject gameObject;
            public Transform transform;
            public SpriteRenderer renderer;
            public Vector2 velocity;
            public float remaining;
            public float lifetime;
            public Color color;
        }

        readonly List<Particle> activeParticles = new List<Particle>();
        ObjectPool<Particle> particlePool;
        public int LastEmissionCount { get; private set; }
        public int TotalEmittedCount { get; private set; }
        public int ActiveParticleCount => activeParticles.Count;
        public int PooledParticleCount => particlePool != null ? particlePool.CountInactive : 0;

        void Awake()
        {
            particlePool = new ObjectPool<Particle>(CreateParticle, OnGetParticle, OnReleaseParticle,
                OnDestroyParticle, true, 16, 512);
        }

        Particle CreateParticle()
        {
            var particle = new Particle();
            CreateParticleObject(particle);
            return particle;
        }

        static void CreateParticleObject(Particle particle)
        {
            var particleObject = new GameObject("PixelVfxParticle");
            particle.gameObject = particleObject;
            particle.transform = particleObject.transform;
            particle.renderer = particleObject.AddComponent<SpriteRenderer>();
            particleObject.SetActive(false);
        }

        static void OnGetParticle(Particle particle)
        {
            // Scene unload can destroy an inactive pooled object while its C# record survives.
            if (particle.gameObject == null) CreateParticleObject(particle);
            particle.gameObject.SetActive(true);
        }

        static void OnReleaseParticle(Particle particle)
        {
            particle.renderer.sprite = null;
            particle.gameObject.SetActive(false);
        }

        static void OnDestroyParticle(Particle particle)
        {
            if (particle.gameObject != null) Destroy(particle.gameObject);
        }

        public void Emit(Sprite sprite, Vector2 origin, int count, float lifetime, float speed, Color color,
            float sizeMin, float sizeMax, int sortingOrder)
        {
            LastEmissionCount = 0;
            if (sprite == null || count <= 0) return;

            float duration = Mathf.Max(0.01f, lifetime);
            for (int i = 0; i < count; i++)
            {
                Vector2 direction = Random.insideUnitCircle.normalized;
                if (direction.sqrMagnitude < 0.01f) direction = Vector2.up;
                Particle particle = particlePool.Get();
                var particleObject = particle.gameObject;
                particleObject.transform.SetParent(null);
                particleObject.transform.position = origin;
                float size = Random.Range(Mathf.Max(0.01f, sizeMin), Mathf.Max(sizeMin, sizeMax));
                particleObject.transform.localScale = Vector3.one * size;
                var renderer = particle.renderer;
                renderer.sprite = sprite;
                renderer.color = color;
                renderer.sortingOrder = sortingOrder;
                particle.velocity = direction * speed;
                particle.remaining = duration;
                particle.lifetime = duration;
                particle.color = color;
                activeParticles.Add(particle);
                LastEmissionCount++;
                TotalEmittedCount++;
            }
        }

        void Update()
        {
            float deltaTime = Time.deltaTime;
            for (int i = activeParticles.Count - 1; i >= 0; i--)
            {
                Particle particle = activeParticles[i];
                // Detached particles belong to their scene and may be destroyed on unload.
                if (particle.gameObject == null)
                {
                    activeParticles.RemoveAt(i);
                    continue;
                }

                particle.remaining -= deltaTime;
                if (particle.remaining <= 0f)
                {
                    activeParticles.RemoveAt(i);
                    particlePool.Release(particle);
                    continue;
                }

                particle.transform.position += (Vector3)(particle.velocity * deltaTime);
                Color color = particle.color;
                color.a *= Mathf.Clamp01(particle.remaining / particle.lifetime);
                particle.renderer.color = color;
            }
        }

        void OnDestroy()
        {
            foreach (Particle particle in activeParticles)
                OnDestroyParticle(particle);
            activeParticles.Clear();
            particlePool?.Clear();
        }
    }
}
