using UnityEngine;
using UnityEngine.Audio;

namespace Game.Audio
{
    public class AmbiencePlayer : MonoBehaviour
    {
        [SerializeField] AudioClip loop;
        [SerializeField] MusicSettings settings;
        AudioSource source;

        public void Initialize(MusicSettings musicSettings, AudioClip ambienceLoop)
        {
            settings = musicSettings;
            loop = ambienceLoop;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            AudioMixer mixer = Resources.Load<AudioMixer>("Audio/GameAudioMixer");
            AudioMixerGroup[] groups = mixer != null ? mixer.FindMatchingGroups("Music") : System.Array.Empty<AudioMixerGroup>();
            source.outputAudioMixerGroup = groups.Length > 0 ? groups[0] : null;
            source.clip = loop;
            if (loop != null) source.Play();
        }

        void Update()
        {
            if (source == null || settings == null) return;
            source.volume = settings.ambienceVolume;
        }
    }
}
