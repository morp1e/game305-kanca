using System;

namespace Game.Level
{
    [Serializable]
    public struct LevelThemeTile : IEquatable<LevelThemeTile>
    {
        public int Column;
        public int Row;

        public LevelThemeTile(int column, int row)
        {
            Column = column;
            Row = row;
        }

        public bool Equals(LevelThemeTile other) => Column == other.Column && Row == other.Row;
        public override bool Equals(object value) => value is LevelThemeTile other && Equals(other);
        public override int GetHashCode() => unchecked(Column * 397 ^ Row);
    }
}
