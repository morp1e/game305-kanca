using System;

namespace Game.Atmosphere
{
    [Serializable]
    public sealed class AtmosphereDefinition
    {
        public string id;
        public string ambientColor;
        public float ambientIntensity;
        public string cameraBackground;
        public AtmosphereLayerDefinition[] layers = new AtmosphereLayerDefinition[0];
        public AtmosphereRegionDefinition[] regions = new AtmosphereRegionDefinition[0];
        public AtmosphereTorchDefinition torch;
    }
}
