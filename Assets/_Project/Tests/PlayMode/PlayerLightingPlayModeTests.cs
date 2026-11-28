using Game.Lighting;
using NUnit.Framework;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class PlayerLightingPlayModeTests
    {
        [UnityTest]
        public IEnumerator FollowLightIsDisabledAtZeroIntensity()
        {
            var player = new GameObject("Player");
            var rig = new GameObject("LightingRig");
            var profile = ScriptableObject.CreateInstance<ChurchLightingProfile>();
            var director = rig.AddComponent<LightingDirector>();

            typeof(LightingDirector).GetMethod("Configure").Invoke(director, new object[] { profile, null, player.transform });

            var follow = player.transform.Find("PlayerFollowLight").GetComponent("Light2D");
            var intensity = (float)follow.GetType().GetProperty("intensity").GetValue(follow);
            var enabled = (bool)typeof(Behaviour).GetProperty("enabled").GetValue(follow);
            Assert.That(profile.playerLightIntensity, Is.EqualTo(0f));
            Assert.That(intensity, Is.EqualTo(0f));
            Assert.That(enabled, Is.False);

            Object.Destroy(profile);
            Object.Destroy(player);
            Object.Destroy(rig);
            yield return null;
        }
    }
}
