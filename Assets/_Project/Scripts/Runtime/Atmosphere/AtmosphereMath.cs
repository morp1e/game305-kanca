using UnityEngine;

namespace Game.Atmosphere
{
    public static class AtmosphereMath
    {
        public static float TiledLayerWidth(float sectionWidth, float cameraHalfWidth, float parallax)
        {
            float factor = Mathf.Clamp01(parallax);
            float travel = Mathf.Max(0f, sectionWidth) * (1f - factor);
            return Mathf.Max(2f * Mathf.Max(0f, cameraHalfWidth), travel + 2f * Mathf.Max(0f, cameraHalfWidth));
        }

        public static Vector3 LayerPosition(RectInt cells, float spriteHeight, float yOffset, float parallax, float cameraStartX)
        {
            return LayerPosition(cells, spriteHeight, 0.5f, yOffset, parallax, cameraStartX);
        }

        public static Vector3 LayerPosition(RectInt cells, float spriteHeight, float pivotY, float yOffset, float parallax, float cameraStartX)
        {
            float sectionCenter = cells.x + cells.width * 0.5f;
            float factor = Mathf.Clamp01(parallax);
            float layerStartX = sectionCenter + factor * (cameraStartX - sectionCenter);
            return new Vector3(layerStartX, cells.y + spriteHeight * Mathf.Clamp01(pivotY) + yOffset, 0f);
        }

        public static float LayerBottomY(float cameraCenterY, float orthographicSize, float offset) =>
            cameraCenterY - Mathf.Max(0f, orthographicSize) + offset;

        public static float LayerPivotY(float bottomY, float renderedHeight, float pivotY) =>
            bottomY + Mathf.Max(0f, renderedHeight) * Mathf.Clamp01(pivotY);

        public static bool NeedsPixelImportChange(float currentPpu, bool isSprite, bool pointFilter,
            bool uncompressed, bool mipmaps, bool fullRect, bool repeat)
        {
            return !isSprite || !Mathf.Approximately(currentPpu, 16f) || !pointFilter || !uncompressed ||
                mipmaps || !fullRect || !repeat;
        }

        public static float LayerStartY(RectInt cells, float spriteHeight, float yOffset, float cameraStartY, bool followsCameraAtStart)
        {
            return followsCameraAtStart
                ? cameraStartY + yOffset
                : cells.y + spriteHeight * 0.5f + yOffset;
        }
    }
}
