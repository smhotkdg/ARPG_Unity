// 작은 2D 래스터라이저 — 웹(Phaser Graphics → generateTexture)으로 코드로 그리던 플레이스홀더 그림을 같은 명령으로 그린다.
// 엔진 비의존(RGBA 바이트). Runtime은 Texture2D로, 헤드리스 도구는 PNG로 쓴다.
// 가장자리는 4×4 표본으로 덮인 비율을 구해 알파로 섞는다(캔버스 안티에일리어싱과 비슷하게).
using System;
using System.Collections.Generic;

namespace Game.Art
{
    public struct Rgba
    {
        public float R, G, B, A;
        public Rgba(float r, float g, float b, float a) { R = r; G = g; B = b; A = a; }
        public static Rgba FromHex(uint c, double a = 1) => new Rgba(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f, (float)a);
    }

    public static class ColorUtil
    {
        public static uint Hex(string h)
        {
            if (string.IsNullOrEmpty(h)) return 0xffffff;
            var s = h.TrimStart('#');
            if (s.Length == 3) s = string.Concat(s[0], s[0], s[1], s[1], s[2], s[2]);
            return Convert.ToUInt32(s, 16) & 0xffffff;
        }
        static void ToHsv(uint c, out double h, out double s, out double v)
        {
            double r = ((c >> 16) & 255) / 255.0, g = ((c >> 8) & 255) / 255.0, b = (c & 255) / 255.0;
            double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
            v = max; s = max == 0 ? 0 : d / max; h = 0;
            if (d == 0) return;
            if (max == r) h = (g - b) / d + (g < b ? 6 : 0); else if (max == g) h = (b - r) / d + 2; else h = (r - g) / d + 4;
            h /= 6;
        }
        /// <summary>Phaser HSVToRGB (v는 0~1로 자른다)</summary>
        static uint FromHsv(double h, double s, double v)
        {
            v = Math.Max(0, Math.Min(1, v));
            var i = (int)Math.Floor(h * 6); var f = h * 6 - i;
            double p = v * (1 - s), q = v * (1 - f * s), t = v * (1 - (1 - f) * s), r, g, b;
            switch (((i % 6) + 6) % 6) { case 0: r = v; g = t; b = p; break; case 1: r = q; g = v; b = p; break; case 2: r = p; g = v; b = t; break; case 3: r = p; g = q; b = v; break; case 4: r = t; g = p; b = v; break; default: r = v; g = p; b = q; break; }
            uint R(double x) => (uint)Math.Max(0, Math.Min(255, Math.Floor(x * 255)));
            return (R(r) << 16) | (R(g) << 8) | R(b);
        }
        /// <summary>Phaser Color.darken(amount): HSV v −amount/100</summary>
        public static uint Darken(uint c, double amount) { ToHsv(c, out var h, out var s, out var v); return FromHsv(h, s, v - amount / 100); }
        /// <summary>Phaser Color.lighten(amount): HSV v +amount/100</summary>
        public static uint Lighten(uint c, double amount) { ToHsv(c, out var h, out var s, out var v); return FromHsv(h, s, v + amount / 100); }
    }

    /// <summary>Phaser Graphics 와 같은 이름의 그리기 명령</summary>
    public class Canvas
    {
        public readonly int W, H;
        /// <summary>RGBA, 위쪽 행부터 (PNG 순서)</summary>
        public readonly float[] Px;
        Rgba fill = new Rgba(1, 1, 1, 1);
        Rgba line = new Rgba(1, 1, 1, 1);
        double lineW = 1;
        const int SS = 4;

        public Canvas(int w, int h) { W = w; H = h; Px = new float[w * h * 4]; }

        public Canvas FillStyle(uint c, double a = 1) { fill = Rgba.FromHex(c, a); return this; }
        public Canvas LineStyle(double w, uint c, double a = 1) { lineW = w; line = Rgba.FromHex(c, a); return this; }

