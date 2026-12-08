// 상자 그림: 바탕색(Graphic.color) + 네 변 테두리(색·두께) + 둥근 모서리. CSS background-color · border · border-radius를 한 컴포넌트로.
// 그림(9-slice)이 필요하면 같은 오브젝트에 Image를 쓰거나 자식 Image를 얹는다 — 이 컴포넌트는 색 상자만.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    [AddComponentMenu("UI/Game/Ui Box"), RequireComponent(typeof(CanvasRenderer))]
    public class UiBox : MaskableGraphic
    {
        [Tooltip("테두리 색")] public Color BorderColor = new Color(0, 0, 0, 0);
        [Tooltip("테두리 두께 (위, 오른쪽, 아래, 왼쪽) — 캔버스 단위")] public Vector4 Border;
        [Tooltip("모서리 반지름 — 캔버스 단위 (짧은 변의 절반 이상이면 원)")] public float Radius;

        public void Set(Color bg, Color border, Vector4 widths, float radius)
        {
            if (color == bg && BorderColor == border && Border == widths && Mathf.Approximately(Radius, radius)) return;
            color = bg; BorderColor = border; Border = widths; Radius = radius;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            var bg = (Color32)color; var bc = (Color32)BorderColor;
            bool hasBg = bg.a > 0, hasBorder = bc.a > 0 && (Border.x > 0 || Border.y > 0 || Border.z > 0 || Border.w > 0);
            if (!hasBg && !hasBorder) return;
            var rad = Mathf.Min(Radius, Mathf.Min(r.width, r.height) / 2);
            if (rad <= 0.5f)
            {
                if (hasBg) Quad(vh, r.xMin, r.yMin, r.xMax, r.yMax, bg);
                if (hasBorder)
                {
                    float t = Border.x, ri = Border.y, b = Border.z, l = Border.w;
                    if (t > 0) Quad(vh, r.xMin, r.yMax - t, r.xMax, r.yMax, bc);
                    if (b > 0) Quad(vh, r.xMin, r.yMin, r.xMax, r.yMin + b, bc);
                    if (l > 0) Quad(vh, r.xMin, r.yMin + b, r.xMin + l, r.yMax - t, bc);
                    if (ri > 0) Quad(vh, r.xMax - ri, r.yMin + b, r.xMax, r.yMax - t, bc);
                }
                return;
            }
            var outer = Rounded(r, rad);
            if (hasBg)
            {
                var c0 = vh.currentVertCount;
                vh.AddVert(r.center, bg, Vector2.zero);
                foreach (var p in outer) vh.AddVert(p, bg, Vector2.zero);
                for (int i = 0; i < outer.Count; i++) vh.AddTriangle(c0, c0 + 1 + i, c0 + 1 + (i + 1) % outer.Count);
            }
            if (hasBorder)
            {
                var bw = Mathf.Max(Border.x, Border.y, Border.z, Border.w);
                var ir = new Rect(r.xMin + bw, r.yMin + bw, r.width - bw * 2, r.height - bw * 2);
                var inner = Rounded(ir, Mathf.Max(0, rad - bw));
                var c0 = vh.currentVertCount;
                for (int i = 0; i < outer.Count; i++) { vh.AddVert(outer[i], bc, Vector2.zero); vh.AddVert(inner[i], bc, Vector2.zero); }
                for (int i = 0; i < outer.Count; i++)
                {
                    int a = c0 + i * 2, b = c0 + ((i + 1) % outer.Count) * 2;
                    vh.AddTriangle(a, b, a + 1); vh.AddTriangle(a + 1, b, b + 1);
                }
            }
        }
        static void Quad(VertexHelper vh, float x0, float y0, float x1, float y1, Color32 c)
        {
            var i = vh.currentVertCount;
            vh.AddVert(new Vector3(x0, y0), c, Vector2.zero); vh.AddVert(new Vector3(x0, y1), c, Vector2.zero);
            vh.AddVert(new Vector3(x1, y1), c, Vector2.zero); vh.AddVert(new Vector3(x1, y0), c, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i + 2, i + 3, i);
        }
        const int SEG = 8;
        static List<Vector3> Rounded(Rect r, float rad)
        {
            var pts = new List<Vector3>(SEG * 4 + 4);
            var cs = new[] { new Vector2(r.xMax - rad, r.yMax - rad), new Vector2(r.xMin + rad, r.yMax - rad), new Vector2(r.xMin + rad, r.yMin + rad), new Vector2(r.xMax - rad, r.yMin + rad) };
            for (int k = 0; k < 4; k++)
                for (int s = 0; s <= SEG; s++)
                {
                    var a = (k * 90 + s * 90f / SEG) * Mathf.Deg2Rad;
                    pts.Add(cs[k] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad);
                }
            return pts;
        }
    }

    /// <summary>재사용 대기 부채꼴 — Image(Filled · Radial360 · 위에서 시계 방향)의 fillAmount만 바꾼다</summary>
    public static class Cooldown
    {
        /// <summary>남은 비율 frac (1 = 막 썼음). 웹: conic(rgba(0,0,0,.72) r*360deg, transparent 0)</summary>
        public static void Set(Image img, float frac) { if (img == null) return; frac = Mathf.Clamp01(frac); if (Mathf.Abs(img.fillAmount - frac) > 0.002f) img.fillAmount = frac; }
    }
}
