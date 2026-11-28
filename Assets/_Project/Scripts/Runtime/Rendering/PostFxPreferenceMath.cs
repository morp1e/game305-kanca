using UnityEngine;

namespace Game.Rendering
{
    public static class PostFxPreferenceMath
    {
        public const string ReducedEffectsKey = "fx.reduced";

        public static float BloomIntensity(PostFxTuning tuning, bool reduced)
        {
            if (tuning == null) return 0f;
            return Mathf.Clamp01(reduced ? tuning.reducedBloomIntensity : tuning.bloomIntensity);
        }

        public static float FilmGrainIntensity(PostFxTuning tuning, bool reduced)
        {
            if (tuning == null) return 0f;
            return Mathf.Clamp01(reduced ? tuning.reducedFilmGrainIntensity : tuning.filmGrainIntensity);
        }
    }
}
