using UnityEngine;

namespace Game.Feedback
{
    /// <summary>Zincirin iki ucu arasındaki dünya konumunu hesaplar.</summary>
    public static class GrappleChainMath
    {
        public static void Compute(Vector2 start, Vector2 end, out Vector2 center, out float angleDeg, out float length)
        {
            var delta = end - start;
            center = (start + end) * 0.5f;
            angleDeg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            length = delta.magnitude;
        }

        /// <summary>Sprite pivotinin rendered rect merkezine göre konumunu hesaplar.</summary>
        public static Vector2 ComputePivotOffset(Vector2 pivotPixels, Vector2 rectSizePixels, Vector2 renderedSize)
        {
            if (rectSizePixels.x <= 0f || rectSizePixels.y <= 0f) return Vector2.zero;

            var pivotFraction = new Vector2(
                pivotPixels.x / rectSizePixels.x,
                pivotPixels.y / rectSizePixels.y);
            return Vector2.Scale(pivotFraction - new Vector2(0.5f, 0.5f), renderedSize);
        }

        /// <summary>Uzunluğa sığan halka sayısı; son kısmi halka da çizilir.</summary>
        public static int LinkCount(float length, float spacing)
        {
            if (length <= 0.0001f || spacing <= 0f) return 0;
            return Mathf.Max(1, Mathf.CeilToInt(length / spacing - 0.25f));
        }

        /// <summary>
        /// Zincir eğrisi: uçlar sabit, ortada dalga (genlik, tur, faz) ve aşağı sarkma.
        /// t=0 el, t=1 kanca ucu.
        /// </summary>
        public static Vector2 CurvePoint(Vector2 start, Vector2 end, float t, float waveAmplitude, float cycles, float phase, float sag)
        {
            Vector2 delta = end - start;
            Vector2 point = start + delta * t;
            float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
            if (waveAmplitude != 0f && delta.sqrMagnitude > 1e-8f)
            {
                Vector2 normal = new Vector2(-delta.y, delta.x).normalized;
                point += normal * (waveAmplitude * envelope * Mathf.Sin(2f * Mathf.PI * cycles * t - phase));
            }
            if (sag != 0f) point += Vector2.down * (sag * 4f * t * (1f - t));
            return point;
        }

        /// <summary>Sprite içindeki piksel noktasının dünya konumu (sol alt köken, flipX aynası dahil).</summary>
        public static Vector2 SpriteSocketWorld(Transform spriteTransform, Sprite sprite, Vector2 socketPixels, bool flipX)
        {
            Vector2 local = (socketPixels - sprite.pivot) / Mathf.Max(0.0001f, sprite.pixelsPerUnit);
            if (flipX) local.x = -local.x;
            return spriteTransform.TransformPoint(local);
        }
    }
}
