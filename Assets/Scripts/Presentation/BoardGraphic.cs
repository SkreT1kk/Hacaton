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
        [Range(0.2f, 3f)] public float WallBuildDuration = 1.1f;
        public bool IsAnimating { get { return Time.unscaledTime < animationUntil; } }
        private float animationUntil;
        private Texture2D towerTexture;
        private readonly List<UnityEngine.UI.RawImage> towerImages = new List<UnityEngine.UI.RawImage>();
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
                    { pointBirths[p] = now; animationUntil = Mathf.Max(animationUntil, now + WashDuration); }
                    knownPoints[p] = owner;
                }
                var alive = new HashSet<Territory>(Session.Board.Territories);
                var removed = new List<Territory>();
                foreach (var item in territoryBirths) if (!alive.Contains(item.Key)) removed.Add(item.Key);
                foreach (var item in removed) territoryBirths.Remove(item);
                foreach (var territory in Session.Board.Territories)
                    if (!territoryBirths.ContainsKey(territory)) { territoryBirths[territory] = now; animationUntil = Mathf.Max(animationUntil, now + Mathf.Max(WashDuration, WallBuildDuration)); }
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
            UpdateTowerImages();
            if (pulse.HasValue || Time.unscaledTime < animationUntil + 0.06f)
            {
                if (Time.unscaledTime - pulseStart > 0.45f) pulse = null;
                SetVerticesDirty();
            }
        }

        private void UpdateTowerImages()
        {
            if (!towerTexture) towerTexture = Resources.Load<Texture2D>("MapTowers");
            if (!towerTexture) return;
            int index = 0;
            void AddTower(GridPoint point, bool red)
            {
                if (index == towerImages.Count)
                {
                    var obj = new GameObject("TowerArt", typeof(RectTransform), typeof(UnityEngine.UI.RawImage));
                    obj.transform.SetParent(transform, false);
                    var image = obj.GetComponent<UnityEngine.UI.RawImage>();
                    image.raycastTarget = false; image.texture = towerTexture;
                    towerImages.Add(image);
                }
                var tower = towerImages[index++];
                tower.gameObject.SetActive(true);
                tower.uvRect = red ? new Rect(.625f, .05f, .21f, .93f) : new Rect(.17f, .05f, .21f, .93f);
                var rect = tower.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.pivot = new Vector2(.5f, .12f);
                rect.anchoredPosition = LocalPosition(point) - rectTransform.rect.center;
                float width = Mathf.Clamp(CellSize * .68f, 12, 50);
                rect.sizeDelta = new Vector2(width, width * 1.45f);
            }
            if (Session == null && Size == 8)
            {
                foreach (var p in new[]{new GridPoint(1,1),new GridPoint(2,1),new GridPoint(3,2),new GridPoint(3,3),new GridPoint(2,4),new GridPoint(1,3),new GridPoint(1,2),new GridPoint(3,6),new GridPoint(2,7)}) AddTower(p,false);
                foreach (var p in new[]{new GridPoint(5,2),new GridPoint(6,1),new GridPoint(7,2),new GridPoint(7,3),new GridPoint(6,4),new GridPoint(5,3),new GridPoint(5,6),new GridPoint(6,7)}) AddTower(p,true);
            }
            else if (Session != null)
                for (int y=0;y<=Size;y++) for (int x=0;x<=Size;x++)
                {
                    var point=new GridPoint(x,y);var owner=Session.Board.GetPoint(point);
                    if(owner!=PointColor.None) AddTower(point,owner==PointColor.Red);
                }
            for (int i=index;i<towerImages.Count;i++) towerImages[i].gameObject.SetActive(false);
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
            {
                var node=LocalPosition(new GridPoint(x,y));
                float r=Mathf.Clamp(cell*.038f,1.2f,3f);
                Circle(mesh,node,r,Palette.Alpha(new Color(.42f,.32f,.20f),.65f));
                Circle(mesh,node,r*.66f,Palette.Alpha(new Color(.77f,.65f,.46f),.95f));
            }
            if (Session == null)
            {
                if (Size == 8)
                {
                    DrawPreview(mesh, new[] { new GridPoint(1, 1), new GridPoint(2, 1), new GridPoint(3, 2), new GridPoint(3, 3), new GridPoint(2, 4), new GridPoint(1, 3), new GridPoint(1, 2) }, Palette.Ink, dotRadius);
                    DrawPreview(mesh, new[] { new GridPoint(5, 2), new GridPoint(6, 1), new GridPoint(7, 2), new GridPoint(7, 3), new GridPoint(6, 4), new GridPoint(5, 3) }, Palette.Red, dotRadius);
                    Tower(mesh, LocalPosition(new GridPoint(3, 6)), Mathf.Clamp(CellSize*.22f,5,15), Palette.Ink);
                    Tower(mesh, LocalPosition(new GridPoint(2, 7)), Mathf.Clamp(CellSize*.22f,5,15), Palette.Ink);
                    Tower(mesh, LocalPosition(new GridPoint(5, 6)), Mathf.Clamp(CellSize*.22f,5,15), Palette.Red);
                    Tower(mesh, LocalPosition(new GridPoint(6, 7)), Mathf.Clamp(CellSize*.22f,5,15), Palette.Red);
                }
                return;
            }
            foreach (Territory territory in Session.Board.Territories)
            {
                Color tint = PlayerColor(territory.Color);
                float birth;
                float progress = territoryBirths.TryGetValue(territory, out birth) ? Mathf.Clamp01((Time.unscaledTime - birth) / WashDuration) : 1;
                FillPolygon(mesh, territory.Boundary, Palette.Alpha(territory.Color == PointColor.Black ? new Color(.47f,.55f,.27f) : new Color(.68f,.37f,.23f), 0.38f), progress);
                if (progress >= 1f) DrawGrass(mesh, territory.Boundary, territory.Color == PointColor.Red);
                float wallProgress=territoryBirths.TryGetValue(territory,out birth)?Mathf.Clamp01((Time.unscaledTime-birth)/Mathf.Max(.01f,WallBuildDuration)):1f;
                float length=0;
                for(int i=0;i<territory.Boundary.Count;i++)
                    length+=Vector2.Distance(LocalPosition(territory.Boundary[i]),LocalPosition(territory.Boundary[(i+1)%territory.Boundary.Count]));
                float remaining=length*wallProgress;
                for (int i = 0; i < territory.Boundary.Count && remaining>0; i++)
                {
                    Vector2 a=LocalPosition(territory.Boundary[i]),b=LocalPosition(territory.Boundary[(i+1)%territory.Boundary.Count]);
                    float segment=Vector2.Distance(a,b);
                    if(segment<.001f)continue;
                    CastleWall(mesh,a,Vector2.Lerp(a,b,Mathf.Clamp01(remaining/segment)),Mathf.Clamp(cell*.14f,3.5f,11f),tint);
                    remaining-=segment;
                }
            }
            foreach(var treasure in Session.Board.Treasures)
            {
                var center=LocalPosition(treasure)+new Vector2(cell/2,-cell/2);
                var gold=new Color(0.65f,0.43f,0.12f,0.95f);
                Line(mesh,center-new Vector2(cell*.12f,0),center+new Vector2(cell*.12f,0),2,gold);
                Line(mesh,center-new Vector2(0,cell*.12f),center+new Vector2(0,cell*.12f),2,gold);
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
                        Tower(mesh, LocalPosition(point), Mathf.Clamp(cell*0.19f,4,15)*Mathf.Max(0.01f,scale), PlayerColor(owner));
                    }
                }
            if (Session.Path.Count > 0)
            {
                Vector2 start = LocalPosition(Session.Path[0]);
                Ring(mesh,start,Mathf.Clamp(cell*0.3f,8,20),1.6f,PlayerColor(Session.CurrentPlayer));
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
            bool red = tint == Palette.Red;
            FillPolygon(mesh, boundary, Palette.Alpha(red ? new Color(.68f,.37f,.23f) : new Color(.47f,.55f,.27f), 0.38f));
            DrawGrass(mesh, boundary, red);
            for (int i = 0; i < boundary.Length; i++)
            {
                CastleWall(mesh, LocalPosition(boundary[i]), LocalPosition(boundary[(i + 1) % boundary.Length]), Mathf.Clamp(CellSize*.14f,3.5f,11f), tint);
                Tower(mesh, LocalPosition(boundary[i]),Mathf.Clamp(CellSize*.22f,5,15),tint);
            }
        }
        private void DrawGrass(UnityEngine.UI.VertexHelper mesh, IReadOnlyList<GridPoint> boundary, bool red)
        {
            var color = Palette.Alpha(red ? new Color(.48f,.27f,.14f) : new Color(.30f,.38f,.16f), .5f);
            for (int y=0;y<Size;y++) for (int x=0;x<Size;x++)
            {
                float gx=x+.30f+Mathf.Repeat(Mathf.Sin(x*31.7f+y*17.3f)*437.3f, .4f);
                float gy=y+.30f+Mathf.Repeat(Mathf.Sin(x*19.1f+y*27.2f)*139.7f, .4f);
                bool inside=false;
                for(int i=0,j=boundary.Count-1;i<boundary.Count;j=i++)
                {
                    var a=boundary[i];var b=boundary[j];
                    if ((a.Y>gy)!=(b.Y>gy) && gx<(b.X-a.X)*(gy-a.Y)/(b.Y-a.Y)+a.X) inside=!inside;
                }
                if (!inside) continue;
                var p=LocalPosition(new GridPoint(x,y))+new Vector2(gx-x,-(gy-y))*CellSize;
                float h=Mathf.Clamp(CellSize*.09f,1.2f,4f);
                Line(mesh,p,p+new Vector2(-h*.55f,h),.8f,color);
                Line(mesh,p,p+new Vector2(h*.1f,h*1.3f),.8f,color);
                Line(mesh,p,p+new Vector2(h*.65f,h*.8f),.8f,color);
            }
        }
        private static void Vertex(UnityEngine.UI.VertexHelper mesh, Vector2 point, Color tint)
        {
            mesh.AddVert(point, tint, Vector2.zero);
        }
        private static void Tower(UnityEngine.UI.VertexHelper mesh,Vector2 p,float radius,Color tint)
        {
            // The illustrated tower images are drawn as non-interactive children of the board.
            return;
#pragma warning disable CS0162
            float r=radius;
            Vector2 P(float x,float y)=>p+new Vector2(x*r,y*r);
            var outline=Palette.Ink;
            var stone=new Color(.74f,.64f,.46f);
            var shade=new Color(.45f,.38f,.28f);
            Circle(mesh,P(.12f,-.15f),r*.7f,Palette.Alpha(outline,.17f));
            Rect(mesh,P(0,.26f),r*1.12f,r*1.02f,outline);
            Rect(mesh,P(-.15f,.28f),r*.66f,r*.92f,stone);
            Rect(mesh,P(.34f,.28f),r*.32f,r*.92f,shade);
            Rect(mesh,P(-.04f,.06f),r*.22f,r*.52f,outline);
            Line(mesh,P(-.49f,.34f),P(-.18f,.34f),r*.05f,shade);
            Line(mesh,P(.09f,.54f),P(.49f,.54f),r*.05f,outline);
            Face(mesh,P(-.76f,.69f),P(.77f,.69f),P(0,1.48f),outline);
            Face(mesh,P(-.68f,.74f),P(.66f,.74f),P(0,1.40f),tint);
            Face(mesh,P(-.68f,.74f),P(0,.74f),P(0,1.40f),Color.Lerp(tint,stone,.27f));
            Line(mesh,P(0,1.37f),P(0,2.21f),r*.09f,outline);
            Face(mesh,P(.02f,2.19f),P(.79f,2.03f),P(.02f,1.79f),tint);
#pragma warning restore CS0162
        }
        private static void Face(UnityEngine.UI.VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Color tint)
        {
            int i=mesh.currentVertCount;
            Vertex(mesh,a,tint);Vertex(mesh,b,tint);Vertex(mesh,c,tint);
            mesh.AddTriangle(i,i+1,i+2);
        }
        private static void CastleWall(UnityEngine.UI.VertexHelper mesh,Vector2 a,Vector2 b,float width,Color tint)
        {
            // Grid intersections mark the ground at each tower. Raise the wall so
            // its lower edge meets that ground and its masonry reaches the tower body.
            Vector2 lift = new Vector2(0, width * .9f);
            a += lift;
            b += lift;
            Vector2 down=new Vector2(0,-width*.75f);
            var ink=new Color(.30f,.22f,.14f,.94f);
            var side=new Color(.61f,.52f,.37f);
            var top=new Color(.88f,.80f,.62f);
            Line(mesh,a+down,b+down,width+2,ink);
            Line(mesh,a+down,b+down,width,side);
            Line(mesh,a+down*.55f,b+down*.55f,width*.1f,Palette.Alpha(ink,.65f));
            Line(mesh,a,b,width*.57f+1.5f,ink);
            Line(mesh,a,b,width*.57f,top);
            int stones=Mathf.Clamp(Mathf.RoundToInt(Vector2.Distance(a,b)/(width*1.05f)),2,30);
            var across=new Vector2(-(b-a).y,(b-a).x).normalized*width*.27f;
            for(int i=1;i<stones;i++)
            {
                var center=Vector2.Lerp(a,b,i/(float)stones);
                Line(mesh,center-across,center+across,.8f,Palette.Alpha(ink,.8f));
                var sideCenter=Vector2.Lerp(a,b,(i+.35f)/stones)+down;
                Line(mesh,sideCenter-across*.65f,sideCenter+across*.65f,.7f,Palette.Alpha(ink,.65f));
            }
        }
        private static void Rect(UnityEngine.UI.VertexHelper mesh,Vector2 p,float width,float height,Color tint)
        {
            int i=mesh.currentVertCount;Vector2 a=new Vector2(width/2,height/2);
            Vertex(mesh,p+new Vector2(-a.x,-a.y),tint);Vertex(mesh,p+new Vector2(-a.x,a.y),tint);Vertex(mesh,p+new Vector2(a.x,a.y),tint);Vertex(mesh,p+new Vector2(a.x,-a.y),tint);
            mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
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


