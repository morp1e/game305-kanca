using System.Collections.Generic;

namespace Game.Level
{
    public sealed class LevelThemeSurface
    {
        public string Sheet;
        public readonly List<LevelThemeTile> Fill = new List<LevelThemeTile>();
        public readonly Dictionary<int, List<LevelThemeTile>> Rules = new Dictionary<int, List<LevelThemeTile>>();
    }
}
