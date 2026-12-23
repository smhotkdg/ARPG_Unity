// Phaser Graphics처럼 매 프레임 지우고 다시 그리는 즉시 모드 메시 (화면 픽셀 좌표, 웹과 같은 y 아래 방향).
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    public class Gfx
    {
        readonly Mesh mesh; readonly MeshRenderer mr;
        readonly List<Vector3> v = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>();
        public readonly GameObject Go;

        /// <summary>등록표 Gfx 프리팹(MeshFilter + MeshRenderer)으로 하나 만든다</summary>
        public static Gfx Make(Transform parent, string name, int order)
            => new Gfx(WorldConfig.I.Prefabs.Spawn("Gfx", parent, name).GetComponent<GfxParts>(), order);
        /// <summary>이미 있는 메시 오브젝트에 그린다 (배경 프리팹의 천막 등)</summary>
        public Gfx(GfxParts parts, int order)
        {
            Go = parts.gameObject; mr = parts.Renderer;
            if (mr.sharedMaterial == null) mr.sharedMaterial = ArtLib.SpriteMat;
            mr.sortingOrder = order;
            mesh = new Mesh(); mesh.MarkDynamic(); parts.Filter.mesh = mesh;
        }
        public int Order { set => mr.sortingOrder = value; }
        /// <summary>u0.21.0 흰 텍스처를 물린다: 기본 스프라이트 재질은 _MainTex가 비면 색이 어둡게 나왔다 (빛기둥처럼 원래 색이 보여야 하는 것만)</summary>
        public Gfx White()
        {
            var mpb = new MaterialPropertyBlock(); mr.GetPropertyBlock(mpb); mpb.SetTexture("_MainTex", Texture2D.whiteTexture); mr.SetPropertyBlock(mpb);
            return this;
        }
        public void Clear() { v.Clear(); c.Clear(); t.Clear(); }
        public void Apply()
        {
            mesh.Clear();
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(t, 0);
            var uv = new Vector2[v.Count]; mesh.uv = uv;
        }
        int P(double x, double y, Color col) { v.Add(Coords.Screen(x, y)); c.Add(col); return v.Count - 1; }
        void Tri(int a, int b, int d) { t.Add(a); t.Add(b); t.Add(d); t.Add(a); t.Add(d); t.Add(b); }

        public void FillPoly(IList<Vector2> pts, uint color, double alpha)
        {
            if (pts.Count < 3) return;
            var col = Coords.Col(color, (float)alpha); int b = v.Count;
            foreach (var p in pts) P(p.x, p.y, col);
            for (int i = 1; i + 1 < pts.Count; i++) Tri(b, b + i, b + i + 1);
        }
        public void FillEllipse(double cx, double cy, double w, double h, uint color, double alpha, int seg = 28)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i < seg; i++) { var a = i * Mathf.PI * 2 / seg; pts.Add(new Vector2((float)(cx + Mathf.Cos(a) * w / 2), (float)(cy + Mathf.Sin(a) * h / 2))); }
            FillPoly(pts, color, alpha);
        }
        public void FillCircle(double cx, double cy, double r, uint color, double alpha) => FillEllipse(cx, cy, r * 2, r * 2, color, alpha, r > 8 ? 28 : 12);
        public void FillTriangle(double x1, double y1, double x2, double y2, double x3, double y3, uint color, double alpha)
            => FillPoly(new[] { new Vector2((float)x1, (float)y1), new Vector2((float)x2, (float)y2), new Vector2((float)x3, (float)y3) }, color, alpha);
        public void Line(double x1, double y1, double x2, double y2, double width, uint color, double alpha)
        {
            double dx = x2 - x1, dy = y2 - y1; var len = System.Math.Sqrt(dx * dx + dy * dy); if (len < 1e-6) return;
            double nx = -dy / len * width / 2, ny = dx / len * width / 2;
            var col = Coords.Col(color, (float)alpha); int b = v.Count;
            P(x1 + nx, y1 + ny, col); P(x2 + nx, y2 + ny, col); P(x2 - nx, y2 - ny, col); P(x1 - nx, y1 - ny, col);
            Tri(b, b + 1, b + 2); Tri(b, b + 2, b + 3);
        }
        public void StrokePoly(IList<Vector2> pts, bool closed, double width, uint color, double alpha)
        {
            for (int i = 0; i + 1 < pts.Count; i++) Line(pts[i].x, pts[i].y, pts[i + 1].x, pts[i + 1].y, width, color, alpha);
            if (closed && pts.Count > 2) Line(pts[pts.Count - 1].x, pts[pts.Count - 1].y, pts[0].x, pts[0].y, width, color, alpha);
        }
        /// <summary>a0→a1 (라디안, 화면 기준 시계 방향 = Phaser arc)</summary>
        public void StrokeArc(double cx, double cy, double r, double a0, double a1, double width, uint color, double alpha)
        {
            int seg = System.Math.Max(4, (int)(System.Math.Abs(a1 - a0) / (System.Math.PI * 2) * 36));
            var pts = new List<Vector2>();
            for (int i = 0; i <= seg; i++) { var a = a0 + (a1 - a0) * i / seg; pts.Add(new Vector2((float)(cx + System.Math.Cos(a) * r), (float)(cy + System.Math.Sin(a) * r))); }
            StrokePoly(pts, false, width, color, alpha);
        }
        public void StrokeCircle(double cx, double cy, double r, double width, uint color, double alpha) => StrokeArc(cx, cy, r, 0, System.Math.PI * 2, width, color, alpha);
        public void Destroy() { if (Go) Object.Destroy(Go); }
    }
}
