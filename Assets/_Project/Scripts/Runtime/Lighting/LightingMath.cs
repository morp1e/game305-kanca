using UnityEngine;

namespace Game.Lighting
{
    public static class LightingMath
    {
        public static int FindZoneIndex(LightingZone[] zones, float worldX)
        {
            if (zones == null || zones.Length == 0) return -1;
            for (int i = 0; i < zones.Length; i++)
            {
                LightingZone zone = zones[i];
                if (zone != null && worldX >= zone.minimumX && worldX < zone.maximumX)
                    return i;
            }
            return worldX < zones[0].minimumX ? 0 : zones.Length - 1;
        }

        public static Color Blend(Color current, Color target, float maxDelta)
        {
            return Color.Lerp(current, target, Mathf.Clamp01(maxDelta));
        }
    }
}
