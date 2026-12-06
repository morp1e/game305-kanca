using System;
using System.Collections;
using Game.Core;
using Game.Player;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace Game.Audio
{
    public class MusicPlayer : MonoBehaviour
    {
        public static MusicPlayer Instance { get; private set; }

        [SerializeField] AudioClip churchTrack;
        [SerializeField] AudioClip bossTrack;
        [SerializeField] AudioClip ambienceTrack;
        [SerializeField] MusicSettings settings;
        [SerializeField] StringEvent bossStarted;
        [SerializeField] GameEvent bossDefeated;
        [SerializeField] GameEvent playerRespawned;

        readonly AudioSource[] sources = new AudioSource[2];
        readonly float[] mixVolumes = new float[2];
        AudioLowPassFilter lowPass;
        Coroutine fadeRoutine;
        Coroutine duckRoutine;
        int activeSource;
        float duckEnvelope = 1f;
        MusicTrack currentTrack;
        MusicTrack requestedTrack;
        PlayerHealth[] subscribedPlayers = Array.Empty<PlayerHealth>();
        bool eventsBound;
        bool hasStarted;

        public MusicTrack CurrentTrack => currentTrack;
        public event Action<MusicTrack> TrackChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void CreatePersistentPlayer()
        {
            if (Instance != null) return;
            GameObject prefab = Resources.Load<GameObject>("Music/MusicPlayer");
            if (prefab != null) Instantiate(prefab);
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            for (int i = 0; i < sources.Length; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
                sources[i].loop = true;
                sources[i].spatialBlend = 0f;
                AudioMixer mixer = Resources.Load<AudioMixer>("Audio/GameAudioMixer");
                AudioMixerGroup[] groups = mixer != null ? mixer.FindMatchingGroups("Music") : Array.Empty<AudioMixerGroup>();
                sources[i].outputAudioMixerGroup = groups.Length > 0 ? groups[0] : null;
            }
            lowPass = gameObject.AddComponent<AudioLowPassFilter>();
            lowPass.cutoffFrequency = 22000f;

            AmbiencePlayer ambience = gameObject.AddComponent<AmbiencePlayer>();
            ambience.Initialize(settings, ambienceTrack);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void Start()
        {
            if (settings == null)
            {
                Debug.LogError("MusicSettings atanmamış. MusicFactory ile oynatıcıyı yeniden kurun.", this);
                return;
            }
            PlayInitialTrack();
            RegisterPlayers();
            hasStarted = true;
            RegisterEventChannels();
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            UnregisterEventChannels();
            UnregisterPlayers();
            Instance = null;
        }

        public void SetEventChannels(StringEvent started, GameEvent defeated, GameEvent respawned)
        {
            UnregisterEventChannels();
            bossStarted = started;
            bossDefeated = defeated;
            playerRespawned = respawned;
            if (hasStarted) RegisterEventChannels();
        }

        void RegisterEventChannels()
        {
            if (eventsBound) return;
            bossStarted?.Register(OnBossStarted);
            bossDefeated?.Register(OnBossDefeated);
            playerRespawned?.Register(OnPlayerRespawned);
            eventsBound = true;
        }

        void UnregisterEventChannels()
        {
            if (!eventsBound) return;
            bossStarted?.Unregister(OnBossStarted);
            bossDefeated?.Unregister(OnBossDefeated);
            playerRespawned?.Unregister(OnPlayerRespawned);
            eventsBound = false;
        }

        void Update()
        {
            sources[0].volume = mixVolumes[0] * duckEnvelope;
            sources[1].volume = mixVolumes[1] * duckEnvelope;
        }

        void PlayInitialTrack()
        {
            currentTrack = MusicTrack.Church;
            requestedTrack = MusicTrack.Church;
            sources[0].clip = churchTrack;
            mixVolumes[0] = settings.churchVolume;
            if (churchTrack != null) sources[0].Play();
        }

        public void ChangeTrack(MusicTrack track)
        {
            AudioClip requested = track == MusicTrack.Boss ? bossTrack : churchTrack;
            if (requested == null || requestedTrack == track) return;
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            requestedTrack = track;
            fadeRoutine = StartCoroutine(Crossfade(requested, track));
        }

        IEnumerator Crossfade(AudioClip requested, MusicTrack track)
        {
            int incomingIndex = 1 - activeSource;
            AudioSource outgoing = sources[activeSource];
            AudioSource incoming = sources[incomingIndex];
            incoming.Stop();
            incoming.clip = requested;
            mixVolumes[incomingIndex] = 0f;
            incoming.Play();

            float duration = settings.crossfadeSeconds;
            float elapsed = 0f;
            float outgoingStart = mixVolumes[activeSource];
            float incomingTarget = track == MusicTrack.Boss
                ? settings.bossVolume
                : settings.churchVolume;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = duration <= 0f ? 1f : elapsed / duration;
                mixVolumes[activeSource] = outgoingStart * MusicStateLogic.OutgoingWeight(progress);
                mixVolumes[incomingIndex] = incomingTarget * MusicStateLogic.IncomingWeight(progress);
                yield return null;
            }

            outgoing.Stop();
            mixVolumes[activeSource] = 0f;
            mixVolumes[incomingIndex] = incomingTarget;
            activeSource = incomingIndex;
            currentTrack = track;
            requestedTrack = track;
            fadeRoutine = null;
            TrackChanged?.Invoke(currentTrack);
        }

        void OnBossStarted(string bossName)
        {
            ChangeTrack(MusicStateLogic.OnBossStarted());
        }

        void OnBossDefeated()
        {
            ChangeTrack(MusicStateLogic.OnBossDefeated());
        }

        void OnPlayerRespawned()
        {
            ChangeTrack(MusicStateLogic.OnPlayerRespawned());
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ChangeTrack(MusicTrack.Church);
            RegisterPlayers();
        }

        void RegisterPlayers()
        {
            UnregisterPlayers();
            subscribedPlayers = FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);
            foreach (PlayerHealth player in subscribedPlayers) player.Died += OnPlayerDied;
        }

        void UnregisterPlayers()
        {
            foreach (PlayerHealth player in subscribedPlayers)
                if (player != null) player.Died -= OnPlayerDied;
            subscribedPlayers = Array.Empty<PlayerHealth>();
        }

        void OnPlayerDied()
        {
            if (duckRoutine != null) StopCoroutine(duckRoutine);
            duckRoutine = StartCoroutine(DuckAfterDeath());
        }

        IEnumerator DuckAfterDeath()
        {
            float duration = settings.deathDuckSeconds;
            float targetCutoff = settings.deathLowPassHz;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
                duckEnvelope = Mathf.Lerp(1f, settings.deathDuckVolume, progress);
                lowPass.cutoffFrequency = Mathf.Lerp(22000f, targetCutoff, progress);
                yield return null;
            }

            float recovery = settings.recoverySeconds;
            elapsed = 0f;
            while (elapsed < recovery)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = recovery <= 0f ? 1f : Mathf.Clamp01(elapsed / recovery);
                duckEnvelope = Mathf.Lerp(settings.deathDuckVolume, 1f, progress);
                lowPass.cutoffFrequency = Mathf.Lerp(targetCutoff, 22000f, progress);
                yield return null;
            }

            duckEnvelope = 1f;
            lowPass.cutoffFrequency = 22000f;
            duckRoutine = null;
        }
    }
}
