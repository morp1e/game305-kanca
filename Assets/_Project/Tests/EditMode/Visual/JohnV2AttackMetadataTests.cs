using System.Linq;
using Game.Combat;
using Game.Visual;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.Visual
{
    public sealed class JohnV2AttackMetadataTests
    {
        const string SetPath = "Assets/_Project/Data/Visual/JohnVisualSet_v2.asset";
        const string SocketPath = "Assets/_Project/Data/Visual/JohnV2SpriteSockets.asset";
        const string TuningPath = "Assets/_Project/Data/Tuning/SwordTuning.asset";

        [Test]
        public void AuthoredActiveStrokeUsesMonotonicShortestAngleSteps()
        {
            SpriteSocketSet sockets = AssetDatabase.LoadAssetAtPath<SpriteSocketSet>(SocketPath);
            string[] names = { "attack_1", "attack_2", "attack_3" };
            int[] firstFrames = { 38, 44, 51 };
            float[][] expectedAngles =
            {
                new[] { -153.4f, 123.6f, 40.6f },
                new[] { 45f, 9.5f },
                new[] { 54.5f, 90f, 104f }
            };
            for (int clip = 0; clip < names.Length; clip++)
            {
                float[] angles = expectedAngles[clip];
                float[] values = Enumerable.Range(0, angles.Length).Select(i =>
                {
                    Assert.That(sockets.TryGetSwordAngleDegrees(firstFrames[clip] + i, out float value, out _), Is.True);
                    return value;
                }).ToArray();
                int direction = 0;
                for (int i = 0; i < values.Length - 1; i++)
                {
                    float delta = Mathf.DeltaAngle(values[i], values[i + 1]);
                    Assert.That(Mathf.Abs(delta), Is.LessThan(180f), names[clip] + " shortest arc f" + (i + 1));
                    int current = delta < 0f ? -1 : delta > 0f ? 1 : 0;
                    if (current == 0) continue;
                    if (direction == 0) direction = current;
                    Assert.That(current, Is.EqualTo(direction), names[clip] + " no reversal inside active stroke");
                }
                Assert.That(values, Is.EqualTo(angles));
            }
        }

        [Test]
        public void HitFrameStartsTheOneFrameDamageWindowAndMatchesClipDuration()
        {
            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            SwordTuning tuning = AssetDatabase.LoadAssetAtPath<SwordTuning>(TuningPath);
            string[] names = { "attack_1", "attack_2", "attack_3" };
            for (int i = 0; i < names.Length; i++)
            {
                SpriteAnimClip clip = set.Find(names[i]);
                ComboStep step = tuning.groundComboSteps[i];
                Assert.That(clip.eventFrame, Is.GreaterThanOrEqualTo(0), names[i]);
                Assert.That(step.startupFrames, Is.EqualTo(clip.eventFrame), names[i] + " startup frames");
                Assert.That(step.activeFrames, Is.EqualTo(1), names[i] + " active frames");
                Assert.That(step.startupFrames + step.activeFrames + step.recoveryFrames,
                    Is.EqualTo(clip.frames.Length), names[i] + " clip frame count");
                Assert.That(step.playbackSpeed, Is.GreaterThanOrEqualTo(1f), names[i] + " playback speed");
                Assert.That(step.startupFrames / (step.clipFps * step.playbackSpeed), Is.LessThanOrEqualTo(.15f), names[i] + " responsive startup");
            }
            Assert.That(tuning.lingerWindow, Is.EqualTo(.3f).Within(.0001f), "linger begins at recovery end");
            Assert.That(tuning.comboSteps[0].windup, Is.EqualTo(.04f).Within(.0001f), "air timing preserved");
            Assert.That(tuning.comboSteps[0].active, Is.EqualTo(.12f).Within(.0001f), "air active window preserved");
            Assert.That(tuning.finisherLockout, Is.EqualTo(.2f).Within(.0001f), "finisher lockout");
        }

        [Test]
        public void GroundedAttackFootRowsAreTheirSpritePivotBaseline()
        {
            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            int[][] feet =
            {
                new[] {94,94,94,95,95,95,95,94},
                new[] {94,95,95,94},
                new[] {93,93,93,95,95,95,94,93}
            };
            string[] names = { "attack_1", "attack_2", "attack_3" };
            for (int c = 0; c < names.Length; c++)
            for (int i = 0; i < feet[c].Length; i++)
                Assert.That(set.Find(names[c]).frames[i].pivot.y,
                    Is.EqualTo(96f - feet[c][i] - .5f).Within(.001f), names[c] + " f" + (i + 1));
        }

        [Test]
        public void PerFrameHipPivotRemovesHorizontalBodyShift()
        {
            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            float[][] hips =
            {
                new[] {47.75f,48f,47.83f,48.37f,47.90f,48.43f,47.97f,48.50f},
                new[] {48.50f,48.50f,47.75f,48.50f},
                new[] {48.17f,48.17f,48.33f,48.17f,48f,47.83f,47.67f,48.50f}
            };
            string[] names = { "attack_1", "attack_2", "attack_3" };
            for (int c = 0; c < names.Length; c++)
            for (int i = 0; i < hips[c].Length; i++)
                Assert.That(set.Find(names[c]).frames[i].pivot.x,
                    Is.EqualTo(hips[c][i]).Within(.001f), names[c] + " hip f" + (i + 1));
        }

        [Test]
        public void AuthoredAndMeasuredAngleSourcesStayMarkedPerFrame()
        {
            SpriteSocketSet sockets = AssetDatabase.LoadAssetAtPath<SpriteSocketSet>(SocketPath);
            bool[][] expected =
            {
                new[] { false,false,false,true,false,false,true,true },
                new[] { true,false,true,true },
                new[] { false,false,false,false,false,false,false,false }
            };
            int[] first = { 36, 44, 48 };
            string[] names = { "attack_1", "attack_2", "attack_3" };
            for (int c = 0; c < expected.Length; c++)
            for (int i = 0; i < expected[c].Length; i++)
            {
                Assert.That(sockets.TryGetSwordAngleDegrees(first[c] + i, out _, out bool authored), Is.True);
                Assert.That(authored, Is.EqualTo(expected[c][i]), names[c] + " f" + (i + 1));
            }
        }

        [Test]
        public void GroundStepsHaveFrameDataAndRecoveryCancelPoints()
        {
            SwordTuning tuning = AssetDatabase.LoadAssetAtPath<SwordTuning>(TuningPath);
            CollectionAssert.AreEqual(new[] { 3, 0, 4 }, tuning.groundComboSteps.Select(step => step.startupFrames));
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, tuning.groundComboSteps.Select(step => step.activeFrames));
            CollectionAssert.AreEqual(new[] { 4, 3, 3 }, tuning.groundComboSteps.Select(step => step.recoveryFrames));
            CollectionAssert.AreEqual(new[] { 0, 0, -1 }, tuning.groundComboSteps.Select(step => step.cancelFrame));
        }

        [Test]
        public void SwordAngleMirrorsAcrossFacingWithoutChangingGripSocket()
        {
            Assert.That(SpriteSocketSet.MirrorSwordAngle(37f, 1), Is.EqualTo(37f).Within(.001f));
            Assert.That(SpriteSocketSet.MirrorSwordAngle(37f, -1), Is.EqualTo(143f).Within(.001f));
            Assert.That(Mathf.DeltaAngle(180f - 37f, SpriteSocketSet.MirrorSwordAngle(37f, -1)), Is.EqualTo(0f).Within(.001f));
        }
    }
}
