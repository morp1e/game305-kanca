using Game.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class AttackDefinitionTests
    {
        [Test]
        public void DirectionSelectionUsesUpPogoAndAirSideDefinitions()
        {
            var tuning = ScriptableObject.CreateInstance<SwordTuning>();
            var up = ScriptableObject.CreateInstance<AttackDefinition>();
            var pogo = ScriptableObject.CreateInstance<AttackDefinition>();
            var air = ScriptableObject.CreateInstance<AttackDefinition>();
            tuning.directionalAttacks = new[] { up, pogo, air };
            Assert.AreSame(up, PlayerCombat.SelectDirectionalDefinition(tuning, true, 90f, 0));
            Assert.AreSame(pogo, PlayerCombat.SelectDirectionalDefinition(tuning, false, 270f, 0));
            Assert.AreSame(air, PlayerCombat.SelectDirectionalDefinition(tuning, false, 0f, 0));
            Object.DestroyImmediate(tuning);
            Object.DestroyImmediate(up);
            Object.DestroyImmediate(pogo);
            Object.DestroyImmediate(air);
        }

        [Test]
        public void ValidateAllowsMultipleHitboxesOnAnActiveFrameAndRejectsOutOfRangeFrames()
        {
            var definition = ScriptableObject.CreateInstance<AttackDefinition>();
            definition.activeFrames = 2;
            definition.hitboxes = new[]
            {
                new AttackFrameHitbox { activeFrame = 0, size = Vector2.one },
                new AttackFrameHitbox { activeFrame = 1, size = Vector2.one }
            };
            Assert.IsTrue(definition.Validate(out _));
            definition.hitboxes = new[]
            {
                definition.hitboxes[0],
                new AttackFrameHitbox { activeFrame = 0, size = Vector2.one }
            };
            Assert.IsTrue(definition.Validate(out _));
            definition.hitboxes[1].activeFrame = 2;
            Assert.IsFalse(definition.Validate(out _));
            Object.DestroyImmediate(definition);
        }

        [Test]
        public void MirrorOffsetMirrorsOnlyLocalX()
        {
            Assert.AreEqual(new Vector2(-1.25f, 0.5f), AttackDefinition.MirrorOffset(new Vector2(1.25f, 0.5f), -1));
            Assert.AreEqual(new Vector2(1.25f, 0.5f), AttackDefinition.MirrorOffset(new Vector2(1.25f, 0.5f), 1));
        }
    }
}
