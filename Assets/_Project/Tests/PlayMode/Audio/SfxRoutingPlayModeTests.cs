using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Audio;
using Game.Combat;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.TestTools;

namespace Game.Tests.Audio
{
    public class SfxRoutingPlayModeTests
    {
        readonly List<GameObject> objects = new List<GameObject>();
        readonly List<ScriptableObject> assets = new List<ScriptableObject>();
        readonly List<string> requested = new List<string>();
        AudioMixer mixer;
        float oldMaster, oldMusic, oldSfx;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            oldMaster = PlayerPrefs.GetFloat("audio.master", 1f);
            oldMusic = PlayerPrefs.GetFloat("audio.music", 1f);
            oldSfx = PlayerPrefs.GetFloat("audio.sfx", 1f);
            requested.Clear();
            mixer = Resources.Load<AudioMixer>("Audio/GameAudioMixer");
            Assert.That(mixer, Is.Not.Null);
            SfxPlayer.EventRequested += OnEventRequested;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SfxPlayer.EventRequested -= OnEventRequested;
            PlayerPrefs.SetFloat("audio.master", oldMaster);
            PlayerPrefs.SetFloat("audio.music", oldMusic);
            PlayerPrefs.SetFloat("audio.sfx", oldSfx);
            SfxPlayer.ApplySavedVolumes();
            foreach (GameObject item in objects) if (item != null) UnityEngine.Object.Destroy(item);
            objects.Clear();
            foreach (ScriptableObject asset in assets) if (asset != null) UnityEngine.Object.Destroy(asset);
            assets.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator SavedSliderValuesUpdateMusicAndSfxMixerParameters()
        {
            PlayerPrefs.SetFloat("audio.master", 0.25f);
            PlayerPrefs.SetFloat("audio.music", 0.5f);
            PlayerPrefs.SetFloat("audio.sfx", 0f);
            SfxPlayer.ApplySavedVolumes();
            yield return null;

            Assert.That(mixer.GetFloat("MasterVolume", out float master), Is.True);
            Assert.That(master, Is.EqualTo(-12.0412f).Within(0.01f));
            Assert.That(mixer.GetFloat("MusicVolume", out float music), Is.True);
            Assert.That(music, Is.EqualTo(-6.0206f).Within(0.01f));
            Assert.That(mixer.GetFloat("SfxVolume", out float sfx), Is.True);
            Assert.That(sfx, Is.EqualTo(-80f).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator OneSwordSlashRequestsOnePooledSfx()
        {
            var host = new GameObject("SwordSfxTest");
            objects.Add(host);
            SwordAttack sword = host.AddComponent<SwordAttack>();
            host.AddComponent<SfxEventBridge>();
            yield return null;

            FieldInfo slashEvent = typeof(PlayerCombat).GetField("SlashStarted", BindingFlags.Instance | BindingFlags.NonPublic);
            var callback = (Action<int, Vector2, float, float, float, float, float>)slashEvent.GetValue(sword);
            callback(0, Vector2.zero, 0f, 90f, 0.1f, 0.2f, 1f);

            Assert.That(requested.FindAll(name => name == "sword_swing").Count, Is.EqualTo(1));
            SfxLibrary.Entry entry = Resources.Load<SfxLibrary>("Audio/SfxLibrary").Find("sword_swing");
            AudioSource[] sources = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
            Assert.That(Array.Exists(sources, source => source.isPlaying && Array.IndexOf(entry.clips, source.clip) >= 0
                && source.outputAudioMixerGroup != null && source.outputAudioMixerGroup.name == "SFX"), Is.True,
                "Savuruş sesi SFX mixer grubuna yöneltilen havuz kaynağından çalmalı.");
        }

        [UnityTest]
        public IEnumerator PlayerDeathRequestsDeathVariant()
        {
            var host = new GameObject("PlayerDeathSfxTest");
            objects.Add(host);
            host.SetActive(false);
            host.AddComponent<Rigidbody2D>();
            host.AddComponent<BoxCollider2D>();
            PlayerHealth health = host.AddComponent<PlayerHealth>();
            host.AddComponent<SfxEventBridge>();
            PlayerMovementTuning tuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            assets.Add(tuning);
            host.GetComponent<PlayerMotor>().SetMovementTuning(tuning);
            host.SetActive(true);
            yield return null;

            health.TakeHazardHit();

            Assert.That(requested, Does.Contain("player_death"));
            yield return null;
        }

        void OnEventRequested(string eventName) => requested.Add(eventName);
    }
}
