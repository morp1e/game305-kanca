using System.Collections.Generic;

namespace Game.Level
{
    public sealed class LevelThemeSurface
    {
        public string Sheet;
        public readonly List<LevelThemeTile> Fill = new List<LevelThemeTile>();
        public readonly List<int> FillWeights = new List<int>();
        public readonly List<LevelThemeTile> FillPattern = new List<LevelThemeTile>();
        public int FillPatternWidth;
        public int FillPatternHeight;
        public readonly Dictionary<int, List<LevelThemeTile>> Rules = new Dictionary<int, List<LevelThemeTile>>();
        public readonly Dictionary<int, List<int>> RuleWeights = new Dictionary<int, List<int>>();
        public readonly Dictionary<int, List<LevelThemeTile>> RulePatterns = new Dictionary<int, List<LevelThemeTile>>();
        public readonly Dictionary<int, (int width, int height)> RulePatternSizes = new Dictionary<int, (int width, int height)>();
    }
}
