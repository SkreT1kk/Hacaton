using System;
using System.Collections.Generic;

namespace Hacaton.Core
{
    public enum PointLocation { Outside, Boundary, Inside }

    public static class Geometry
    {
        public static bool AreNeighbors(GridPoint a, GridPoint b)
        {
            return Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y)) == 1;
        }

        private static long Cross(long ax, long ay, long bx, long by, long px, long py)
        {
            return (bx - ax) * (py - ay) - (by - ay) * (px - ax);
        }

        private static bool OnSegment(long ax, long ay, long bx, long by, long px, long py)
        {
            return Cross(ax, ay, bx, by, px, py) == 0 &&
                px >= Math.Min(ax, bx) && px <= Math.Max(ax, bx) &&
                py >= Math.Min(ay, by) && py <= Math.Max(ay, by);
        }

        public static bool SegmentsIntersect(GridPoint a, GridPoint b, GridPoint c, GridPoint d)
        {
            long abC = Cross(a.X, a.Y, b.X, b.Y, c.X, c.Y);
            long abD = Cross(a.X, a.Y, b.X, b.Y, d.X, d.Y);
            long cdA = Cross(c.X, c.Y, d.X, d.Y, a.X, a.Y);
            long cdB = Cross(c.X, c.Y, d.X, d.Y, b.X, b.Y);
            if (abC == 0 && OnSegment(a.X, a.Y, b.X, b.Y, c.X, c.Y)) return true;
            if (abD == 0 && OnSegment(a.X, a.Y, b.X, b.Y, d.X, d.Y)) return true;
            if (cdA == 0 && OnSegment(c.X, c.Y, d.X, d.Y, a.X, a.Y)) return true;
            if (cdB == 0 && OnSegment(c.X, c.Y, d.X, d.Y, b.X, b.Y)) return true;
            return Math.Sign(abC) != Math.Sign(abD) && Math.Sign(cdA) != Math.Sign(cdB);
        }

        public static bool HasSelfIntersection(IReadOnlyList<GridPoint> polygon)
        {
            var visited = new HashSet<GridPoint>();
            for (int i = 0; i < polygon.Count; i++)
                if (!visited.Add(polygon[i])) return true;

            for (int i = 0; i < polygon.Count; i++)
            {
                int nextI = (i + 1) % polygon.Count;
                for (int j = i + 1; j < polygon.Count; j++)
                {
                    int nextJ = (j + 1) % polygon.Count;
                    if (nextI == j || nextJ == i) continue;
                    if (SegmentsIntersect(polygon[i], polygon[nextI], polygon[j], polygon[nextJ])) return true;
                }
            }
            return TwiceArea(polygon) == 0;
        }

        public static long TwiceArea(IReadOnlyList<GridPoint> polygon)
        {
            long area = 0;
            for (int i = 0; i < polygon.Count; i++)
            {
                GridPoint a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                area += (long)a.X * b.Y - (long)b.X * a.Y;
            }
            return Math.Abs(area);
        }

        public static PointLocation Locate(GridPoint point, IReadOnlyList<GridPoint> polygon)
        {
            return LocateQuarter(point.X * 4, point.Y * 4, polygon);
        }

        // Exact winding number. Coordinates are multiplied by four, avoiding
        // floating-point tolerances even where two diagonals cross at half a cell.
        public static PointLocation LocateQuarter(int x4, int y4, IReadOnlyList<GridPoint> polygon)
        {
            int winding = 0;
            for (int i = 0; i < polygon.Count; i++)
            {
                GridPoint a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                long ax = a.X * 4, ay = a.Y * 4, bx = b.X * 4, by = b.Y * 4;
                if (OnSegment(ax, ay, bx, by, x4, y4)) return PointLocation.Boundary;
                long cross = Cross(ax, ay, bx, by, x4, y4);
                if (ay <= y4 && by > y4 && cross > 0) winding++;
                else if (ay > y4 && by <= y4 && cross < 0) winding--;
            }
            return winding == 0 ? PointLocation.Outside : PointLocation.Inside;
        }

        public static bool SameBoundary(IReadOnlyList<GridPoint> a, IReadOnlyList<GridPoint> b)
        {
            if (a.Count != b.Count) return false;
            for (int start = 0; start < b.Count; start++)
            {
                if (a[0] != b[start]) continue;
                bool forward = true, backward = true;
                for (int i = 0; i < a.Count; i++)
                {
                    forward &= a[i] == b[(start + i) % b.Count];
                    backward &= a[i] == b[(start - i + b.Count) % b.Count];
                }
                if (forward || backward) return true;
            }
            return false;
        }

        // Requires unit horizontal/vertical/diagonal edges. Such edges can intersect
        // only at their endpoints or halfway along them. Quarter samples therefore
        // visit every open piece of an edge, including a diagonal with both endpoints
        // on another polygon's boundary but its middle strictly inside.
        public static bool HasBoundaryPartInside(IReadOnlyList<GridPoint> boundary, IReadOnlyList<GridPoint> polygon)
        {
            for (int i = 0; i < boundary.Count; i++)
            {
                GridPoint a = boundary[i], b = boundary[(i + 1) % boundary.Count];
                for (int t = 0; t < 4; t++)
                    if (LocateQuarter(a.X * 4 + (b.X - a.X) * t,
                        a.Y * 4 + (b.Y - a.Y) * t, polygon) == PointLocation.Inside) return true;
            }
            return false;
        }
    }
}
