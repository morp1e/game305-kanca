using System.Collections.Generic;
using UnityEngine;

namespace Game.VFX
{
    /// <summary>SpriteRenderer tabanlı tek seferlik piksel parçacıklarını sürer.</summary>
    public sealed class ParticleBurst : MonoBehaviour
    {
        sealed class Particle
        {
            public Transform transform;
            public SpriteRenderer renderer;
            public Vector2 velocity;
            public float remaining;
            public float lifetime;
            public Color color;
        }

        readonly List<Particle> activeParticles = new List<Particle>();
        public int LastEmissionCount { get; private set; }
        public int TotalEmittedCount { get; private set; }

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
                var particleObject = new GameObject("PixelVfxParticle");
                particleObject.transform.position = origin;
                float size = Random.Range(Mathf.Max(0.01f, sizeMin), Mathf.Max(sizeMin, sizeMax));
                particleObject.transform.localScale = Vector3.one * size;
                var renderer = particleObject.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.color = color;
                renderer.sortingOrder = sortingOrder;
                activeParticles.Add(new Particle
                {
                    transform = particleObject.transform,
                    renderer = renderer,
                    velocity = direction * speed,
                    remaining = duration,
                    lifetime = duration,
                    color = color
                });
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
                particle.remaining -= deltaTime;
                if (particle.remaining <= 0f)
                {
                    Destroy(particle.transform.gameObject);
                    activeParticles.RemoveAt(i);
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
                if (particle.transform != null) Destroy(particle.transform.gameObject);
            activeParticles.Clear();
        }
    }
}
