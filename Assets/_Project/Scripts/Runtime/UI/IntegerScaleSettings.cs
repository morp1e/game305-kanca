using System.Collections.Generic;
using UnityEngine;

namespace Game.UI
{
    /// <summary>480x270 referans görüntüsünü bozmadan ekrana sığan tam sayı ölçekleri.</summary>
    public static class IntegerScaleSettings
    {
        public const int BaseWidth = 480;
        public const int BaseHeight = 270;
        public const string ScaleKey = "display.pixelScale";

        public static int MaximumFit(int screenWidth, int screenHeight) =>
            Mathf.Max(0, Mathf.Min(screenWidth / BaseWidth, screenHeight / BaseHeight));

        public static List<int> GetOptions(int screenWidth, int screenHeight)
        {
            int max = MaximumFit(screenWidth, screenHeight);
            var result = new List<int>(max);
            for (int scale = 1; scale <= max; scale++) result.Add(scale);
            return result;
        }

        public static int ClampScale(int scale, int screenWidth, int screenHeight) =>
            Mathf.Clamp(scale, 1, Mathf.Max(1, MaximumFit(screenWidth, screenHeight)));

        public static void Apply(int scale, bool fullscreen)
        {
            int safeScale = ClampScale(scale, Screen.currentResolution.width, Screen.currentResolution.height);
            PlayerPrefs.SetInt(ScaleKey, safeScale);
            PlayerPrefs.Save();
            Screen.SetResolution(BaseWidth * safeScale, BaseHeight * safeScale, fullscreen);
        }
    }

}
