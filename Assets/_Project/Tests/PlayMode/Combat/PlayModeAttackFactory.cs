using Game.Combat;
using UnityEngine;

namespace Game.Tests
{
    static class PlayModeAttackFactory
    {
        public static AttackDefinition Create(string name, int startupMs = 20, int activeMs = 100, int recoveryMs = 100)
        {
            AttackDefinition definition = ScriptableObject.CreateInstance<AttackDefinition>();
            definition.name = name;
            definition.clipKey = name;
            definition.frameDurationsMs = new[] { startupMs, activeMs, recoveryMs };
            definition.hitFrame = 1;
            definition.visualArcDegrees = 90f;
            definition.aimCenterAngleDegrees = 0f;
            definition.aimConeDegrees = 40f;
            definition.pivotOffset = new Vector2(0f, 0.9f);
            definition.aimRadius = 1f;
            definition.hitboxSize = new Vector2(1.8f, 1.3f);
            definition.damage = 1f;
            definition.knockback = new Vector2(6f, 0.4f);
            definition.hitstopFrames = 3;
            definition.stun = 0.15f;
            return definition;
        }

        public static void SetDurations(AttackDefinition definition, int startupMs, int activeMs, int recoveryMs)
        {
            definition.frameDurationsMs = new[] { Mathf.Max(1, startupMs), Mathf.Max(1, activeMs), Mathf.Max(1, recoveryMs) };
            definition.hitFrame = 1;
        }
    }
}
