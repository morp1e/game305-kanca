using UnityEngine;

namespace Game.Feedback
{
    /// <summary>Nişan geri bildiriminin saf görsel hesapları.</summary>
    public static partial class HookFeedbackMath
    {
        public static int Index(Game.Hook.HookAimState state) => (int)state;

        public static Color ColorFor(Game.Hook.HookFeedbackTuning tuning, Game.Hook.HookAimState state)
        {
            var index = Index(state);
            var color = tuning != null && tuning.stateColors != null && index < tuning.stateColors.Length
                ? tuning.stateColors[index]
                : Color.white;
            if (state == Game.Hook.HookAimState.OutOfRange) color.a *= 0.32f;
            return color;
        }

        public static Game.Hook.HookAimPattern PatternFor(Game.Hook.HookFeedbackTuning tuning, Game.Hook.HookAimState state)
        {
            var index = Index(state);
            return tuning != null && tuning.patterns != null && index < tuning.patterns.Length
                ? tuning.patterns[index]
                : Game.Hook.HookAimPattern.Solid;
        }

        public static Texture2D CreatePatternTexture(
            int width,
            Game.Hook.HookAimPattern pattern,
            int dashLength,
            int dotLength)
        {
            width = Mathf.Max(1, width);
            var length = pattern == Game.Hook.HookAimPattern.Solid ? width :
                Mathf.Clamp(pattern == Game.Hook.HookAimPattern.Dotted ? dotLength : dashLength, 1, width);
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

        public static float AimAlpha(
            bool alwaysVisible,
            bool hookHeld,
            float secondsSincePointerMove,
            float activitySeconds,
            float fadeSeconds)
        {
            if (alwaysVisible || hookHeld) return 1f;
            if (secondsSincePointerMove < 0f || secondsSincePointerMove > activitySeconds + fadeSeconds) return 0f;
            if (fadeSeconds <= 0f || secondsSincePointerMove <= activitySeconds) return 1f;
            return Mathf.Clamp01(1f - (secondsSincePointerMove - activitySeconds) / fadeSeconds);
        }

        public static float LockFlashAlpha(float elapsedSeconds, float durationSeconds)
        {
            if (durationSeconds <= 0f || elapsedSeconds < 0f || elapsedSeconds >= durationSeconds) return 0f;
            return 1f - Mathf.Clamp01(elapsedSeconds / durationSeconds);
        }
    }
}
