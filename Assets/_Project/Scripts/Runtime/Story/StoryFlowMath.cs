using System;

namespace Game.Story
{
    public static class StoryFlowMath
    {
        public static int NextCardIndex(int current, int count)
        {
            if (count <= 0) return -1;
            return Math.Min(Math.Max(current + 1, 0), count - 1);
        }

        public static bool ShouldShowSecondPhase(float current, float maximum, float ratio)
        {
            if (maximum <= 0f) return false;
            return current / maximum <= Math.Max(0f, Math.Min(1f, ratio));
        }

        public static bool IsFirstEncounter(bool alreadySeen) => !alreadySeen;
    }
}
