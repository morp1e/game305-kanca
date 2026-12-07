using System.Linq;
using Game.Combat;
using Game.Visual;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.Visual
{
    public sealed class JohnCurrentAttackMetadataTests
    {
        const string SetPath = "Assets/_Project/Data/Visual/JohnVisualSet.asset";
        const string SocketPath = "Assets/_Project/Data/Visual/JohnCurrentSpriteSockets.asset";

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
        public void SwordAngleMirrorsAcrossFacingWithoutChangingGripSocket()
        {
            Assert.That(SpriteSocketSet.MirrorSwordAngle(37f, 1), Is.EqualTo(37f).Within(.001f));
            Assert.That(SpriteSocketSet.MirrorSwordAngle(37f, -1), Is.EqualTo(143f).Within(.001f));
            Assert.That(Mathf.DeltaAngle(180f - 37f, SpriteSocketSet.MirrorSwordAngle(37f, -1)), Is.EqualTo(0f).Within(.001f));
        }
    }
}
