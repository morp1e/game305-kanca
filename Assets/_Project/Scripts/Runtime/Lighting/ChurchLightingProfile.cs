using UnityEngine;

namespace Game.Lighting
{
    [CreateAssetMenu(menuName = "Kanca/Lighting/Church Profile", fileName = "ChurchLightingProfile")]
    public sealed class ChurchLightingProfile : ScriptableObject
    {
        public LightingZone[] zones = System.Array.Empty<LightingZone>();
        [Min(0f)] public float transitionSpeed = 1.5f;
        [Min(0f)] public float playerLightIntensity = 0.22f;
        [Min(0f)] public float playerLightRadius = 2.6f;
        [Tooltip("Oyuncu ışığının gövde merkezine göre konumu; üst-arka konum kenarda rim etkisi verir, unit.")]
        public Vector2 playerLightOffset = Vector2.zero;
    }
}
