using System.Collections;
using System.Linq;
using Game.Core;
using Game.Dialogue;
using Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class SwordVoiceTests
    {
        const string HudPath = "Assets/_Project/Prefabs/UI/GameHud.prefab";
        const string PlayerPath = "Assets/_Project/Prefabs/Player.prefab";
        const string DeathPath = "Assets/_Project/Data/Events/Event_PlayerDeath.asset";
        GameObject hud;
        GameObject player;
        GameEvent death;
        NeroSubtitleBar bar;
        SwordVoice voice;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hud = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(HudPath));
            LogAssert.Expect(LogType.Error, "[GrappleHook] tuning, input, body, hookVisual ve aimCamera atanmalı; kanca çalışmayacak.");
            player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath));
            death = AssetDatabase.LoadAssetAtPath<GameEvent>(DeathPath);
            bar = hud.GetComponentInChildren<NeroSubtitleBar>(true);
            voice = player.GetComponent<SwordVoice>();
            Assert.That(hud, Is.Not.Null);
            Assert.That(player, Is.Not.Null);
            Assert.That(death, Is.Not.Null);
            Assert.That(bar, Is.Not.Null);
            Assert.That(voice, Is.Not.Null);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (player != null) Object.Destroy(player);
            if (hud != null) Object.Destroy(hud);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DeathEvent_ShowsBottomSubtitle_WithoutWorldBubble()
        {
            death.Raise();
            yield return null;
            Assert.That(voice.CurrentLine, Is.Not.Null.And.Not.Empty);
            Assert.That(bar.IsVisible, Is.True);
            Assert.That(bar.Label.GetParsedText(), Does.StartWith("Nero:"));
            var rect = bar.BarRect;
            Assert.That(rect.anchorMin.y, Is.EqualTo(0f));
            Assert.That(rect.anchorMax.y, Is.EqualTo(0f));
            Assert.That(rect.position.y, Is.LessThan(Screen.height * 0.5f));
            Assert.That(GameObject.Find("SwordVoiceBubble"), Is.Null);
            var worldVoiceLabels = Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(label => label.GetComponentInParent<SwordVoice>() != null || label.name.Contains("SwordVoice"))
                .ToArray();
            Assert.That(worldVoiceLabels, Is.Empty);
            Assert.That(bar.Label.font.name, Does.Contain("Pixelify Sans Bitmap"));
        }

        [UnityTest]
        public IEnumerator Subtitle_HidesWhenConfiguredDurationExpires()
        {
            death.Raise();
            yield return null;
            yield return new WaitForSeconds(5.2f);
            Assert.That(bar.IsVisible, Is.False);
            Assert.That(voice.CurrentLine, Is.Null);
        }
    }
}
