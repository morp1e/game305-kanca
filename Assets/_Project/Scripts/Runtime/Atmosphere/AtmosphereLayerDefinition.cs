using System;

namespace Game.Atmosphere
{
    [Serializable]
    public sealed class AtmosphereLayerDefinition
    {
        public string path;
        public float ppu = 16f;
        public float parallax;
        public float parallaxY;
        [NonSerialized] public bool hasParallaxY;
        public string tint = "#FFFFFF";
        public float y;
        public int sortingOrder;
        public bool tileX;
        public bool tileY;
        public string anchor = "world";
    }
}
