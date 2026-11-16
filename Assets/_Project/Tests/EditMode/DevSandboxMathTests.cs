using Game.DebugTools;
using Game.Visual;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class DevSandboxMathTests
    {
        [TestCase(0, 5, 1)]
        [TestCase(4, 5, 0)]
        [TestCase(0, 0, -1)]
        public void NextEnemyType_WrapsAndHandlesEmptyList(int current, int count, int expected)
        {
            Assert.AreEqual(expected, DevSandboxMath.NextEnemyType(current, count));
        }

        [TestCase(1, 5, 0)]
        [TestCase(5, 5, 4)]
        [TestCase(0, 5, -1)]
        [TestCase(6, 5, -1)]
        public void EnemyTypeFromNumber_MapsTheVisibleNumberKeys(int number, int count, int expected)
        {
            Assert.AreEqual(expected, DevSandboxMath.EnemyTypeFromNumber(number, count));
        }

        [Test]
        public void TimeScaleCycle_UsesOneHalfAndQuarterSteps()
        {
            Assert.AreEqual(1, DevSandboxMath.NextTimeScaleIndex(0, 3));
            Assert.AreEqual(0.5f, DevSandboxMath.TimeScaleAt(1));
            Assert.AreEqual(0.25f, DevSandboxMath.TimeScaleAt(2));
            Assert.AreEqual(0, DevSandboxMath.NextTimeScaleIndex(2, 3));
            Assert.AreEqual(1f, DevSandboxMath.TimeScaleAt(0));
        }

        [Test]
        public void NextClipIndex_SkipsNullAndEmptyClipsAndWraps()
        {
            SpriteAnimClip[] clips =
            {
                new SpriteAnimClip { name = "idle", frames = new Sprite[1] },
                null,
                new SpriteAnimClip { name = "empty", frames = new Sprite[0] },
                new SpriteAnimClip { name = "run", frames = new Sprite[1] }
            };

            Assert.AreEqual(0, DevSandboxMath.NextClipIndex(clips, -1));
            Assert.AreEqual(3, DevSandboxMath.NextClipIndex(clips, 0));
            Assert.AreEqual(0, DevSandboxMath.NextClipIndex(clips, 3));
            Assert.AreEqual(-1, DevSandboxMath.NextClipIndex(null, 0));
        }

        [TestCase(1, 4f, 14f)]
        [TestCase(-1, 4f, 6f)]
        [TestCase(0, 4f, 14f)]
        public void SpawnPosition_UsesFacingAndRequestedDistance(int facing, float distance, float expectedX)
        {
            Assert.AreEqual(new Vector2(expectedX, 10f), DevSandboxMath.SpawnPosition(new Vector2(10f, 10f), facing, distance));
        }
    }
}
