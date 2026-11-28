using System;
using System.Collections.Generic;

namespace Game.Level.Decor
{
    public enum ChurchDecorKind
    {
        Banner,
        StatueRelief,
        CrossRelief,
        Rubble,
        CandleRemains,
        Chain
    }

    public struct ChurchDecorPlacement
    {
        public ChurchDecorKind Kind;
        public float X;
        public float Y;
        public bool FlipX;

        public ChurchDecorPlacement(ChurchDecorKind kind, float x, float y, bool flipX)
        {
            Kind = kind;
            X = x;
            Y = y;
            FlipX = flipX;
        }
    }

    /// <summary>Deterministic, collision-free visual anchors derived from the level grid.</summary>
    public static class ChurchDecorPlacementPlanner
    {
        const int WallStartY = 14;
        const int ChainStartY = 24;
        const int WallSpacingX = 11;

        public static List<ChurchDecorPlacement> Build(char[][] cellsBottomUp, int width, int height)
        {
            if (cellsBottomUp == null) throw new ArgumentNullException(nameof(cellsBottomUp));
            if (width <= 0 || height <= 0 || cellsBottomUp.Length < height)
                throw new ArgumentOutOfRangeException(nameof(width), "Harita boyutları pozitif olmalı.");

            var placements = new List<ChurchDecorPlacement>();
            var markers = FindMarkers(cellsBottomUp, width, height);
            AddWallDecor(cellsBottomUp, width, height, markers, placements);
            AddChains(cellsBottomUp, width, height, markers, placements);
            AddFloorRemains(cellsBottomUp, width, height, markers, placements);
            return placements;
        }

        static void AddWallDecor(char[][] cells, int width, int height, List<Cell> markers, List<ChurchDecorPlacement> output)
        {
            ChurchDecorKind[] kinds = { ChurchDecorKind.Banner, ChurchDecorKind.StatueRelief, ChurchDecorKind.CrossRelief };
            for (int y = WallStartY; y < height - 3; y++)
            for (int x = 2; x < width - 2; x++)
            {
                if (CellAt(cells, width, height, x, y) != '#') continue;
                if (CellAt(cells, width, height, x, y - 1) != '#' && CellAt(cells, width, height, x, y + 1) != '#') continue;
                bool faceLeft = IsOpen(cells, width, height, x - 1, y) && IsClearColumn(cells, width, height, x - 1, y, 3) && IsOpen(cells, width, height, x - 2, y);
                bool faceRight = IsOpen(cells, width, height, x + 1, y) && IsClearColumn(cells, width, height, x + 1, y, 3) && IsOpen(cells, width, height, x + 2, y);
                if (!faceLeft && !faceRight) continue;

                bool flip = !faceLeft && faceRight;
                float anchorX = x + (flip ? 2f : -1f);
                float anchorY = y + 0.2f;
                if (TooNear(output, ChurchDecorKind.Banner, ChurchDecorKind.StatueRelief, ChurchDecorKind.CrossRelief,
                        anchorX, anchorY, WallSpacingX, 5f) || NearMarker(markers, anchorX, anchorY, 3f, 3.5f)) continue;

                output.Add(new ChurchDecorPlacement(kinds[output.Count % kinds.Length], anchorX, anchorY, flip));
            }
        }

        static void AddChains(char[][] cells, int width, int height, List<Cell> markers, List<ChurchDecorPlacement> output)
        {
            for (int y = ChainStartY; y < height - 2; y++)
            for (int x = 4; x < width - 4; x++)
            {
                if (CellAt(cells, width, height, x, y) != '#' || !IsOpen(cells, width, height, x, y - 1) ||
                    !IsClearColumn(cells, width, height, x, y - 3, 3) || y < 25 ||
                    (CellAt(cells, width, height, x - 1, y) != '#' && CellAt(cells, width, height, x + 1, y) != '#'))
                    continue;
                if (TooNear(output, ChurchDecorKind.Chain, ChurchDecorKind.Chain, ChurchDecorKind.Chain,
                        x + .5f, y - 1f, 10f, 5f) || NearMarker(markers, x + .5f, y - 1f, 2.5f, 4f)) continue;

                output.Add(new ChurchDecorPlacement(ChurchDecorKind.Chain, x + .5f, y - .15f, false));
            }
        }

        static void AddFloorRemains(char[][] cells, int width, int height, List<Cell> markers, List<ChurchDecorPlacement> output)
        {
            int remainsIndex = 0;
            for (int y = 2; y < height - 2; y++)
            for (int x = 3; x < width - 3; x++)
            {
                if (CellAt(cells, width, height, x, y) != '#' || !IsOpen(cells, width, height, x, y + 1)) continue;
                if (!IsClearColumn(cells, width, height, x, y + 1, 2) ||
                    NearMarker(markers, x + .5f, y + .04f, 2.5f, 2f)) continue;

                ChurchDecorKind kind = remainsIndex % 3 == 0 ? ChurchDecorKind.CandleRemains : ChurchDecorKind.Rubble;
                if (TooNear(output, ChurchDecorKind.Rubble, ChurchDecorKind.CandleRemains, ChurchDecorKind.CandleRemains,
                        x + .5f, y + .04f, 13f, 3f)) continue;
                output.Add(new ChurchDecorPlacement(kind, x + .5f, y + .04f, false));
                remainsIndex++;
            }
        }

        static bool TooNear(List<ChurchDecorPlacement> existing, ChurchDecorKind first, ChurchDecorKind second,
            ChurchDecorKind third, float x, float y, float rangeX, float rangeY)
        {
            for (int i = 0; i < existing.Count; i++)
            {
                ChurchDecorPlacement placement = existing[i];
                if (placement.Kind != first && placement.Kind != second && placement.Kind != third) continue;
                if (Math.Abs(placement.X - x) < rangeX && Math.Abs(placement.Y - y) < rangeY) return true;
            }
            return false;
        }

        static List<Cell> FindMarkers(char[][] cells, int width, int height)
        {
            var markers = new List<Cell>();
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                char value = CellAt(cells, width, height, x, y);
                if (value != ' ' && value != '.' && value != '#' && value != 'X' && value != '~' && value != '%' && value != '^')
                    markers.Add(new Cell(x, y));
            }
            return markers;
        }

        static bool NearMarker(List<Cell> markers, float x, float y, float rangeX, float rangeY)
        {
            for (int i = 0; i < markers.Count; i++)
                if (Math.Abs(markers[i].X + .5f - x) < rangeX && Math.Abs(markers[i].Y - y) < rangeY)
                    return true;
            return false;
        }

        static bool IsClearColumn(char[][] cells, int width, int height, int x, int y, int count)
        {
            for (int offset = 0; offset < count; offset++)
                if (!IsOpen(cells, width, height, x, y + offset)) return false;
            return true;
        }

        static bool IsOpen(char[][] cells, int width, int height, int x, int y)
        {
            char value = CellAt(cells, width, height, x, y);
            return value == ' ' || value == '.';
        }

        static char CellAt(char[][] cells, int width, int height, int x, int y)
        {
            if (x < 0 || y < 0 || x >= width || y >= height || cells[y] == null || x >= cells[y].Length) return ' ';
            return cells[y][x];
        }

        struct Cell
        {
            public int X;
            public int Y;

            public Cell(int x, int y) { X = x; Y = y; }
        }
    }
}
