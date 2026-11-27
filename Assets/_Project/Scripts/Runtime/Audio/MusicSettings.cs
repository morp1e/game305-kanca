using UnityEngine;

namespace Game.Audio
{
    [CreateAssetMenu(menuName = "Kanca/Audio/Music Settings", fileName = "MusicSettings")]
    public class MusicSettings : ScriptableObject
    {
        [Min(0f)] public float crossfadeSeconds = 1.5f;
        [Min(0f)] public float deathDuckSeconds = 0.65f;
        [Range(0f, 1f)] public float deathDuckVolume = 0.55f;
        [Range(0f, 22000f)] public float deathLowPassHz = 750f;
        [Min(0f)] public float recoverySeconds = 2f;
        [Range(0f, 1f)] public float churchVolume = 0.8f;
        [Range(0f, 1f)] public float bossVolume = 0.9f;
        [Range(0f, 1f)] public float ambienceVolume = 0.45f;
    }
}
