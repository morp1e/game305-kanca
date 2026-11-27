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

        public static int GetMask(bool north, bool east, bool south, bool west) =>
            (north ? 1 : 0) | (east ? 2 : 0) | (south ? 4 : 0) | (west ? 8 : 0);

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
            if (surface.RulePatterns.TryGetValue(mask, out var pattern))
            {
                var size = surface.RulePatternSizes[mask];
                return Pattern(pattern, size.width, size.height, x, y);
            }
            List<LevelThemeTile> choices = surface.Rules.TryGetValue(mask, out var rule) ? rule : surface.Fill;
            List<int> weights = surface.Rules.ContainsKey(mask)
                ? surface.RuleWeights.TryGetValue(mask, out var ruleWeights) ? ruleWeights : null
                : surface.FillWeights;
            if (choices == null || choices.Count == 0)
            {
                if (surface.FillPatternWidth > 0 && surface.FillPatternHeight > 0)
                    return Pattern(surface.FillPattern, surface.FillPatternWidth, surface.FillPatternHeight, x, y);
                throw new InvalidOperationException("Tema yüzeyinde karo tanımlı değil.");
            }
            return choices[weights != null && weights.Count == choices.Count
                ? SelectWeightedVariant(x, y, weights)
                : SelectVariant(x, y, choices.Count)];
        }

        public static int SelectWeightedVariant(int x, int y, IReadOnlyList<int> weights)
        {
            if (weights == null || weights.Count == 0) throw new ArgumentException("Ağırlık listesi boş.", nameof(weights));
            long total = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0) throw new ArgumentException("Ağırlıklar pozitif olmalı.", nameof(weights));
                total += weights[i];
            }
            long pick = StableHash(x, y) % total;
            for (int i = 0; i < weights.Count; i++)
            {
                if (pick < weights[i]) return i;
                pick -= weights[i];
            }
            return weights.Count - 1;
        }

        public static LevelThemeTile Pattern(IReadOnlyList<LevelThemeTile> tiles, int width, int height, int x, int y)
        {
            if (tiles == null || width <= 0 || height <= 0 || tiles.Count != width * height)
                throw new ArgumentException("Makro desen ölçüsü hatalı.");
            int column = ((x % width) + width) % width;
            int row = ((y % height) + height) % height;
            return tiles[row * width + column];
        }

        static long StableHash(int x, int y)
        {
            int hash = unchecked(x * 73856093 ^ y * 19349663);
            return Math.Abs((long)hash);
        }
    }
}
