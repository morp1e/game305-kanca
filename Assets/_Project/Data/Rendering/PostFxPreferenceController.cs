using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Rendering
{
    [DisallowMultipleComponent]
    public sealed class PostFxPreferenceController : MonoBehaviour
    {
        [SerializeField] Volume volume;
        [SerializeField] PostFxTuning tuning;

        Bloom bloom;
        FilmGrain filmGrain;
        int lastReducedState = -1;

        public void Configure(Volume targetVolume, PostFxTuning postFxTuning)
        {
            volume = targetVolume;
            tuning = postFxTuning;
            ResolveOverrides();
            RefreshPreference(true);
        }

        void OnEnable()
        {
            ResolveOverrides();
            RefreshPreference(true);
        }

        void Update() => RefreshPreference(false);

        void ResolveOverrides()
        {
            bloom = null;
            filmGrain = null;
            if (volume == null || volume.profile == null) return;
            volume.profile.TryGet(out bloom);
            volume.profile.TryGet(out filmGrain);
        }

        void RefreshPreference(bool force)
        {
            if (tuning == null || volume == null) return;
            int reducedState = PlayerPrefs.GetInt(PostFxPreferenceMath.ReducedEffectsKey, 0) == 1 ? 1 : 0;
            if (!force && reducedState == lastReducedState) return;
            lastReducedState = reducedState;
            if (bloom != null) bloom.intensity.value = PostFxPreferenceMath.BloomIntensity(tuning, reducedState == 1);
            if (filmGrain != null) filmGrain.intensity.value = PostFxPreferenceMath.FilmGrainIntensity(tuning, reducedState == 1);
        }
    }
}
