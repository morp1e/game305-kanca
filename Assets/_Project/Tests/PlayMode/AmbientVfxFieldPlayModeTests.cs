using Game.Settings;
using Game.VFX.Ambient;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Collections;

namespace Game.Tests.VFX
{
    public sealed class AmbientVfxFieldPlayModeTests
    {
        [UnityTest]
        public IEnumerator FieldUsesBoundedPoolAndUpdatesForReducedEffects()
        {
            PlayerPrefs.SetInt(SettingsLogic.ReducedKey, 0);
            var tuning = ScriptableObject.CreateInstance<AmbientVfxTuning>();
            tuning.poolCapacity = 12;
            tuning.emissionRate = 2f;
            tuning.reducedRateMultiplier = 0.5f;
            tuning.sizePixels = 1f;
            tuning.pixelsPerUnit = 16f;
            var texture = new Texture2D(2, 2);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 16f);
            var gameObject = new GameObject("Ambient field test");
            var field = gameObject.AddComponent<AmbientVfxField>();
            field.Configure(tuning, sprite);

            Assert.That(field.System.main.maxParticles, Is.EqualTo(12));
            Assert.That(field.System.main.startSize.constant, Is.EqualTo(1f / 16f).Within(0.0001f));

            PlayerPrefs.SetInt(SettingsLogic.ReducedKey, 1);
            yield return null;

            Assert.That(field.System.main.maxParticles, Is.EqualTo(6));
            Assert.That(field.System.emission.rateOverTime.constant, Is.EqualTo(1f).Within(0.0001f));

            PlayerPrefs.SetInt(SettingsLogic.ReducedKey, 0);
            Object.Destroy(gameObject);
            Object.Destroy(sprite);
            Object.Destroy(texture);
            Object.Destroy(tuning);
        }
    }
}
