using Game.VFX.Ambient;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.VFX
{
    public sealed class AmbientBeamParticleTests
    {
        [Test]
        public void BeamDustProductionDoesNotCreateOnePixelVerticalStreaks()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<AmbientVfxTuning>(
                "Assets/_Project/Art/VFX/Ambient/AmbientVfx_BeamDust.asset");
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/VFX/Ambient/ambient-pixel.png");
            Assert.That(tuning, Is.Not.Null);
            Assert.That(sprite, Is.Not.Null);

            GameObject fieldObject = new GameObject("BeamDustTest");
            try
            {
                var field = fieldObject.AddComponent<AmbientVfxField>();
                field.Configure(tuning, sprite);
                ParticleSystem.MainModule main = field.System.main;
                float particlePixels = main.startSize.constant * tuning.pixelsPerUnit;
                Assert.That(particlePixels, Is.GreaterThanOrEqualTo(2f), "Beam flecks must be at least 2 square pixels.");
                Assert.That(sprite.bounds.size.x, Is.EqualTo(sprite.bounds.size.y).Within(0.0001f), "Beam flecks must stay square.");
                Assert.That(main.startRotation.constant, Is.EqualTo(0f).Within(0.0001f), "The beam dust renderer must not rotate flecks into vertical streaks.");
            }
            finally
            {
                Object.DestroyImmediate(fieldObject);
            }
        }
    }
}
