using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Hacaton.Core
{
    public enum PointColor { None, Black, Red }

    [Serializable]
    public struct GridPoint : IEquatable<GridPoint>
    {
        public int X { get; }
        public int Y { get; }
        public GridPoint(int x, int y) { X = x; Y = y; }
        public bool Equals(GridPoint other) { return X == other.X && Y == other.Y; }
        public override bool Equals(object obj) { return obj is GridPoint && Equals((GridPoint)obj); }
        public override int GetHashCode() { return (X * 397) ^ Y; }
        public override string ToString() { return X + " " + Y; }
        public static bool operator ==(GridPoint a, GridPoint b) { return a.Equals(b); }
        public static bool operator !=(GridPoint a, GridPoint b) { return !a.Equals(b); }
    }

    public sealed class Territory
    {
        public IReadOnlyList<GridPoint> Boundary { get; }
        public PointColor Color { get; }
        public double Area { get { return Geometry.TwiceArea(Boundary) / 2.0; } }

        public Territory(PointColor color, IEnumerable<GridPoint> boundary)
        {
            if (color == PointColor.None) throw new ArgumentException("Territory must have an owner.");
            if (boundary == null) throw new ArgumentNullException(nameof(boundary));
            var points = new List<GridPoint>(boundary);
            if (points.Count < 3) throw new ArgumentException("A boundary needs at least three points.");
            Color = color;
            Boundary = new ReadOnlyCollection<GridPoint>(points);
        }
    }

    // Coordinates match the contest: origin at top left, x right, y down.
    // N cells have N+1 intersections along each axis.
    public sealed class BoardState
    {
        private readonly PointColor[,] points;
        private readonly List<Territory> territories = new List<Territory>();
        public int Size { get; }
        public IReadOnlyList<Territory> Territories { get; }
        public readonly HashSet<GridPoint> Treasures = new HashSet<GridPoint>();

        public BoardState(int size)
        {
            if (size < 1 || size > 20) throw new ArgumentOutOfRangeException(nameof(size));
            Size = size;
            points = new PointColor[size + 1, size + 1];
            Territories = territories.AsReadOnly();
        }

        public bool Contains(GridPoint point)
        {
            return point.X >= 0 && point.Y >= 0 && point.X <= Size && point.Y <= Size;
        }

        public PointColor GetPoint(GridPoint point)
        {
            if (!Contains(point)) throw new ArgumentOutOfRangeException(nameof(point));
            return points[point.X, point.Y];
        }

        public void SetPoint(GridPoint point, PointColor color)
        {
            if (!Contains(point)) throw new ArgumentOutOfRangeException(nameof(point));
            if (color < PointColor.None || color > PointColor.Red) throw new ArgumentOutOfRangeException(nameof(color));
            points[point.X, point.Y] = color;
        }

        public void AddTerritory(Territory territory)
        {
            if (territory == null) throw new ArgumentNullException(nameof(territory));
            territories.Add(territory);
        }

        public void RemoveTerritoryAt(int index) { territories.RemoveAt(index); }

        public BoardState Clone()
        {
            var copy = new BoardState(Size);
            Array.Copy(points, copy.points, points.Length);
            copy.territories.AddRange(territories); // Territories are immutable.
            copy.Treasures.UnionWith(Treasures);
            return copy;
        }
    }
}
