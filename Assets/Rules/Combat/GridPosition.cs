using System;

namespace Jitaku.Rules.Combat
{
    /// <summary>
    /// A cell on a combat arena grid. One cell is 5 feet, matching the tabletop scale
    /// that arena geometry is authored to. Overworld locations have no grid and never
    /// use this type.
    /// </summary>
    public readonly struct GridPosition : IEquatable<GridPosition>
    {
        public const int FeetPerCell = 5;

        public GridPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }
        public int Y { get; }

        /// <summary>
        /// Chebyshev distance in cells. The SRD's standard rule counts a diagonal as
        /// 5 feet, so diagonal movement is not more expensive than orthogonal.
        /// </summary>
        public int DistanceInCells(GridPosition other) =>
            Math.Max(Math.Abs(X - other.X), Math.Abs(Y - other.Y));

        public int DistanceInFeet(GridPosition other) => DistanceInCells(other) * FeetPerCell;

        public bool IsAdjacent(GridPosition other) => this != other && DistanceInCells(other) == 1;

        public bool IsWithinReach(GridPosition other, int reachFeet) =>
            DistanceInFeet(other) <= reachFeet;

        public bool Equals(GridPosition other) => X == other.X && Y == other.Y;

        public override bool Equals(object obj) => obj is GridPosition other && Equals(other);

        public override int GetHashCode() => unchecked((X * 397) ^ Y);

        public static bool operator ==(GridPosition a, GridPosition b) => a.Equals(b);

        public static bool operator !=(GridPosition a, GridPosition b) => !a.Equals(b);

        public override string ToString() => $"({X},{Y})";
    }
}
