using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    [SetUpFixture]
    public sealed class PlayModeAudioListenerSetup
    {
        GameObject fallback;

        [OneTimeSetUp]
        public void InstallFallbackListener()
        {
            fallback = new GameObject("PlayModeTestAudioListener");
            Object.DontDestroyOnLoad(fallback);
            fallback.AddComponent<AudioListener>();
            fallback.AddComponent<PlayModeAudioListenerGuard>();
        }

        [OneTimeTearDown]
        public void RemoveFallbackListener()
        {
            if (fallback != null) Object.Destroy(fallback);
        }
    }
}
