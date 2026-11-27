using System;
using System.Collections.Generic;
using Hacaton.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Hacaton.Presentation
{
    // One mesh for the entire board; no GameObject per intersection.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BoardGraphic : UnityEngine.UI.MaskableGraphic,
        IPointerClickHandler, IPointerMoveHandler, IPointerExitHandler
    {
        public event Action<GridPoint> PointClicked;
        public GameSession Session { get; private set; }
        public bool InputEnabled { get; set; }
        private GridPoint? hover;
        private GridPoint? pulse;
        private float pulseStart;
        private Color pulseColor;
        private readonly Dictionary<GridPoint, PointColor> knownPoints = new Dictionary<GridPoint, PointColor>();
        private readonly Dictionary<GridPoint, float> pointBirths = new Dictionary<GridPoint, float>();
        private readonly Dictionary<Territory, float> territoryBirths = new Dictionary<Territory, float>();
        private int previousPathCount;
        private float strokeStart;
        [Range(0.1f, 1)] public float DotDuration = 0.28f;
        [Range(0.1f, 2)] public float WashDuration = 0.85f;
        [Range(0.05f, 0.5f)] public float StrokeDuration = 0.13f;
        public bool IsAnimating { get { return Time.unscaledTime < animationUntil; } }
        private float animationUntil;
        public int PreviewSize = 10;
        private int Size { get { return Session == null ? PreviewSize : Session.Board.Size; } }
        public float CellSize { get { return Mathf.Max(1, Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) - 80) / Size; } }

        public void Bind(GameSession session)
        {
            Session = session; hover = null; pulse = null; knownPoints.Clear(); pointBirths.Clear(); territoryBirths.Clear(); previousPathCount = 0;
            Refresh();
        }
        public void Refresh()
        {
            float now = Time.unscaledTime;
            if (Session != null)
            {
                for (int y = 0; y <= Size; y++) for (int x = 0; x <= Size; x++)
                {
                    var p = new GridPoint(x, y);
                    PointColor owner = Session.Board.GetPoint(p), old;
                    if (owner != PointColor.None && (!knownPoints.TryGetValue(p, out old) || old != owner))
                    { pointBirths[p] = now; animationUntil = now + WashDuration; }
                    knownPoints[p] = owner;
                }
                var alive = new HashSet<Territory>(Session.Board.Territories);
                var removed = new List<Territory>();
                foreach (var item in territoryBirths) if (!alive.Contains(item.Key)) removed.Add(item.Key);
                foreach (var item in removed) territoryBirths.Remove(item);
                foreach (var territory in Session.Board.Territories)
                    if (!territoryBirths.ContainsKey(territory)) { territoryBirths[territory] = now; animationUntil = now + WashDuration; }
                if (Session.Path.Count > previousPathCount) { strokeStart = now; animationUntil = Mathf.Max(animationUntil, now + StrokeDuration); }
                previousPathCount = Session.Path.Count;
            }
            SetVerticesDirty();
        }
        public void Pulse(GridPoint point)
        {
            pulse = point; pulseStart = Time.unscaledTime;
            pulseColor = Session == null ? Palette.Ink : PlayerColor(Session.Board.GetPoint(point));
            animationUntil = Mathf.Max(animationUntil, pulseStart + 0.45f); SetVerticesDirty();
        }
        private void Update()
        {
            if (pulse.HasValue || Time.unscaledTime < animationUntil + 0.06f)
            {
                if (Time.unscaledTime - pulseStart > 0.45f) pulse = null;
                SetVerticesDirty();
            }
        }

        public Vector2 LocalPosition(GridPoint point)
        {
            float side = CellSize * Size;
            return rectTransform.rect.center + new Vector2(-side / 2 + point.X * CellSize, side / 2 - point.Y * CellSize);
        }

        public bool TryPick(Vector2 screenPosition, Camera eventCamera, out GridPoint point)
        {
            point = default(GridPoint);
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPosition, eventCamera, out local)) return false;
            float side = CellSize * Size;
            Vector2 relative = local - rectTransform.rect.center;
            int x = Mathf.RoundToInt((relative.x + side / 2) / CellSize);
            int y = Mathf.RoundToInt((side / 2 - relative.y) / CellSize);
            if (x < 0 || y < 0 || x > Size || y > Size) return false;
            point = new GridPoint(x, y);
            return Vector2.Distance(local, LocalPosition(point)) <= CellSize * 0.43f;
        }

        public void OnPointerClick(PointerEventData data)
        {
            if (!InputEnabled || data.button != PointerEventData.InputButton.Left) return;
            GridPoint point;
            if (TryPick(data.position, data.pressEventCamera, out point)) PointClicked?.Invoke(point);
        }
        public void OnPointerMove(PointerEventData data)
        {
            GridPoint point;
            GridPoint? next = InputEnabled && TryPick(data.position, data.enterEventCamera, out point) ? point : (GridPoint?)null;
            if (hover != next) { hover = next; SetVerticesDirty(); }
        }
        public void OnPointerExit(PointerEventData data) { hover = null; SetVerticesDirty(); }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();
            float cell = CellSize;
            float dotRadius = Mathf.Clamp(cell * 0.13f, 3.5f, 8f);
            for (int i = 0; i <= Size; i++)
            {
                Line(mesh, LocalPosition(new GridPoint(i, 0)), LocalPosition(new GridPoint(i, Size)), 1.1f, Palette.Alpha(Palette.Grid, 0.9f));
                Line(mesh, LocalPosition(new GridPoint(0, i)), LocalPosition(new GridPoint(Size, i)), 1.1f, Palette.Alpha(Palette.Grid, 0.9f));
            }
            for (int y = 0; y <= Size; y++) for (int x = 0; x <= Size; x++)
                Circle(mesh, LocalPosition(new GridPoint(x,y)), Mathf.Clamp(cell*0.022f,0.8f,1.5f), Palette.Alpha(Palette.Ink,0.36f));
            if (Session == null)
            {
                if (Size == 8)
                {
                    DrawPreview(mesh, new[] { new GridPoint(1, 1), new GridPoint(2, 1), new GridPoint(3, 2), new GridPoint(3, 3), new GridPoint(2, 4), new GridPoint(1, 3), new GridPoint(1, 2) }, Palette.Ink, dotRadius);
                    DrawPreview(mesh, new[] { new GridPoint(5, 2), new GridPoint(6, 1), new GridPoint(7, 2), new GridPoint(7, 3), new GridPoint(6, 4), new GridPoint(5, 3) }, Palette.Red, dotRadius);
                    Circle(mesh, LocalPosition(new GridPoint(3, 6)), dotRadius, Palette.Ink);
                    Circle(mesh, LocalPosition(new GridPoint(2, 7)), dotRadius, Palette.Ink);
                    Circle(mesh, LocalPosition(new GridPoint(5, 6)), dotRadius, Palette.Red);
                    Circle(mesh, LocalPosition(new GridPoint(6, 7)), dotRadius, Palette.Red);
                }
                return;
            }
            foreach (Territory territory in Session.Board.Territories)
            {
                Color tint = PlayerColor(territory.Color);
                float birth;
                float progress = territoryBirths.TryGetValue(territory, out birth) ? Mathf.Clamp01((Time.unscaledTime - birth) / WashDuration) : 1;
                FillPolygon(mesh, territory.Boundary, Palette.Alpha(tint, 0.18f), progress);
                for (int i = 0; i < territory.Boundary.Count; i++)
                    InkLine(mesh, LocalPosition(territory.Boundary[i]), LocalPosition(territory.Boundary[(i + 1) % territory.Boundary.Count]), 3.1f, tint);
            }
            for (int i = 1; i < Session.Path.Count; i++)
            {
                float t = i == Session.Path.Count - 1 ? Mathf.Clamp01((Time.unscaledTime - strokeStart) / StrokeDuration) : 1;
                InkLine(mesh, LocalPosition(Session.Path[i - 1]), Vector2.Lerp(LocalPosition(Session.Path[i - 1]), LocalPosition(Session.Path[i]), 1 - Mathf.Pow(1 - t, 3)), 2.8f, PlayerColor(Session.CurrentPlayer));
            }
            for (int y = 0; y <= Size; y++)
                for (int x = 0; x <= Size; x++)
                {
                    var point = new GridPoint(x, y);
                    PointColor owner = Session.Board.GetPoint(point);
                    if (owner != PointColor.None)
                    {
                        float birth;
                        float t = pointBirths.TryGetValue(point, out birth) ? Mathf.Clamp01((Time.unscaledTime - birth) / DotDuration) : 1;
                        float c = t - 1;
                        float scale = 1 + 2.70158f * c * c * c + 1.70158f * c * c;
                        Circle(mesh, LocalPosition(point), dotRadius * Mathf.Max(0.01f, scale), PlayerColor(owner));
                    }
                }
            if (Session.Path.Count > 0)
            {
                Vector2 start = LocalPosition(Session.Path[0]);
                Circle(mesh, start, dotRadius + 4, Palette.Card);
                Circle(mesh, start, dotRadius + 2, PlayerColor(Session.CurrentPlayer));
                Circle(mesh, start, dotRadius - 1, Palette.Card);
            }
            if (hover.HasValue && InputEnabled)
                Circle(mesh, LocalPosition(hover.Value), dotRadius + 5, Palette.Alpha(PlayerColor(Session.CurrentPlayer), 0.22f));
            if (pulse.HasValue)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - pulseStart) / 0.45f);
                Circle(mesh, LocalPosition(pulse.Value), dotRadius + 2 + t * 11, Palette.Alpha(pulseColor, (1 - t) * 0.14f));
                for (int i = 0; i < 5; i++)
                {
                    float angle = i * 2.4f + 0.6f;
                    Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (dotRadius + 3 + t * 12);
                    Circle(mesh, LocalPosition(pulse.Value) + offset, (1 - t) * (1.4f + i * 0.17f), Palette.Alpha(pulseColor, (1 - t) * 0.35f));
                }
            }
        }

        public static Color PlayerColor(PointColor color) { return color == PointColor.Red ? Palette.Red : Palette.Ink; }
        private void DrawPreview(UnityEngine.UI.VertexHelper mesh, GridPoint[] boundary, Color tint, float radius)
        {
            FillPolygon(mesh, boundary, Palette.Alpha(tint, 0.12f));
            for (int i = 0; i < boundary.Length; i++)
            {
                InkLine(mesh, LocalPosition(boundary[i]), LocalPosition(boundary[(i + 1) % boundary.Length]), 3, tint);
                Circle(mesh, LocalPosition(boundary[i]), radius, tint);
            }
        }
        private static void Vertex(UnityEngine.UI.VertexHelper mesh, Vector2 point, Color tint)
        {
            mesh.AddVert(point, tint, Vector2.zero);
        }
        private static void Line(UnityEngine.UI.VertexHelper mesh, Vector2 a, Vector2 b, float width, Color tint)
        {
            if ((b - a).sqrMagnitude < 0.001f) return;
            Vector2 n = new Vector2(-(b - a).y, (b - a).x).normalized * (width / 2);
            int start = mesh.currentVertCount;
            Vertex(mesh, a - n, tint); Vertex(mesh, a + n, tint); Vertex(mesh, b + n, tint); Vertex(mesh, b - n, tint);
            mesh.AddTriangle(start, start + 1, start + 2); mesh.AddTriangle(start, start + 2, start + 3);
        }
        private static void InkLine(UnityEngine.UI.VertexHelper mesh, Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 normal = new Vector2(-(b-a).y, (b-a).x).normalized;
            Vector2 previous = a;
            const int pieces = 5;
            for (int i = 1; i <= pieces; i++)
            {
                float t = i / (float)pieces;
                float seed = a.x * 0.08f + a.y * 0.07f;
                Vector2 next = Vector2.Lerp(a, b, t) + normal * Mathf.Sin(t * Mathf.PI) * Mathf.Sin(seed + i * 2.3f) * (width < 1 ? 0.3f : 0.65f);
                Line(mesh, previous, next, width * (1 + 0.07f * Mathf.Sin(seed + i * 1.4f)), tint);
                previous = next;
            }
        }
        private static void Circle(UnityEngine.UI.VertexHelper mesh, Vector2 center, float radius, Color tint)
        {
            int start = mesh.currentVertCount;
            Vertex(mesh, center, tint);
            const int segments = 24;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                float grain = 1 + 0.035f * Mathf.Sin(i * 2.3f + center.x * 0.13f) + 0.02f * Mathf.Cos(i * 4.1f + center.y * 0.07f);
                Vertex(mesh, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius * grain, tint);
                if (i > 0) mesh.AddTriangle(start, start + i, start + i + 1);
            }
        }
        private static void Ring(UnityEngine.UI.VertexHelper mesh, Vector2 center, float radius, float width, Color tint)
        {
            const int segments = 32;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments, b = (i + 1) * Mathf.PI * 2 / segments;
                Line(mesh, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius, width, tint);
            }
        }

        // Ear clipping supports concave territories. Remove collinear grid vertices
        // first so long straight walls cannot prevent an ear from being found.
        private void FillPolygon(UnityEngine.UI.VertexHelper mesh, IReadOnlyList<GridPoint> boundary, Color tint, float reveal = 1)
        {
            var vertices = new List<Vector2>();
            for (int i = 0; i < boundary.Count; i++)
            {
                GridPoint a = boundary[(i + boundary.Count - 1) % boundary.Count], b = boundary[i], c = boundary[(i + 1) % boundary.Count];
                if ((b.X - a.X) * (c.Y - b.Y) != (b.Y - a.Y) * (c.X - b.X)) vertices.Add(LocalPosition(b));
            }
            float signed = 0;
            for (int i = 0; i < vertices.Count; i++) signed += Cross(vertices[i], vertices[(i + 1) % vertices.Count]);
            if (signed < 0) vertices.Reverse();
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var vertex in vertices) { minY = Mathf.Min(minY, vertex.y); maxY = Mathf.Max(maxY, vertex.y); }
            float waterline = Mathf.Lerp(maxY + 6, minY - 6, 1 - Mathf.Pow(1 - reveal, 2));
            int budget = vertices.Count * vertices.Count;
            while (vertices.Count >= 3 && budget-- > 0)
            {
                bool cut = false;
                for (int i = 0; i < vertices.Count; i++)
                {
                    Vector2 a = vertices[(i + vertices.Count - 1) % vertices.Count], b = vertices[i], c = vertices[(i + 1) % vertices.Count];
                    if (Cross(b - a, c - b) <= 0.001f) continue;
                    bool contains = false;
                    for (int j = 0; j < vertices.Count; j++)
                    {
                        if (j == i || j == (i + 1) % vertices.Count || j == (i + vertices.Count - 1) % vertices.Count) continue;
                        Vector2 p = vertices[j];
                        if (Cross(b - a, p - a) >= -0.001f && Cross(c - b, p - b) >= -0.001f && Cross(a - c, p - c) >= -0.001f) { contains = true; break; }
                    }
                    if (contains) continue;
                    WashTriangle(mesh, a, b, c, tint, waterline, reveal >= 1);
                    vertices.RemoveAt(i); cut = true; break;
                }
                if (!cut) break;
            }
        }
        private static void WashTriangle(UnityEngine.UI.VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color tint, float waterline, bool complete)
        {
            var input = new[] { a, b, c };
            var clipped = new List<Vector2>(4);
            for (int i = 0; i < 3; i++)
            {
                Vector2 from = input[i], to = input[(i + 1) % 3];
                float d1 = from.y - waterline + Mathf.Sin(from.x * 0.045f) * 3;
                float d2 = to.y - waterline + Mathf.Sin(to.x * 0.045f) * 3;
                bool first = complete || d1 >= 0, second = complete || d2 >= 0;
                if (first) clipped.Add(from);
                if (first != second) clipped.Add(Vector2.Lerp(from, to, d1 / (d1 - d2)));
            }
            int start = mesh.currentVertCount;
            foreach (Vector2 point in clipped) Vertex(mesh, point, tint);
            for (int i = 1; i + 1 < clipped.Count; i++) mesh.AddTriangle(start, start + i, start + i + 1);
        }
        private static float Cross(Vector2 a, Vector2 b) { return a.x * b.y - a.y * b.x; }
    }
}
