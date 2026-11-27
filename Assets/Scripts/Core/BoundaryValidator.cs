using System;
using System.Collections.Generic;

namespace Hacaton.Core
{
    public enum BoundaryError { None, NotNeighbors, NoPoint, DifferentColors, SelfIntersection, Duplicate, Inside }

    public sealed class BoundaryResult
    {
        public BoundaryError Error { get; }
        public bool IsValid { get { return Error == BoundaryError.None; } }
        public IReadOnlyList<int> CapturedTerritoryNumbers { get; }
        public string Message
        {
            get
            {
                switch (Error)
                {
                    case BoundaryError.NotNeighbors: return "Not neighbors";
                    case BoundaryError.NoPoint: return "No point";
                    case BoundaryError.DifferentColors: return "Different colors";
                    case BoundaryError.SelfIntersection: return "Self-intersection";
                    case BoundaryError.Duplicate: return "Duplicate";
                    case BoundaryError.Inside: return "Inside";
                    default: return "OK";
                }
            }
        }

        internal BoundaryResult(BoundaryError error, List<int> captured = null)
        {
            Error = error;
            CapturedTerritoryNumbers = (captured ?? new List<int>()).AsReadOnly();
        }
    }

    public static class BoundaryValidator
    {
        public static BoundaryResult Validate(BoardState board, IReadOnlyList<GridPoint> boundary)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (boundary == null) throw new ArgumentNullException(nameof(boundary));
            if (boundary.Count < 3) throw new ArgumentException("A boundary needs at least three points.");
            for (int i = 0; i < boundary.Count; i++)
                if (!board.Contains(boundary[i])) throw new ArgumentOutOfRangeException(nameof(boundary));

            // Separate passes preserve the contest's REQUIRED priority of errors.
            for (int i = 0; i < boundary.Count; i++)
                if (!Geometry.AreNeighbors(boundary[i], boundary[(i + 1) % boundary.Count]))
                    return new BoundaryResult(BoundaryError.NotNeighbors);
            for (int i = 0; i < boundary.Count; i++)
                if (board.GetPoint(boundary[i]) == PointColor.None)
                    return new BoundaryResult(BoundaryError.NoPoint);
            PointColor color = board.GetPoint(boundary[0]);
            for (int i = 1; i < boundary.Count; i++)
                if (board.GetPoint(boundary[i]) != color)
                    return new BoundaryResult(BoundaryError.DifferentColors);
            if (Geometry.HasSelfIntersection(boundary)) return new BoundaryResult(BoundaryError.SelfIntersection);
            foreach (Territory territory in board.Territories)
                if (Geometry.SameBoundary(boundary, territory.Boundary)) return new BoundaryResult(BoundaryError.Duplicate);
            foreach (Territory territory in board.Territories)
                if (Geometry.HasBoundaryPartInside(boundary, territory.Boundary))
                    return new BoundaryResult(BoundaryError.Inside);

            var captured = new List<int>();
            for (int i = 0; i < board.Territories.Count; i++)
                if (Geometry.HasBoundaryPartInside(board.Territories[i].Boundary, boundary)) captured.Add(i + 1);
            return new BoundaryResult(BoundaryError.None, captured);
        }
    }
}
