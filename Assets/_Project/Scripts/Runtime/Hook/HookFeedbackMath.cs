using UnityEngine;
using Game.Hook;

namespace Game.Feedback
{
    /// <summary>Nişan durumunun görsel ayarlarını saf biçimde seçer.</summary>
    public static partial class HookFeedbackMath
    {
        public static int Index(HookAimState state) => (int)state;

        public static Color ColorFor(HookFeedbackTuning tuning, HookAimState state)
        {
            var index = Index(state);
            return tuning != null && tuning.stateColors != null && index < tuning.stateColors.Length
                ? tuning.stateColors[index]
                : Color.white;
        }

        public static HookAimPattern PatternFor(HookFeedbackTuning tuning, HookAimState state)
        {
            var index = Index(state);
            return tuning != null && tuning.patterns != null && index < tuning.patterns.Length
                ? tuning.patterns[index]
                : HookAimPattern.Solid;
        }

        public static Texture2D CreatePatternTexture(int width, HookAimPattern pattern, int dashLength, int dotLength)
        {
            width = Mathf.Max(1, width);
            var length = pattern == HookAimPattern.Solid ? width :
                Mathf.Clamp(pattern == HookAimPattern.Dotted ? dotLength : dashLength, 1, width);
            var texture = new Texture2D(width, 1, TextureFormat.RGBA32, false)
            {
                name = "HookAimPattern",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            var pixels = new Color[width];
            for (var x = 0; x < width; x++) pixels[x] = x < length ? Color.white : Color.clear;
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }
    }
}
