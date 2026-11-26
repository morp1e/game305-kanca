using System;
using System.Collections.Generic;

namespace Game.Level
{
    public static class LevelThemeLogic
    {
        static readonly (int x, int y, int bit)[] Neighbors =
        {
            (0, 1, 1), (1, 0, 2), (0, -1, 4), (-1, 0, 8)
        };

        public static int GetMask(IReadOnlyList<string> rowsTopDown, int width, int height, int x, int y, char surface)
        {
            if (rowsTopDown == null) throw new ArgumentNullException(nameof(rowsTopDown));
            int mask = 0;
            foreach (var neighbor in Neighbors)
            {
                int nx = x + neighbor.x;
                int ny = y + neighbor.y;
                if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;
                int row = height - 1 - ny;
                if (row < 0 || row >= rowsTopDown.Count || nx >= rowsTopDown[row].Length) continue;
                char adjacent = rowsTopDown[row][nx];
                if (adjacent == surface || IsSolid(adjacent)) mask |= neighbor.bit;
            }
            return mask;
        }

        public static bool IsSolid(char cell) => cell == '#' || cell == 'X' || cell == '%' || cell == 'W';

        public static int SelectVariant(int x, int y, int count)
        {
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
            int hash = unchecked(x * 73856093 ^ y * 19349663);
            long magnitude = Math.Abs((long)hash);
            return (int)(magnitude % count);
        }

        public static LevelThemeTile SelectTile(LevelThemeSurface surface, int mask, int x, int y)
        {
            if (surface == null) throw new ArgumentNullException(nameof(surface));
            List<LevelThemeTile> choices = surface.Rules.TryGetValue(mask, out var rule) ? rule : surface.Fill;
            if (choices == null || choices.Count == 0) throw new InvalidOperationException("Tema yüzeyinde karo tanımlı değil.");
            return choices[SelectVariant(x, y, choices.Count)];
        }
    }
}
