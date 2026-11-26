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
            float sectionCenter = cells.x + cells.width * 0.5f;
            float factor = Mathf.Clamp01(parallax);
            float layerStartX = sectionCenter + factor * (cameraStartX - sectionCenter);
            return new Vector3(layerStartX, cells.y + spriteHeight * 0.5f + yOffset, 0f);
        }

        public static float LayerStartY(RectInt cells, float spriteHeight, float yOffset, float cameraStartY, bool followsCameraAtStart)
        {
            return followsCameraAtStart
                ? cameraStartY + yOffset
                : cells.y + spriteHeight * 0.5f + yOffset;
        }
    }
}
