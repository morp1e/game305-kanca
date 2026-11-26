using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Atmosphere
{
    public sealed class TorchFlicker : MonoBehaviour
    {
        [SerializeField] Light2D pointLight;
        [SerializeField] float baseIntensity = 1f;
        [SerializeField] float baseRadius = 5f;
        [SerializeField, Range(0f, 1f)] float flickerAmount = 0.08f;
        [SerializeField] float frequency = 3f;
        [SerializeField] int seed = 1;

        void Awake()
        {
            if (pointLight == null) pointLight = GetComponent<Light2D>();
        }

        void Update()
        {
            if (pointLight == null) return;
            float time = Time.time;
            pointLight.intensity = TorchFlickerMath.Intensity(time, seed, baseIntensity, flickerAmount, frequency);
            pointLight.pointLightOuterRadius = TorchFlickerMath.Radius(time, seed, baseRadius, flickerAmount, frequency);
        }

        public void Configure(float intensity, float radius, int deterministicSeed)
        {
            baseIntensity = intensity;
            baseRadius = radius;
            seed = deterministicSeed;
        }
    }
}
