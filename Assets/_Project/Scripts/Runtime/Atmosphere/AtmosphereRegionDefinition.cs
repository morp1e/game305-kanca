using System;

namespace Game.Atmosphere
{
    [Serializable]
    public sealed class AtmosphereRegionDefinition
    {
        public string id;
        public float startX;
        public float endX;
        public float fadeWidth;
        public AtmosphereLayerDefinition[] layers = new AtmosphereLayerDefinition[0];
    }
}
