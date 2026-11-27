using System.Collections;
using System.Reflection;
using Game.Audio;
using Game.Boss;
using Game.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.Audio
{
    public class MusicPlayerPlayModeTests
    {
        GameObject arenaObject;
        GameEvent defeated;
        GameEvent respawned;
        StringEvent started;
        MusicSettings settings;
        BossDefinition definition;
        MusicPlayer player;
        StringEvent originalStarted;
        GameEvent originalDefeated;
        GameEvent originalRespawned;
        float originalCrossfade;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return null;
            player = MusicPlayer.Instance;
            Assert.IsNotNull(player, "MusicFactory prefabının kalıcı oynatıcısı yüklenmiş olmalı.");
            originalStarted = (StringEvent)Get(player, "bossStarted");
            originalDefeated = (GameEvent)Get(player, "bossDefeated");
            originalRespawned = (GameEvent)Get(player, "playerRespawned");
            settings = (MusicSettings)Get(player, "settings");
            originalCrossfade = settings.crossfadeSeconds;
            settings.crossfadeSeconds = 0.05f;

            started = ScriptableObject.CreateInstance<StringEvent>();
            defeated = ScriptableObject.CreateInstance<GameEvent>();
            respawned = ScriptableObject.CreateInstance<GameEvent>();
            definition = ScriptableObject.CreateInstance<BossDefinition>();
            player.SetEventChannels(started, defeated, respawned);
            player.ChangeTrack(MusicTrack.Church);
            yield return new WaitUntil(() => player.CurrentTrack == MusicTrack.Church);

            arenaObject = new GameObject("BossArenaTest");
            arenaObject.SetActive(false);
            BossArena arena = arenaObject.AddComponent<BossArena>();
            Set(arena, "definition", definition);
            Set(arena, "fightStarted", started);
            Set(arena, "bossDefeated", defeated);
            Set(arena, "playerRespawn", respawned);
            arenaObject.SetActive(true);

            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (arenaObject != null) Object.Destroy(arenaObject);
            player.SetEventChannels(originalStarted, originalDefeated, originalRespawned);
            settings.crossfadeSeconds = originalCrossfade;
            Object.Destroy(definition);
            Object.Destroy(started);
            Object.Destroy(defeated);
            Object.Destroy(respawned);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ArenaEntryStartsBossTrackAndPlayerResetReturnsToChurch()
        {
            Assert.AreEqual(MusicTrack.Church, player.CurrentTrack);

            arenaObject.GetComponent<BossArena>().StartFight();
            yield return new WaitUntil(() => player.CurrentTrack == MusicTrack.Boss);
            Assert.AreEqual(MusicTrack.Boss, player.CurrentTrack);

            respawned.Raise();
            yield return new WaitUntil(() => player.CurrentTrack == MusicTrack.Church);
            Assert.AreEqual(MusicTrack.Church, player.CurrentTrack);
        }

        [UnityTest]
        public IEnumerator BossDefeatReturnsToChurchTrack()
        {
            arenaObject.GetComponent<BossArena>().StartFight();
            yield return new WaitUntil(() => player.CurrentTrack == MusicTrack.Boss);

            defeated.Raise();
            yield return new WaitUntil(() => player.CurrentTrack == MusicTrack.Church);
            Assert.AreEqual(MusicTrack.Church, player.CurrentTrack);
        }

        static void Set(object target, string fieldName, object value)
        {
            target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        static object Get(object target, string fieldName)
        {
            return target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        }
    }
}
