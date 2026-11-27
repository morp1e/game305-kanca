using UnityEngine;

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
            source.clip = loop;
            if (loop != null) source.Play();
        }

        void Update()
        {
            if (source == null || settings == null) return;
            source.volume = Mathf.Clamp01(PlayerPrefs.GetFloat("audio.master", 1f))
                * Mathf.Clamp01(PlayerPrefs.GetFloat("audio.music", 1f))
                * settings.ambienceVolume;
        }
    }
}
