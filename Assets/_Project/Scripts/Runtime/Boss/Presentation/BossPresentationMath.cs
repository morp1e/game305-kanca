namespace Game.Boss.Presentation
{
    /// <summary>Boss sunumunda olay geçişlerini saf mantıkla belirler.</summary>
    public static class BossPresentationMath
    {
        public static bool CrossedPhaseThreshold(float previousHealth, float currentHealth, float threshold)
        {
            return previousHealth >= threshold && currentHealth < threshold;
        }

        public static bool ShouldSkipForQualityAssurance(bool batchMode, bool introSeen, string[] arguments)
        {
            if (batchMode || introSeen) return true;
            if (arguments == null) return false;
            for (int i = 0; i < arguments.Length; i++)
            {
                string argument = arguments[i];
                if (argument != null && (argument.StartsWith("-qa", System.StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(argument, "-runTests", System.StringComparison.OrdinalIgnoreCase))) return true;
            }
            return false;
        }
    }
}
