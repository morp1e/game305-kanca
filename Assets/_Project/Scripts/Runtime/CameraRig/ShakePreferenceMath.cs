using UnityEngine;

namespace Game.CameraRig
{
    /// <summary>Sarsıntı tercihlerini ortak PlayerPrefs anahtarlarından çözer.</summary>
    public static class ShakePreferenceMath
    {
        public const string ShakeKey = "fx.shake";
        public const string ReducedKey = "fx.reduced";

        public static float Scale(float shake, bool reduced) =>
            reduced ? 0f : Mathf.Clamp01(shake);

        public static float Amplitude(float trauma, float exponent, float shake, bool reduced) =>
            TraumaMath.ShakeAmount(trauma, exponent) * Scale(shake, reduced);
    }
}
