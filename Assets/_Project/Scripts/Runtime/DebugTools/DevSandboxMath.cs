using Game.Visual;
using UnityEngine;

namespace Game.DebugTools
{
    /// <summary>Geliştirici sandbox'ında kullanılan, Unity sahnesinden bağımsız seçim hesapları.</summary>
    public static class DevSandboxMath
    {
        public static int NextEnemyType(int current, int count)
        {
            if (count <= 0) return -1;
            return (current + 1 + count) % count;
        }

        public static int EnemyTypeFromNumber(int number, int count)
        {
            return number >= 1 && number <= count ? number - 1 : -1;
        }

        public static int NextTimeScaleIndex(int current, int count)
        {
            return NextEnemyType(current, count);
        }

        public static float TimeScaleAt(int index)
        {
            return index switch { 1 => 0.5f, 2 => 0.25f, _ => 1f };
        }

        public static int NextClipIndex(SpriteAnimClip[] clips, int currentIndex)
        {
            if (clips == null || clips.Length == 0) return -1;
            for (int offset = 1; offset <= clips.Length; offset++)
            {
                int index = (currentIndex + offset + clips.Length) % clips.Length;
                SpriteAnimClip clip = clips[index];
                if (clip != null && clip.frames != null && clip.frames.Length > 0) return index;
            }
            return -1;
        }

        public static Vector2 SpawnPosition(Vector2 playerPosition, int facing, float distance)
        {
            int direction = facing < 0 ? -1 : 1;
            return playerPosition + Vector2.right * (direction * Mathf.Max(0f, distance));
        }
    }
}
