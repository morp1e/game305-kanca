using System;
using UnityEngine;

namespace Game.Combat
{
    public enum AttackHitboxShape { Box, Capsule }
    public enum AttackDirection { Side, Up, Down }

    [Serializable]
    public struct AttackFrameHitbox
    {
        [Min(0)] public int activeFrame;
        public AttackHitboxShape shape;
        [Tooltip("Sahip merkezine göre yerel ofset; sola bakışta X aynalanır.")] public Vector2 offset;
        [Tooltip("Kutu boyutu veya kapsülün uzunluk/genişlik ölçüsü.")] public Vector2 size;
        [Tooltip("Sahibe göre derece cinsinden açı.")] public float angle;
    }

    [CreateAssetMenu(menuName = "Kanca/Combat/Attack Definition", fileName = "AttackDefinition")]
    public sealed class AttackDefinition : ScriptableObject
    {
        [Header("Art and timing")]
        public string clipKey;
        [Min(0.01f)] public float playbackSpeed = 1f;
        [Range(0f, 180f)] public float visualArcDegrees = 90f;
        [Min(0)] public int startupFrames = 5;
        [Min(1)] public int activeFrames = 4;
        [Min(0)] public int recoveryFrames = 11;
        public bool placeholderArt;
        [Tooltip("Kare sayı ve hitbox değerlerinin kaynak açıklaması.")] [TextArea] public string sourceNote;

        [Header("Active hitboxes")]
        public AttackFrameHitbox[] hitboxes = Array.Empty<AttackFrameHitbox>();

        [Header("Impact")]
        [Min(0)] public float damage = 1f;
        public Vector2 knockback = new Vector2(6f, 0.4f);
        [Min(0)] public int hitstopFrames = 3;
        [Min(0)] public float stun = 0.15f;

        [Header("Chain and cancel")]
        [Min(-1)] public int chainFrame = -1;
        [Min(-1)] public int cancelFrame = -1;
        public bool canCancelIntoJump;
        public bool canCancelIntoHook;
        public string effectKey;
        public string soundKey;

        public bool Validate(out string error)
        {
            if (activeFrames < 1) { error = "Active frame count must be at least one."; return false; }
            if (hitboxes == null || hitboxes.Length != activeFrames)
            { error = "There must be one hitbox entry for every active frame."; return false; }
            for (int i = 0; i < hitboxes.Length; i++)
            {
                if (hitboxes[i].activeFrame != i)
                { error = "Hitbox entries must cover active frames in order, starting at zero."; return false; }
                if (hitboxes[i].size.x <= 0f || hitboxes[i].size.y <= 0f)
                { error = "Hitbox dimensions must be positive."; return false; }
            }
            error = null;
            return true;
        }

        public static Vector2 MirrorOffset(Vector2 offset, int facing) =>
            facing < 0 ? new Vector2(-offset.x, offset.y) : offset;
    }
}
