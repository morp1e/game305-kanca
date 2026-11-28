using UnityEngine;

namespace Game.Rendering
{
    [CreateAssetMenu(menuName = "Kanca/Rendering/Post FX Tuning")]
    public sealed class PostFxTuning : ScriptableObject
    {
        [Range(0f, 1f)] public float bloomIntensity = 0.22f;
        [Min(0f)] public float bloomThreshold = 1.35f;
        [Range(0f, 1f)] public float reducedBloomIntensity = 0.06f;
        [Range(0f, 1f)] public float filmGrainIntensity = 0.015f;
        [Range(0f, 1f)] public float reducedFilmGrainIntensity;
        [Range(0f, 1f)] public float vignetteIntensity = 0.16f;
        [Range(0f, 1f)] public float bloomScatter = 0.55f;
        [Range(0f, 1f)] public float vignetteSmoothness = 0.55f;
        [Range(-100f, 100f)] public float contrast = 8f;
        [Range(-100f, 100f)] public float saturation = -12f;
        public Color colorFilter = new Color(0.94f, 0.92f, 1f, 1f);
        public Color lift = new Color(0.98f, 0.98f, 1.025f, 0f);
        public Color gamma = new Color(1.01f, 0.99f, 1.02f, 0f);
        public Color gain = new Color(1.035f, 1.005f, 0.975f, 0f);
        public Color bloomTint = new Color(1f, 0.82f, 0.56f, 1f);
    }
}
