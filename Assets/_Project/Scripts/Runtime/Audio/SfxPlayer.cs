using System;
using System.Collections.Generic;
using Game.Settings;
using UnityEngine;
using UnityEngine.Audio;

namespace Game.Audio
{
    public sealed class SfxPlayer : MonoBehaviour
    {
        static SfxPlayer instance;
        readonly List<AudioSource> sources = new List<AudioSource>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        readonly Dictionary<string, int> previousVariant = new Dictionary<string, int>();
        System.Random random = new System.Random();
        SfxLibrary library;
        AudioMixer mixer;
        public SfxLibrary Library => library;
        public static float HeavyLandingSpeed => instance != null && instance.library != null ? instance.library.heavyLandingSpeed : float.MaxValue;
        public static event Action<string> EventRequested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Ensure()
        {
            if (instance != null) return;
            var host = new GameObject("SfxPlayer");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<SfxPlayer>();
        }

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            library = Resources.Load<SfxLibrary>("Audio/SfxLibrary");
            mixer = Resources.Load<AudioMixer>("Audio/GameAudioMixer");
            int count = library != null ? Mathf.Max(1, library.simultaneousLimit) : 12;
            for (int i = 0; i < count; i++)
            {
                var sourceObject = new GameObject("SfxSource_" + i);
                sourceObject.transform.SetParent(transform, false);
                var source = sourceObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                AudioMixerGroup[] groups = mixer != null ? mixer.FindMatchingGroups("SFX") : System.Array.Empty<AudioMixerGroup>();
                source.outputAudioMixerGroup = groups.Length > 0 ? groups[0] : null;
                sources.Add(source);
            }
        }

        void Start() => ApplySavedVolumes();
        void Update() => ApplySavedVolumes();

        public static void ApplySavedVolumes()
        {
            AudioMixer audioMixer = instance != null ? instance.mixer : Resources.Load<AudioMixer>("Audio/GameAudioMixer");
            if (audioMixer == null) return;
            SetMixerVolume(audioMixer, "MasterVolume", PlayerPrefs.GetFloat(SettingsLogic.MasterKey, 1f));
            SetMixerVolume(audioMixer, "MusicVolume", PlayerPrefs.GetFloat(SettingsLogic.MusicKey, 1f));
            SetMixerVolume(audioMixer, "SfxVolume", PlayerPrefs.GetFloat(SettingsLogic.SfxKey, 1f));
        }

        public static float VolumeToDecibels(float value)
        {
            value = Mathf.Clamp01(value);
            return value <= 0f ? -80f : Mathf.Max(-80f, 20f * Mathf.Log10(value));
        }

        static void SetMixerVolume(AudioMixer audioMixer, string parameter, float value)
        {
            audioMixer.SetFloat(parameter, VolumeToDecibels(value));
        }

        public static void Play(string eventName)
        {
            EventRequested?.Invoke(eventName);
            if (instance != null) instance.PlayInternal(eventName);
        }

        void PlayInternal(string eventName)
        {
            if (library == null) return;
            var entry = library.Find(eventName);
            if (entry == null || entry.clips == null || entry.clips.Length == 0)
            {
                Debug.LogWarning("[SfxPlayer] Klip yok: " + eventName);
                return;
            }
            float now = Time.unscaledTime;
            float previous = lastPlayed.TryGetValue(eventName, out float value) ? value : float.NegativeInfinity;
            if (!SfxSelection.CanPlay(now, previous, entry.minimumInterval)) return;
            int last = previousVariant.TryGetValue(eventName, out int old) ? old : -1;
            int pick = SfxSelection.PickVariant(entry.clips.Length, last, random);
            if (pick < 0 || entry.clips[pick] == null) return;
            AudioSource source = null;
            for (int i = 0; i < sources.Count; i++) if (!sources[i].isPlaying) { source = sources[i]; break; }
            if (source == null) return;
            lastPlayed[eventName] = now;
            previousVariant[eventName] = pick;
            source.clip = entry.clips[pick];
            source.volume = Mathf.Clamp01(entry.volume * entry.gain * library.masterVolume * library.effectsVolume);
            source.pitch = 1f + ((float)random.NextDouble() * 2f - 1f) * Mathf.Clamp(entry.pitchRandomness, 0f, 0.5f);
            source.Play();
            if (entry.maximumDuration > 0f && source.clip.length > entry.maximumDuration)
                StartCoroutine(StopAfter(source, entry.maximumDuration));
        }

        System.Collections.IEnumerator StopAfter(AudioSource source, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            if (source != null && source.isPlaying) source.Stop();
        }
    }
}
