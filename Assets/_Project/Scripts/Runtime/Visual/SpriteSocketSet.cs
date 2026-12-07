using System;
using UnityEngine;

namespace Game.Visual
{
    [CreateAssetMenu(menuName = "Game/Visual/Sprite Socket Set")]
    public sealed class SpriteSocketSet : ScriptableObject
    {
        [Serializable] public sealed class Frame
        {
            public int index;
            public Vector2 shoulderPixel;
            public Vector2 hookHandPixel;
            public Vector2 swordGripPixel;
            public float spriteLeanDegrees;
            public float swordAngleDegrees;
            public bool hasSwordAngle;
            public bool swordAngleAuthored;
            public int footRow = -1;
        }

        [SerializeField] Frame[] frames = Array.Empty<Frame>();
        public Frame[] Frames => frames;

        public bool TryGetSpriteLeanDegrees(int frameIndex, out float degrees)
        {
            degrees = 0f;
            if (frames == null) return false;
            foreach (Frame frame in frames)
            {
                if (frame == null || frame.index != frameIndex) continue;
                degrees = frame.spriteLeanDegrees;
                return true;
            }
            return false;
        }

        public bool TryGetSwordAngleDegrees(int frameIndex, out float degrees, out bool authored)
        {
            degrees = 0f;
            authored = false;
            if (frames == null) return false;
            foreach (Frame frame in frames)
            {
                if (frame == null || frame.index != frameIndex || !frame.hasSwordAngle) continue;
                degrees = frame.swordAngleDegrees;
                authored = frame.swordAngleAuthored;
                return true;
            }
            return false;
        }

        public static float MirrorSwordAngle(float degrees, int facing) => facing < 0 ? 180f - degrees : degrees;

        public bool TryGetPixel(int frameIndex, string socketName, out Vector2 pixel)
        {
            pixel = default;
            if (frames == null) return false;
            foreach (Frame frame in frames)
            {
                if (frame == null || frame.index != frameIndex) continue;
                switch (socketName)
                {
                    case "shoulder": pixel = frame.shoulderPixel; return true;
                    case "hook_hand": pixel = frame.hookHandPixel; return true;
                    case "sword_grip": pixel = frame.swordGripPixel; return true;
                    default: return false;
                }
            }
            return false;
        }

        public bool TryGetWorldPosition(int frameIndex, string socketName, Sprite sprite,
            Transform rendererTransform, bool flipX, out Vector3 world)
        {
            world = default;
            if (sprite == null || rendererTransform == null || !TryGetPixel(frameIndex, socketName, out Vector2 pixel)) return false;
            Vector2 pivot = sprite.pivot;
            float ppu = sprite.pixelsPerUnit;
            Vector3 local = new Vector3((pixel.x + 0.5f - pivot.x) / ppu,
                (sprite.rect.height - pixel.y - 0.5f - pivot.y) / ppu, 0f);
            if (flipX) local.x = -local.x;
            world = rendererTransform.TransformPoint(local);
            return true;
        }
    }
}
