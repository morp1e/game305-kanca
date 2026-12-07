using System.Reflection;
using Game.Hook;
using Game.Player;
using Game.Visual;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class PlayerAnimDriverTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void LocomotionAndDamageStatesChooseExpectedClips()
        {
            Assert.AreEqual("idle", PlayerAnimDriver.SelectClip(Vector2.zero, true, false, false, false, 0.1f));
            Assert.AreEqual("run", PlayerAnimDriver.SelectClip(Vector2.right, true, false, false, false, 0.1f));
            Assert.AreEqual("jump", PlayerAnimDriver.SelectClip(Vector2.up, false, false, false, false, 0.1f));
            Assert.AreEqual("fall", PlayerAnimDriver.SelectClip(Vector2.down, false, false, false, false, 0.1f));
            Assert.AreEqual("wall_slide", PlayerAnimDriver.SelectClip(Vector2.down, false, true, false, false, 0.1f));
            Assert.AreEqual("hurt", PlayerAnimDriver.SelectClip(Vector2.zero, true, false, true, false, 0.1f));
            Assert.AreEqual("death", PlayerAnimDriver.SelectClip(Vector2.zero, true, false, true, true, 0.1f));
        }

        [Test]
        public void FacingDirectionMapsToSpriteFlipWithoutChangingClipChoice()
        {
            Assert.IsTrue(PlayerAnimDriver.IsFacingLeft(-1));
            Assert.IsFalse(PlayerAnimDriver.IsFacingLeft(1));
            Assert.AreEqual(
                PlayerAnimDriver.SelectClip(Vector2.right, true, false, false, false, 0.1f),
                PlayerAnimDriver.SelectClip(Vector2.left, true, false, false, false, 0.1f));
        }

        [TestCase(1, -1, -1)]
        [TestCase(-1, 1, 1)]
        public void WallSlideFacingFollowsWallThenReturnsToAim(int aimFacing, int wallDirection, int expected)
        {
            Assert.AreEqual(expected, PlayerArmRig.ResolveFacing(aimFacing, true, wallDirection));
            Assert.AreEqual(aimFacing, PlayerArmRig.ResolveFacing(aimFacing, false, wallDirection));
        }

        [TestCase("john-sheet_25", 25)]
        [TestCase("john-sheet_35", 35)]
        public void AttackSpriteNameMapsToSourceFrame(string spriteName, int expected)
        {
            Assert.IsTrue(PlayerAnimDriver.TrySourceFrameIndex(spriteName, out int frame));
            Assert.AreEqual(expected, frame);
            Assert.IsFalse(PlayerAnimDriver.TrySourceFrameIndex("john-sheet", out _));
        }

        [TestCase(0, false, "attack_1")]
        [TestCase(1, false, "attack_2")]
        [TestCase(2, false, "attack_3")]
        [TestCase(8, false, "attack_3")]
        [TestCase(0, true, "air_attack")]
        [TestCase(2, true, "air_attack")]
        public void SwordAttackStepSelectsGroundComboOrAirClip(int step, bool airborne, string expected)
        {
            Assert.AreEqual(expected, PlayerAnimDriver.SelectAttackClip(step, airborne));
        }

        [Test]
        public void HookStateSelectsGripAndFlightClips()
        {
            Assert.AreEqual("pull_hold", PlayerAnimDriver.SelectHookClip(HookState.Stuck));
            Assert.AreEqual("pull", PlayerAnimDriver.SelectHookClip(HookState.Pulling));
            Assert.AreEqual("air", PlayerAnimDriver.SelectHookClip(HookState.Launch));
            Assert.IsNull(PlayerAnimDriver.SelectHookClip(HookState.InHand));
        }

        [Test]
        public void PullLeanSubtractsPerFrameSpriteLeanToAlignThirtySixtyAndHorizontalRopes()
        {
            AssertAligned(30f, 27f);
            AssertAligned(60f, 31f);
            AssertAligned(90f, 35f);
            AssertAligned(60f, 78.1f);
            Assert.That(PlayerAnimDriver.PullRootLean(Vector2.up, 1, 27f, 90f), Is.EqualTo(-27f).Within(.01f));
        }

        static void AssertAligned(float ropeAngle, float spriteLean)
        {
            Vector2 rope = new Vector2(Mathf.Sin(ropeAngle * Mathf.Deg2Rad), Mathf.Cos(ropeAngle * Mathf.Deg2Rad));
            float added = PlayerAnimDriver.PullRootLean(rope, 1, spriteLean, 90f);
            Assert.That(added + spriteLean, Is.EqualTo(ropeAngle).Within(.01f));
        }

        [Test]
        public void LandingClipRequiresAirborneContactOutsideHookAndHurtStates()
        {
            Assert.IsTrue(PlayerAnimDriver.CanPlayLanding(true, false, false));
            Assert.IsFalse(PlayerAnimDriver.CanPlayLanding(false, false, false));
            Assert.IsFalse(PlayerAnimDriver.CanPlayLanding(true, true, false));
            Assert.IsFalse(PlayerAnimDriver.CanPlayLanding(true, false, true));
        }

        [Test]
        public void ArmSpritesFollowBodySetWithoutChangingHandTips()
        {
            var hookArm = new GameObject("HookArm");
            var swordArm = new GameObject("SwordArm");
            var hookSprite = new GameObject("Sprite");
            var swordSprite = new GameObject("Sprite");
            hookSprite.transform.SetParent(hookArm.transform, false);
            swordSprite.transform.SetParent(swordArm.transform, false);
            hookSprite.AddComponent<SpriteRenderer>();
            swordSprite.AddComponent<SpriteRenderer>();
            var handTip = new GameObject("HandTip");
            handTip.transform.SetParent(hookArm.transform, false);

            try
            {
                var configure = typeof(Game.Editor.Sandbox.PrefabFactory).GetMethod(
                    "ConfigureArmSpriteVisibility", BindingFlags.Static | BindingFlags.NonPublic);
                configure.Invoke(null, new object[] { hookArm, swordArm, true });

                Assert.IsFalse(hookSprite.GetComponent<SpriteRenderer>().enabled);
                Assert.IsFalse(swordSprite.GetComponent<SpriteRenderer>().enabled);
                Assert.AreSame(handTip.transform, hookArm.transform.Find("HandTip"));

                configure.Invoke(null, new object[] { hookArm, swordArm, false });
                Assert.IsTrue(hookSprite.GetComponent<SpriteRenderer>().enabled);
                Assert.IsTrue(swordSprite.GetComponent<SpriteRenderer>().enabled);
            }
            finally
            {
                Object.DestroyImmediate(hookArm);
                Object.DestroyImmediate(swordArm);
            }
        }

    }
}
