using System;
using UnityEngine;

namespace Game.Lighting
{
    [Serializable]
    public sealed class LightingZone
    {
        public string id;
        public float minimumX;
        public float maximumX;
        public Color color = Color.white;
        [Min(0f)] public float intensity = 1f;
    }
}
