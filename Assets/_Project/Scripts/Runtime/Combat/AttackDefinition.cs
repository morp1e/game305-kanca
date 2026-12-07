using System;
using UnityEngine;

namespace Game.Combat
{
    public enum AttackDirection { Side, Up, Down }

    [CreateAssetMenu(menuName = "Tools/Necrosword/Content/Combat/Attack Definition", fileName = "AttackDefinition")]
    public sealed class AttackDefinition : ScriptableObject
    {
        [Header("Art and timing")]
        public string clipKey;
        [Tooltip("Her klip karesinin süresi, milisaniye.")] public int[] frameDurationsMs = Array.Empty<int>();
        [Tooltip("Sıfır tabanlı vuruş karesi; Inspector kareyi 1 tabanlı gösterir.")] [Min(0)] public int hitFrame;
        [Range(0f, 180f)] public float visualArcDegrees = 90f;
        [Tooltip("Yatay saldırıda sağa bakan karakter için; yönlü saldırıda merkez nişan açısı.")] [Range(-180f, 180f)] public float aimCenterAngleDegrees;
        [Tooltip("Nişan konisinin yarı açısı.")] [Range(0f, 90f)] public float aimConeDegrees = 40f;
        public bool placeholderArt;
        [Tooltip("Kare sayı ve hitbox değerlerinin kaynak açıklaması.")] [TextArea] public string sourceNote;

        [Header("Hitbox")]
        [Tooltip("Karakter kökünden hitbox nişan pivotuna ofset; sola bakışta X aynalanır.")] public Vector2 pivotOffset;
        [Tooltip("Nişan pivotundan hitbox merkezine olan uzaklık.")] [Min(0f)] public float aimRadius = 1f;
        [Tooltip("Tek aktif hitbox boyutu.")] public Vector2 hitboxSize = Vector2.one;

        [Header("Impact")]
        [Min(0)] public float damage = 1f;
        public Vector2 knockback = new Vector2(6f, 0.4f);
        [Min(0)] public int hitstopFrames = 3;
        [Min(0)] public float stun = 0.15f;

        public int FrameCount => frameDurationsMs != null ? frameDurationsMs.Length : 0;
        public int TotalDurationMs { get { int total = 0; if (frameDurationsMs != null) foreach (int duration in frameDurationsMs) total += duration; return total; } }
        public int StartupDurationMs { get { int total = 0; for (int i = 0; i < hitFrame && i < FrameCount; i++) total += frameDurationsMs[i]; return total; } }
        public int ActiveDurationMs => hitFrame >= 0 && hitFrame < FrameCount ? frameDurationsMs[hitFrame] : 0;
        public int RecoveryDurationMs => TotalDurationMs - StartupDurationMs - ActiveDurationMs;
        public float TotalDuration => TotalDurationMs / 1000f;
        public float StartupDuration => StartupDurationMs / 1000f;
        public float ActiveDuration => ActiveDurationMs / 1000f;
        public float RecoveryDuration => RecoveryDurationMs / 1000f;

        public int FrameAtTime(float seconds)
        {
            int elapsedMs = Mathf.Max(0, Mathf.FloorToInt(seconds * 1000f));
            for (int i = 0; i < FrameCount; i++) { elapsedMs -= frameDurationsMs[i]; if (elapsedMs < 0) return i; }
            return Mathf.Max(0, FrameCount - 1);
        }

        public bool Validate(out string error)
        {
            if (FrameCount == 0) { error = "At least one frame duration is required."; return false; }
            if (hitFrame < 0 || hitFrame >= FrameCount) { error = "Hit frame must be inside the clip."; return false; }
            for (int i = 0; i < FrameCount; i++) if (frameDurationsMs[i] <= 0) { error = "Frame durations must be positive."; return false; }
            if (aimRadius < 0f) { error = "Aim radius cannot be negative."; return false; }
            if (aimConeDegrees < 0f || aimConeDegrees > 90f) { error = "Aim cone must be between zero and ninety degrees."; return false; }
            if (hitboxSize.x <= 0f || hitboxSize.y <= 0f) { error = "Hitbox dimensions must be positive."; return false; }
            error = null;
            return true;
        }

        public static Vector2 MirrorOffset(Vector2 offset, int facing) => facing < 0 ? new Vector2(-offset.x, offset.y) : offset;
    }
}
