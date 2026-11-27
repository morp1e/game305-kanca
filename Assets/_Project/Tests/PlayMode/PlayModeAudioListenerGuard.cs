using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    public sealed class PlayModeAudioListenerGuard : MonoBehaviour
    {
        AudioListener fallback;

        void Awake()
        {
            fallback = GetComponent<AudioListener>();
            SceneManager.sceneLoaded += OnSceneLoaded;
            RefreshFallback();
        }

        void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void Update() => RefreshFallback();

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => RefreshFallback();

        void RefreshFallback()
        {
            if (fallback == null) return;
            bool sceneHasListener = Object.FindObjectsByType<AudioListener>(
                FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Any(listener => listener != fallback && listener.isActiveAndEnabled);
            fallback.enabled = !sceneHasListener;
        }
    }
}
