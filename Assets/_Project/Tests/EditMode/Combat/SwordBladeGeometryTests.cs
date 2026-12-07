using Game.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.Combat
{
    public sealed class SwordBladeGeometryTests
    {
        [Test]
        public void HitboxLengthTracksOpaqueSpriteFromGripToTipWithinTwoPixels()
        {
            AssetDatabase.ImportAsset("Assets/_Project/Art/Props/Sword/nero_sword.png",
                ImportAssetOptions.ForceSynchronousImport);
            var tuning = AssetDatabase.LoadAssetAtPath<SwordTuning>("Assets/_Project/Data/Tuning/SwordTuning.asset");
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Props/Sword/nero_sword.png");
            Assert.That(tuning, Is.Not.Null);
            Assert.That(sprite, Is.Not.Null);
            Assert.That(sprite.texture.isReadable, Is.True, "Props visual factory must enable alpha-bound measurement.");
            Assert.That(tuning.bladeSprite, Is.SameAs(sprite), "Tuning must point at the sprite used by SwordVisual.");

            float sourcePixels = SwordBladeGeometry.OpaqueBladePixels(sprite);
            float visibleLength = sourcePixels * tuning.bladeVisualScale / sprite.pixelsPerUnit;
            float capsuleLength = tuning.BladeHitboxLength(tuning.bladeRadius);
            float outerTipOverrunPixels = (capsuleLength + tuning.bladeRadius - visibleLength) * sprite.pixelsPerUnit;

            Assert.That(capsuleLength, Is.EqualTo(visibleLength + visibleLength * tuning.bladeHitboxMarginFraction - tuning.bladeRadius).Within(0.0001f));
            Assert.That(outerTipOverrunPixels, Is.GreaterThanOrEqualTo(0f));
            Assert.That(outerTipOverrunPixels, Is.LessThanOrEqualTo(2f), "Capsule end must stay within two virtual pixels of the rendered tip.");
        }
    }
}
