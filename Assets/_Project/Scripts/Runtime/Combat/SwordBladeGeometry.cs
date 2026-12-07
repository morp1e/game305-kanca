using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>Measures the opaque blade from the sprite grip pivot to its furthest opaque pixel.</summary>
    public static class SwordBladeGeometry
    {
        static readonly Dictionary<Sprite, float> SourceBladePixels = new Dictionary<Sprite, float>();

        public static float OpaqueBladePixels(Sprite sprite)
        {
            if (sprite == null) return 0f;
            if (SourceBladePixels.TryGetValue(sprite, out float cached)) return cached;
            Texture2D texture = sprite.texture;
            if (texture == null || !texture.isReadable)
                throw new InvalidOperationException("Kılıç sprite dokusu opak piksel ölçümü için okunabilir olmalı: " + sprite.name);

            Rect rect = sprite.textureRect;
            Color32[] pixels = texture.GetPixels32();
            int textureWidth = texture.width;
            int left = Mathf.Max(0, Mathf.FloorToInt(rect.xMin));
            int right = Mathf.Min(texture.width - 1, Mathf.CeilToInt(rect.xMax) - 1);
            int bottom = Mathf.Max(0, Mathf.FloorToInt(rect.yMin));
            int top = Mathf.Min(texture.height - 1, Mathf.CeilToInt(rect.yMax) - 1);
            int maxOpaqueX = -1;
            for (int y = bottom; y <= top; y++)
                for (int x = left; x <= right; x++)
                    if (pixels[y * textureWidth + x].a > 0) maxOpaqueX = Mathf.Max(maxOpaqueX, x);

            if (maxOpaqueX < 0) throw new InvalidOperationException("Kılıç sprite'ında opak piksel bulunamadı: " + sprite.name);
            float span = Mathf.Max(0f, maxOpaqueX + 1f - rect.xMin - sprite.pivot.x);
            SourceBladePixels[sprite] = span;
            return span;
        }

        public static float VisibleBladeLength(Sprite sprite, float visualScale)
        {
            if (sprite == null || sprite.pixelsPerUnit <= 0f) return 0f;
            return OpaqueBladePixels(sprite) * Mathf.Max(0f, visualScale) / sprite.pixelsPerUnit;
        }

        public static float HitboxLength(Sprite sprite, float visualScale, float marginFraction, float capsuleRadius)
        {
            float visibleLength = VisibleBladeLength(sprite, visualScale);
            float designMargin = visibleLength * Mathf.Clamp(marginFraction, 0f, 0.1f);
            // OverlapCapsule extends one radius past the segment endpoint. Subtract it so the outer tip
            // stays within the named design margin of the rendered opaque blade tip.
            return Mathf.Max(0f, visibleLength + designMargin - Mathf.Max(0f, capsuleRadius));
        }
    }
}
