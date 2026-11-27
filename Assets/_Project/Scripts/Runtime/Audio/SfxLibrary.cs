using System;
using UnityEngine;

namespace Game.Audio
{
    [CreateAssetMenu(menuName = "Kanca/Audio/SFX Library", fileName = "SfxLibrary")]
    public sealed class SfxLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string eventName;
            public AudioClip[] clips = Array.Empty<AudioClip>();
            [Range(0f, 2f)] public float volume = 1f;
            [Min(0f)] public float pitchRandomness = 0.05f;
            [Min(0f)] public float minimumInterval = 0.04f;
            [Min(0f)] public float gain = 1f;
            [Min(0f)] public float maximumDuration;
        }

        [SerializeField] Entry[] entries = Array.Empty<Entry>();
        [Range(0f, 1f)] public float masterVolume = 1f;
        [Range(0f, 1f)] public float effectsVolume = 1f;
        [Min(1)] public int simultaneousLimit = 12;
        [Min(0f)] public float heavyLandingSpeed = 8f;
        public Entry[] Entries => entries;

        public Entry Find(string eventName)
        {
            if (entries == null) return null;
            for (int i = 0; i < entries.Length; i++)
                if (entries[i] != null && entries[i].eventName == eventName) return entries[i];
            return null;
        }

        public void WarnForMissingClips()
        {
            if (entries == null) return;
            for (int i = 0; i < entries.Length; i++)
                if (entries[i] == null || entries[i].clips == null || entries[i].clips.Length == 0)
                    Debug.LogWarning("[SfxLibrary] Olayda ses yok: " + (entries[i] != null ? entries[i].eventName : "<boş>"), this);
        }
    }
}
