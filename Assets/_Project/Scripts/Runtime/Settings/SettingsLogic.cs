using UnityEngine;

namespace Game.Settings
{
    /// <summary>PlayerPrefs anahtarları ve sınırları için saf ayar mantığı.</summary>
    public static class SettingsLogic
    {
        public const string MasterKey = "audio.master";
        public const string MusicKey = "audio.music";
        public const string SfxKey = "audio.sfx";
        public const string ShakeKey = "fx.shake";
        public const string ReducedKey = "fx.reduced";
        public const string FullscreenKey = "display.fullscreen";
        public const string ReduceFlashingKey = "a11y.reduceFlashing";

        public static float ClampVolume(float value) => Mathf.Clamp01(value);
        public static float LoadFloat(string key, float fallback) => PlayerPrefs.GetFloat(key, fallback);
        public static void SaveFloat(string key, float value) => PlayerPrefs.SetFloat(key, ClampVolume(value));
        public static bool LoadBool(string key, bool fallback) => PlayerPrefs.GetInt(key, fallback ? 1 : 0) != 0;
        public static void SaveBool(string key, bool value) => PlayerPrefs.SetInt(key, value ? 1 : 0);

        public static int MoveSelection(int current, int delta, int count)
        {
            if (count <= 0) return -1;
            return (current + delta % count + count) % count;
        }
    }
}
