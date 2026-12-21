// 상자 그림: 바탕색(Graphic.color) + 네 변 테두리(색·두께) + 둥근 모서리. CSS background-color · border · border-radius를 한 컴포넌트로.
// 그림(9-slice)이 필요하면 같은 오브젝트에 Image를 쓰거나 자식 Image를 얹는다 — 이 컴포넌트는 색 상자만.
// u0.19.2 종이 UI: Wobble(손그림처럼 흔들리는 잉크 테) · Shadow(아래로 떨어진 옅은 회색 그림자) · Hatch(비활성 회색 빗금).
// 값은 프리팹에 있고(Tools/UI/Apply Paper Look이 한 번 넣었다), 호버 때 테 굵기는 UiHoverLook이 BorderBoost로 올린다.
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
        [Tooltip("u0.19.2 잉크 테 흔들림 (캔버스 단위, 0 = 곧은 테)")] public float Wobble;
        [Tooltip("u0.19.2 아래로 떨어진 그림자 (캔버스 단위, 0 = 없음). 색 = 스타일 규칙 회색2")] public float Shadow;
        [Tooltip("u0.19.2 회색 빗금 (비활성 버튼·재사용 대기)")] public bool Hatch;
        [Tooltip("빗금 덮는 비율 (위에서부터, 1 = 전부) — 재사용 대기가 걷히는 연출")] [Range(0, 1)] public float HatchFill = 1;
        float boost;
        /// <summary>호버 때 테를 굵게 (UiHoverLook)</summary>
        public float BorderBoost { get => boost; set { if (Mathf.Approximately(boost, value)) return; boost = value; SetVerticesDirty(); } }
        public void SetHatch(bool on, float fill = 1)
        {
            fill = Mathf.Clamp01(fill);
            if (Hatch == on && Mathf.Abs(HatchFill - fill) < 0.004f) return;
            Hatch = on; HatchFill = fill; SetVerticesDirty();
        }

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
            if (!hasBg && !hasBorder && !Hatch) return;
            var rad = Mathf.Min(Radius, Mathf.Min(r.width, r.height) / 2);
            if (Shadow > 0 && (hasBg || hasBorder))
            {
                var sc = new Color32(0xB9, 0xB4, 0xAA, (byte)(150 * color.a));
                var sr = new Rect(r.x, r.y - Shadow, r.width, r.height);
                if (rad <= 0.5f) Quad(vh, sr.xMin, sr.yMin, sr.xMax, sr.yMax, sc); else Fan(vh, sr, Rounded(sr, rad), sc);
            }
            if (Wobble > 0 && hasBorder)
            {
                if (hasBg) { if (rad <= 0.5f) Quad(vh, r.xMin, r.yMin, r.xMax, r.yMax, bg); else Fan(vh, r, Rounded(r, rad), bg); }
                InkBorder(vh, r, rad, bc);
                if (Hatch) Hatches(vh, r);
                return;
            }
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
                if (Hatch) Hatches(vh, r);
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
            if (Hatch) Hatches(vh, r);
        }
        static void Fan(VertexHelper vh, Rect r, List<Vector3> outer, Color32 c)
        {
            var c0 = vh.currentVertCount;
            vh.AddVert(r.center, c, Vector2.zero);
            foreach (var p in outer) vh.AddVert(p, c, Vector2.zero);
            for (int i = 0; i < outer.Count; i++) vh.AddTriangle(c0, c0 + 1 + i, c0 + 1 + (i + 1) % outer.Count);
        }
        /// <summary>손그림 잉크 테: 둘레를 짧게 나눠 점마다 바깥쪽으로 조금씩 흔들고 굵기도 ±20% 흔든다 (같은 크기면 같은 모양)</summary>
        void InkBorder(VertexHelper vh, Rect r, float rad, Color32 bc)
        {
            // 변마다 두께를 따른다 (위·오른쪽·아래·왼쪽). 두께 0인 변은 그리지 않는다 — 밑줄만인 행(Kv 0,0,2,0)이 상자가 되던 것 (플레이 점검)
            var outer = rad <= 0.5f ? Perimeter(r) : Rounded(r, rad);
            var seed = (int)(r.width * 7 + r.height * 13);
            var c0 = vh.currentVertCount; var n = outer.Count; var cen = r.center;
            Vector2 Nrm(Vector2 p) => rad <= 0.5f ? EdgeNormal(r, p) : (p - cen).normalized;   // 바깥 방향 = 가까운 변의 법선 (사각형) 또는 중심에서 바깥 (둥근)
            for (int i = 0; i < n; i++)
            {
                var p = (Vector2)outer[i]; var nrm = Nrm(p);
                var sw = SideWidth(nrm);
                var j = (Noise(seed + i * 31) - 0.5f) * 2 * Wobble;
                var w = sw > 0 ? (sw + boost) * (0.8f + 0.4f * Noise(seed + i * 17 + 5)) : 0;
                var o = p + nrm * j;
                vh.AddVert(o, bc, Vector2.zero); vh.AddVert(o - nrm * w, bc, Vector2.zero);
            }
            for (int i = 0; i < n; i++)
            {
                var q = (Vector2)(outer[i] + outer[(i + 1) % n]) * 0.5f;
                if (SideWidth(Nrm(q)) <= 0) continue;
                int a = c0 + i * 2, b = c0 + ((i + 1) % n) * 2; vh.AddTriangle(a, b, a + 1); vh.AddTriangle(a + 1, b, b + 1);
            }
        }
        /// <summary>바깥 방향이 닿는 변들의 두께 중 가장 큰 값 (모서리는 두 변)</summary>
        float SideWidth(Vector2 nrm)
        {
            float w = 0;
            if (nrm.y > 0.38f) w = Mathf.Max(w, Border.x);
            if (nrm.x > 0.38f) w = Mathf.Max(w, Border.y);
            if (nrm.y < -0.38f) w = Mathf.Max(w, Border.z);
            if (nrm.x < -0.38f) w = Mathf.Max(w, Border.w);
            return w;
        }
        static Vector2 EdgeNormal(Rect r, Vector3 p)
        {
            float dt = Mathf.Abs(r.yMax - p.y), db = Mathf.Abs(p.y - r.yMin), dl = Mathf.Abs(p.x - r.xMin), dr = Mathf.Abs(r.xMax - p.x);
            var m = Mathf.Min(Mathf.Min(dt, db), Mathf.Min(dl, dr));
            var v = Vector2.zero;
            if (Mathf.Approximately(dt, m)) v.y += 1; if (Mathf.Approximately(db, m)) v.y -= 1;
            if (Mathf.Approximately(dl, m)) v.x -= 1; if (Mathf.Approximately(dr, m)) v.x += 1;
            return v.sqrMagnitude > 1.5f ? v * 0.7071f : v;
        }
        /// <summary>사각형 둘레 점 (오른쪽 위에서 시계 반대 방향, 18 단위마다)</summary>
        static List<Vector3> Perimeter(Rect r)
        {
            var pts = new List<Vector3>(32);
            void Edge(Vector2 a, Vector2 b) { var n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 18f)); for (int i = 0; i < n; i++) pts.Add(Vector2.Lerp(a, b, i / (float)n)); }
            Vector2 tr = new Vector2(r.xMax, r.yMax), tl = new Vector2(r.xMin, r.yMax), bl = new Vector2(r.xMin, r.yMin), br = new Vector2(r.xMax, r.yMin);
            Edge(tr, tl); Edge(tl, bl); Edge(bl, br); Edge(br, tr);
            return pts;
        }
        static float Noise(int k) { unchecked { uint h = (uint)k * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return (h & 0xffff) / 65535f; } }
        /// <summary>회색 빗금 (45°, 간격 9, 굵기 1.4). HatchFill = 위에서부터 덮는 비율</summary>
        void Hatches(VertexHelper vh, Rect r)
        {
            if (HatchFill <= 0) return;
            var hc = new Color32(0x6E, 0x6A, 0x63, 150);
            var y0 = r.yMax - r.height * HatchFill; var cr = new Rect(r.xMin, y0, r.width, r.yMax - y0);
            const float gap = 9, hw = 0.7f;
            for (float c = cr.xMin - cr.height; c < cr.xMax; c += gap)
            {
                // 선 x = c + (y - yMin), 사각형 안 구간
                float ya = Mathf.Max(cr.yMin, cr.yMin + (cr.xMin - c)), yb = Mathf.Min(cr.yMax, cr.yMin + (cr.xMax - c));
                if (yb - ya < 0.5f) continue;
                Vector2 a = new Vector2(c + (ya - cr.yMin), ya), b = new Vector2(c + (yb - cr.yMin), yb);
                var i = vh.currentVertCount; var off = new Vector2(hw, -hw);
                vh.AddVert(a - off, hc, Vector2.zero); vh.AddVert(a + off, hc, Vector2.zero); vh.AddVert(b + off, hc, Vector2.zero); vh.AddVert(b - off, hc, Vector2.zero);
                vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i + 2, i + 3, i);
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
