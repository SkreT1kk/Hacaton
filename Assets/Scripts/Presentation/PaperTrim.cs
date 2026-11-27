using UnityEngine;

namespace Hacaton.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PaperTrim : UnityEngine.UI.MaskableGraphic
    {
        public bool Underline;
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear(); var r = rectTransform.rect;
            if (Underline)
            {
                for (int i = 0; i < 16; i++)
                {
                    float x = Mathf.Lerp(r.xMin, r.xMax, i / 16f), end = Mathf.Lerp(r.xMin, r.xMax, (i + 1) / 16f);
                    Stroke(mesh, new Vector2(x, r.center.y + Mathf.Sin(i * 0.7f) * 1.8f), new Vector2(end, r.center.y + Mathf.Sin((i+1) * 0.7f) * 1.8f), Mathf.Sin((i+1) / 17f * Mathf.PI) * 3 + 1, Palette.Alpha(Palette.Red, 0.75f));
                }
                return;
            }
            var border = Palette.Alpha(Palette.Muted, 0.27f);
            Stroke(mesh, new Vector2(r.xMin + 2,r.yMin+1),new Vector2(r.xMax-2,r.yMin+2),1,border);
            Stroke(mesh, new Vector2(r.xMax-1,r.yMin+2),new Vector2(r.xMax-2,r.yMax-1),1,border);
            Stroke(mesh, new Vector2(r.xMin+2,r.yMax-2),new Vector2(r.xMax-2,r.yMax-1),1,border);
            for (int i = 0; i < 10; i++)
            {
                Vector2 center = new Vector2(r.xMin, Mathf.Lerp(r.yMin+34,r.yMax-34,i/9f));
                // A dark punched hole and an open metal loop crossing the sheet's
                // edge read as a binding, rather than an oval printed on the page.
                for (int j = 0; j < 6; j++)
                {
                    float y = j - 2.5f;
                    Stroke(mesh, center + new Vector2(8,y), center + new Vector2(13,y), 1.6f, Palette.Alpha(Palette.Ink,0.3f));
                }
                var wire = new[] { new Vector2(11,-2.8f),new Vector2(-5,-2.8f),new Vector2(-8,-1),new Vector2(-8,1),new Vector2(-5,2.8f),new Vector2(11,2.8f) };
                for(int j=1;j<wire.Length;j++)
                {
                    Stroke(mesh,center+wire[j-1]+Vector2.down*1.5f,center+wire[j]+Vector2.down*1.5f,4,Palette.Alpha(Palette.Ink,0.14f));
                    Stroke(mesh,center+wire[j-1],center+wire[j],3.2f,Palette.Ink);
                    Stroke(mesh,center+wire[j-1]+Vector2.up*0.65f,center+wire[j]+Vector2.up*0.65f,0.8f,Palette.Alpha(Palette.Soft,0.8f));
                }
            }
        }
        private static void Stroke(UnityEngine.UI.VertexHelper mesh, Vector2 a, Vector2 b, float width, Color color)
        {
            var n = new Vector2(-(b-a).y,(b-a).x).normalized * width/2;
            int start=mesh.currentVertCount;
            mesh.AddVert(a-n,color,Vector2.zero); mesh.AddVert(a+n,color,Vector2.zero);
            mesh.AddVert(b+n,color,Vector2.zero); mesh.AddVert(b-n,color,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2); mesh.AddTriangle(start,start+2,start+3);
        }
    }
}
