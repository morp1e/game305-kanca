using System;

namespace Game.Atmosphere
{
    [Serializable]
    public sealed class AtmosphereTorchDefinition
    {
        public string sprite;
        public float fps = 10f;
        public string color = "#FF9A48";
        public float radius = 5f;
    }
}
