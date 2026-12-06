using UnityEngine;

namespace Game.VFX.Ambient
{
    public enum AmbientVfxKind
    {
        CameraDust,
        BeamDust,
        CandleSmoke,
        CryptFog,
        TowerDust,
        ArenaAsh,
        ArenaAshDepth
    }

    [CreateAssetMenu(menuName = "Game/VFX/Ambient Tuning", fileName = "AmbientVfxTuning")]
    public sealed class AmbientVfxTuning : ScriptableObject
    {
        public AmbientVfxKind kind;
        [Min(1)] public int poolCapacity = 12;
        [Min(0f)] public float emissionRate = 1f;
        [Min(0f)] public float reducedRateMultiplier = 0.35f;
        [Min(0.05f)] public float lifetime = 4f;
        [Min(0f)] public float startSpeed = 0.1f;
        [Min(0f)] public float gravity = 0f;
        [Min(0.01f)] public float sizePixels = 1f;
        [Min(1f)] public float pixelsPerUnit = 16f;
        public Color tint = Color.white;
        public Vector2 emissionArea = Vector2.one;
        public Vector2 drift = new Vector2(0f, 0.1f);
        public int sortingOrder = 6;
        public bool followCamera;
    }
}
