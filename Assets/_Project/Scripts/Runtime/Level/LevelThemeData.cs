using System.Collections.Generic;

namespace Game.Level
{
    public sealed class LevelThemeData
    {
        public string Id;
        public int PixelsPerUnit;
        public readonly Dictionary<string, LevelThemeSheet> Sheets = new Dictionary<string, LevelThemeSheet>();
        public readonly Dictionary<string, LevelThemeSurface> Surfaces = new Dictionary<string, LevelThemeSurface>();
    }
}