        void Blend(int x, int y, Rgba c, float cover)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || cover <= 0) return;
            var i = (y * W + x) * 4;
            var sa = c.A * cover; if (sa <= 0) return;
            var da = Px[i + 3];
            var oa = sa + da * (1 - sa);
            if (oa <= 0) return;
            Px[i] = (c.R * sa + Px[i] * da * (1 - sa)) / oa;
            Px[i + 1] = (c.G * sa + Px[i + 1] * da * (1 - sa)) / oa;
            Px[i + 2] = (c.B * sa + Px[i + 2] * da * (1 - sa)) / oa;
            Px[i + 3] = oa;
        }

        /// <summary>inside(x,y) 를 만족하는 표본 비율로 칠한다 (bbox 안에서)</summary>
        void Cover(double x0, double y0, double x1, double y1, Func<double, double, bool> inside, Rgba c)
        {
            int ix0 = Math.Max(0, (int)Math.Floor(x0)), iy0 = Math.Max(0, (int)Math.Floor(y0));
            int ix1 = Math.Min(W - 1, (int)Math.Ceiling(x1)), iy1 = Math.Min(H - 1, (int)Math.Ceiling(y1));
            for (int y = iy0; y <= iy1; y++)
                for (int x = ix0; x <= ix1; x++)
                {
                    int n = 0;
                    for (int sy = 0; sy < SS; sy++) for (int sx = 0; sx < SS; sx++)
                            if (inside(x + (sx + 0.5) / SS, y + (sy + 0.5) / SS)) n++;
                    if (n > 0) Blend(x, y, c, n / (float)(SS * SS));
                }
        }

        /// <summary>Ctx2D용: inside 표본 비율 × 점마다의 색(그라데이션)</summary>
        public void Shade(double x0, double y0, double x1, double y1, Func<double, double, bool> inside, Func<double, double, Rgba> color)
        {
            int ix0 = Math.Max(0, (int)Math.Floor(x0)), iy0 = Math.Max(0, (int)Math.Floor(y0));
            int ix1 = Math.Min(W - 1, (int)Math.Ceiling(x1)), iy1 = Math.Min(H - 1, (int)Math.Ceiling(y1));
            for (int y = iy0; y <= iy1; y++)
                for (int x = ix0; x <= ix1; x++)
                {
                    int n = 0;
                    for (int sy = 0; sy < SS; sy++) for (int sx = 0; sx < SS; sx++)
                            if (inside(x + (sx + 0.5) / SS, y + (sy + 0.5) / SS)) n++;
                    if (n > 0) Blend(x, y, color(x + 0.5, y + 0.5), n / (float)(SS * SS));
                }
        }

        // ---------------- 채우기 ----------------
        public void FillRect(double x, double y, double w, double h) => Cover(x, y, x + w, y + h, (px, py) => px >= x && px < x + w && py >= y && py < y + h, fill);
        public void FillCircle(double cx, double cy, double r) => Cover(cx - r, cy - r, cx + r, cy + r, (px, py) => (px - cx) * (px - cx) + (py - cy) * (py - cy) <= r * r, fill);
        /// <summary>Phaser fillEllipse(x, y, width, height)</summary>
        public void FillEllipse(double cx, double cy, double w, double h)
        {
            double a = w / 2, b = h / 2; if (a <= 0 || b <= 0) return;
            Cover(cx - a, cy - b, cx + a, cy + b, (px, py) => { var dx = (px - cx) / a; var dy = (py - cy) / b; return dx * dx + dy * dy <= 1; }, fill);
        }
        public void FillPoly(IList<double> pts) => Poly(pts, fill);
        public void FillPoints(params double[] pts) => Poly(pts, fill);
        public void FillTriangle(double x0, double y0, double x1, double y1, double x2, double y2) => Poly(new[] { x0, y0, x1, y1, x2, y2 }, fill);
        public void Diamond(double cx, double cy, double w, double h) => Poly(new[] { cx, cy - h / 2, cx + w / 2, cy, cx, cy + h / 2, cx - w / 2, cy }, fill);
        void Poly(IList<double> p, Rgba c)
        {
            int n = p.Count / 2; if (n < 3) return;
            double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
            for (int i = 0; i < n; i++) { minX = Math.Min(minX, p[i * 2]); maxX = Math.Max(maxX, p[i * 2]); minY = Math.Min(minY, p[i * 2 + 1]); maxY = Math.Max(maxY, p[i * 2 + 1]); }
            Cover(minX, minY, maxX, maxY, (x, y) =>
            {
                bool ins = false;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    double xi = p[i * 2], yi = p[i * 2 + 1], xj = p[j * 2], yj = p[j * 2 + 1];
                    if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) ins = !ins;
                }
                return ins;
            }, c);
        }
        /// <summary>Phaser fillRoundedRect (반지름 하나 또는 모서리별)</summary>
        public void FillRoundedRect(double x, double y, double w, double h, double r) => FillRoundedRect(x, y, w, h, r, r, r, r);
        public void FillRoundedRect(double x, double y, double w, double h, double tl, double tr, double bl, double br)
        {
            var mr = Math.Min(w, h) / 2; tl = Math.Min(tl, mr); tr = Math.Min(tr, mr); bl = Math.Min(bl, mr); br = Math.Min(br, mr);
            Cover(x, y, x + w, y + h, (px, py) =>
            {
                if (px < x || px > x + w || py < y || py > y + h) return false;
                bool Corner(double cx, double cy, double r) => (px - cx) * (px - cx) + (py - cy) * (py - cy) <= r * r;
                if (px < x + tl && py < y + tl) return Corner(x + tl, y + tl, tl);
                if (px > x + w - tr && py < y + tr) return Corner(x + w - tr, y + tr, tr);
                if (px < x + bl && py > y + h - bl) return Corner(x + bl, y + h - bl, bl);
                if (px > x + w - br && py > y + h - br) return Corner(x + w - br, y + h - br, br);
                return true;
            }, fill);
        }

        // ---------------- 선 ----------------
        static double SegDist(double px, double py, double x0, double y0, double x1, double y1)
        {
            double dx = x1 - x0, dy = y1 - y0; var l2 = dx * dx + dy * dy;
            var t = l2 == 0 ? 0 : Math.Max(0, Math.Min(1, ((px - x0) * dx + (py - y0) * dy) / l2));
            double qx = x0 + t * dx - px, qy = y0 + t * dy - py;
            return Math.Sqrt(qx * qx + qy * qy);
        }
        public void LineBetween(double x0, double y0, double x1, double y1)
        {
            var hw = lineW / 2;
            Cover(Math.Min(x0, x1) - hw, Math.Min(y0, y1) - hw, Math.Max(x0, x1) + hw, Math.Max(y0, y1) + hw, (px, py) => SegDist(px, py, x0, y0, x1, y1) <= hw, line);
        }
        readonly List<double> path = new List<double>();
        public void BeginPath() => path.Clear();
        public void MoveTo(double x, double y) { path.Clear(); path.Add(x); path.Add(y); }
        public void LineTo(double x, double y) { path.Add(x); path.Add(y); }
        /// <summary>열린 경로 그리기 (모서리는 둥글게 겹친다)</summary>
        public void StrokePath()
        {
            if (path.Count < 4) return;
            var pts = path.ToArray(); var hw = lineW / 2;
            double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
            for (int i = 0; i < pts.Length; i += 2) { minX = Math.Min(minX, pts[i]); maxX = Math.Max(maxX, pts[i]); minY = Math.Min(minY, pts[i + 1]); maxY = Math.Max(maxY, pts[i + 1]); }
            Cover(minX - hw, minY - hw, maxX + hw, maxY + hw, (px, py) =>
            {
                for (int i = 0; i + 3 < pts.Length; i += 2) if (SegDist(px, py, pts[i], pts[i + 1], pts[i + 2], pts[i + 3]) <= hw) return true;
                return false;
            }, line);
            path.Clear();
        }
        /// <summary>Phaser strokeEllipse(x, y, width, height)</summary>
        public void StrokeEllipse(double cx, double cy, double w, double h)
        {
            double a = w / 2, b = h / 2, hw = lineW / 2;
            Cover(cx - a - hw, cy - b - hw, cx + a + hw, cy + b + hw, (px, py) =>
            {
                double dx = px - cx, dy = py - cy;
                double ao = a + hw, bo = b + hw, ai = Math.Max(0.01, a - hw), bi = Math.Max(0.01, b - hw);
                var outer = dx * dx / (ao * ao) + dy * dy / (bo * bo) <= 1;
                var inner = a - hw > 0 && b - hw > 0 && dx * dx / (ai * ai) + dy * dy / (bi * bi) < 1;
                return outer && !inner;
            }, line);
        }
        public void StrokeCircle(double cx, double cy, double r) => StrokeEllipse(cx, cy, r * 2, r * 2);
        /// <summary>원호 (각도 a0→a1, 라디안, 시계 방향 = 화면 y 아래쪽이 +)</summary>
        public void StrokeArc(double cx, double cy, double r, double a0, double a1)
        {
            var hw = lineW / 2;
            Cover(cx - r - hw, cy - r - hw, cx + r + hw, cy + r + hw, (px, py) =>
            {
                double dx = px - cx, dy = py - cy; var d = Math.Sqrt(dx * dx + dy * dy);
                if (Math.Abs(d - r) > hw) return false;
                var ang = Math.Atan2(dy, dx);
                while (ang < a0) ang += Math.PI * 2;
                while (ang > a0 + Math.PI * 2) ang -= Math.PI * 2;
                return ang <= a1;
            }, line);
        }

        /// <summary>다른 캔버스를 (x,y)=왼쪽 위에 알파 합성 (정수 픽셀, 배율 1)</summary>
        public void Blit(Canvas src, int x, int y, float alpha = 1)
        {
            for (int sy = 0; sy < src.H; sy++)
                for (int sx = 0; sx < src.W; sx++)
                {
                    var i = (sy * src.W + sx) * 4; var a = src.Px[i + 3] * alpha;
                    if (a <= 0) continue;
                    Blend(x + sx, y + sy, new Rgba(src.Px[i], src.Px[i + 1], src.Px[i + 2], 1), a);
                }
        }
        public void Clear(uint c) { var k = Rgba.FromHex(c); for (int i = 0; i < W * H; i++) { Px[i * 4] = k.R; Px[i * 4 + 1] = k.G; Px[i * 4 + 2] = k.B; Px[i * 4 + 3] = 1; } }

        /// <summary>8비트 RGBA (위쪽 행부터)</summary>
        public byte[] ToBytes(bool flipY = false)
        {
            var o = new byte[W * H * 4];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var si = (y * W + x) * 4; var dy = flipY ? H - 1 - y : y; var di = (dy * W + x) * 4;
                    for (int k = 0; k < 4; k++) o[di + k] = (byte)Math.Max(0, Math.Min(255, Math.Round(Px[si + k] * 255)));
                }
            return o;
        }
    }
}
