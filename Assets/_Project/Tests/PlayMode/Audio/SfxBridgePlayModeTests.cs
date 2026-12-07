using System.Collections;
using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Boss;
using Game.Audio;
using Game.Combat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityObject = UnityEngine.Object;

namespace Game.Tests.Audio
{
    public class SfxBridgePlayModeTests
    {
        [UnityTest]
        public IEnumerator SlashStartedRequestsSwingSound()
        {
            var played = new List<string>();
            SfxPlayer.EventRequested += Capture;
            var host = new GameObject("sword-audio-bridge-test");
            try
            {
                var sword = host.AddComponent<SwordAttack>();
                host.AddComponent<SfxEventBridge>();
                var field = typeof(PlayerCombat).GetField("SlashStarted", BindingFlags.Instance | BindingFlags.NonPublic);
                var handler = (Action<int, Vector2, float, float, float, float, float>)field.GetValue(sword);
                handler.Invoke(0, Vector2.zero, 0f, 0f, 0f, 0f, 0f);
                yield return null;
                CollectionAssert.Contains(played, "sword_swing");
            }
            finally
            {
                SfxPlayer.EventRequested -= Capture;
                UnityObject.Destroy(host);
            }
            void Capture(string eventName) => played.Add(eventName);
        }

        [UnityTest]
        public IEnumerator BlockedHitRequestsShieldSound()
        {
            string played = null;
            SfxPlayer.EventRequested += Capture;
            var host = new GameObject("bridge-test");
            try
            {
                host.AddComponent<SfxEventBridge>().NotifyBlockedHit();
                yield return null;
                Assert.That(played, Is.EqualTo("sword_hit_shield"));
            }
            finally
            {
                SfxPlayer.EventRequested -= Capture;
                UnityObject.Destroy(host);
            }
            void Capture(string eventName) => played = eventName;
        }

        [UnityTest]
        public IEnumerator HookStickRequestsStickSound()
        {
            string played = null;
            SfxPlayer.EventRequested += Capture;
            var host = new GameObject("bridge-test");
            try
            {
                host.AddComponent<SfxEventBridge>().NotifyHookStuck();
                yield return null;
                Assert.That(played, Is.EqualTo("hook_stick_stone"));
            }
            finally
            {
                SfxPlayer.EventRequested -= Capture;
                UnityObject.Destroy(host);
            }
            void Capture(string eventName) => played = eventName;
        }

        [UnityTest]
        public IEnumerator BossEventsRequestTheirSounds()
        {
            var played = new List<string>();
            SfxPlayer.EventRequested += Capture;
            var host = new GameObject("boss-audio-bridge-test");
            try
            {
                host.AddComponent<BossBrain>();
                host.AddComponent<SfxEventBridge>();
                Raise(host.GetComponent<BossBrain>(), "SlamStarted");
                Raise(host.GetComponent<BossBrain>(), "ShockwaveStarted");
                Raise(host.GetComponent<BossBrain>(), "ShieldBashStarted");
                Raise(host.GetComponent<BossBrain>(), "ChargeStarted");
                yield return null;
                CollectionAssert.AreEqual(
                    new[] { "boss_slam", "shockwave_rumble", "shield_bash", "shield_bash" }, played);
            }
            finally
            {
                SfxPlayer.EventRequested -= Capture;
                UnityObject.Destroy(host);
            }

            void Capture(string eventName) => played.Add(eventName);
        }

        static void Raise(BossBrain boss, string eventName)
        {
            var field = typeof(BossBrain).GetField(eventName, BindingFlags.Instance | BindingFlags.NonPublic);
            ((Action)field.GetValue(boss)).Invoke();
        }
    }
}
