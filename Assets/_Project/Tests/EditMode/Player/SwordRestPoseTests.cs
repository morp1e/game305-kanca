using Game.Player;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Player
{
    public class SwordRestPoseTests
    {
        [Test]
        public void RestBlade_TipStaysAboveFeet()
        {
            var tuning = ScriptableObject.CreateInstance<PlayerRigTuning>();
            try
            {
                // Gövde merkezi 0; ayaklar Visual kökünde -0.9. Varsayılan bıçak 1.4 birim, kabza pivotu %13.
                const float feet = -0.9f;
                float bladeReach = 1.4f * (1f - 0.13f);
                float tipY = tuning.swordRestHand.y + Mathf.Sin(tuning.swordRestBladeAngle * Mathf.Deg2Rad) * bladeReach;
                Assert.That(tipY, Is.GreaterThan(feet + 0.2f), "dinlenmede kılıç ucu zemine gömülüyor");
                Assert.That(tuning.swordRestBladeAngle, Is.LessThan(0f), "dinlenmede bıçak aşağı-ileri durmalı");
                Assert.That(tuning.swordRestPose, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(tuning);
            }
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void RestBladeLocalAngle_ProducesRequestedWorldAngle(int facing)
        {
            var parent = new GameObject("Pivot");
            var child = new GameObject("HandTip");
            try
            {
                child.transform.SetParent(parent.transform, false);
                float armWorld = facing > 0 ? -60f : -120f;
                float bladeWorld = facing > 0 ? -55f : ArmAimMath.MirrorAngle(-55f);
                parent.transform.rotation = Quaternion.Euler(0f, 0f, armWorld);
                parent.transform.localScale = new Vector3(1f, facing, 1f);
                child.transform.localRotation = Quaternion.Euler(0f, 0f, PlayerArmRig.RestBladeLocalAngle(armWorld, bladeWorld, facing));
                Vector2 right = child.transform.TransformVector(Vector3.right);
                float visual = Mathf.Atan2(right.y, right.x) * Mathf.Rad2Deg;
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(visual, bladeWorld)), Is.LessThan(0.5f));
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }

        [Test]
        public void BladeSorting_RaisedSwingGoesBehindBody()
        {
            Assert.That(PlayerArmRig.BladeSortingOrder(null, 1, 40f), Is.EqualTo(2), "dinlenmede kılıç elde, gövde önünde");
            Assert.That(PlayerArmRig.BladeSortingOrder(80f, 1, 40f), Is.EqualTo(0), "baş üstü hazırlıkta bıçak başın arkasında");
            Assert.That(PlayerArmRig.BladeSortingOrder(-20f, 1, 40f), Is.EqualTo(2), "ileri-aşağı savuruşta bıçak önde");
            Assert.That(PlayerArmRig.BladeSortingOrder(100f, -1, 40f), Is.EqualTo(0), "sola bakarken aynalı baş üstü");
            Assert.That(PlayerArmRig.BladeSortingOrder(200f, -1, 40f), Is.EqualTo(2));
        }
    }
}
