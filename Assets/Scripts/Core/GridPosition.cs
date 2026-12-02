using System;

namespace BlockBlast.Core
{
    public readonly struct GridPosition : IEquatable<GridPosition>
    {
        public int Row { get; }
        public int Col { get; }

        public GridPosition(int row, int col)
        {
            Row = row;
            Col = col;
        }

        public bool Equals(GridPosition other)
        {
            return Row == other.Row && Col == other.Col;
        }

        public override bool Equals(object obj)
        {
            return obj is GridPosition other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Row * 397) ^ Col;
            }
        }

        public static bool operator ==(GridPosition left, GridPosition right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(GridPosition left, GridPosition right)
        {
            return !left.Equals(right);
        }

        public override string ToString()
        {
            return "(" + Row + ", " + Col + ")";
        }
    }
}
