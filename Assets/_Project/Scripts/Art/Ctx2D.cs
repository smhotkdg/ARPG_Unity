// HTML CanvasRenderingContext2D의 일부를 Canvas 위에 흉내 낸다 (web view/icons.ts 이식용).
// 경로(moveTo·lineTo·quadraticCurveTo·arc·ellipse·rect·roundRect) → 다각형으로 펴서 nonzero 채우기 / 거리 기반 선.
// 글자(fillText)는 그리지 않고 Texts에 모은다 (Runtime이 글꼴로 겹쳐 그린다).
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Game.Art
{
    public class Paint
    {
        public Rgba Solid; public Func<double, double, Rgba> Fn;
        public Rgba At(double x, double y) => Fn != null ? Fn(x, y) : Solid;
    }
    public class Gradient
    {
        readonly List<(double t, Rgba c)> stops = new List<(double, Rgba)>();
        readonly Func<double, double, double> tOf;
        Gradient(Func<double, double, double> f) { tOf = f; }
        public static Gradient Linear(double x0, double y0, double x1, double y1)
        {
            double dx = x1 - x0, dy = y1 - y0, l2 = dx * dx + dy * dy;
            return new Gradient((x, y) => l2 == 0 ? 0 : ((x - x0) * dx + (y - y0) * dy) / l2);
        }
        /// <summary>원뿔 그라데이션 근사: 끝 원 중심에서의 거리 (r0~r1)</summary>
        public static Gradient Radial(double x0, double y0, double r0, double x1, double y1, double r1)
            => new Gradient((x, y) =>
            {
                // 시작 원 중심 → 끝 원 중심으로 옮겨 가는 원뿔을 거리 비율로 근사
                var d1 = Math.Sqrt((x - x1) * (x - x1) + (y - y1) * (y - y1));
                return r1 == r0 ? 0 : (d1 - r0) / (r1 - r0);
            });
        public Gradient AddColorStop(double t, string css) { stops.Add((t, Ctx2D.ParseCss(css))); return this; }
        public Rgba At(double x, double y)
        {
            var t = Math.Max(0, Math.Min(1, tOf(x, y)));
            if (stops.Count == 0) return new Rgba(0, 0, 0, 0);
            if (t <= stops[0].t) return stops[0].c;
            for (int i = 1; i < stops.Count; i++)
                if (t <= stops[i].t)
                {
                    var a = stops[i - 1]; var b = stops[i]; var k = (float)((t - a.t) / Math.Max(1e-9, b.t - a.t));
                    return new Rgba(a.c.R + (b.c.R - a.c.R) * k, a.c.G + (b.c.G - a.c.G) * k, a.c.B + (b.c.B - a.c.B) * k, a.c.A + (b.c.A - a.c.A) * k);
                }
            return stops[stops.Count - 1].c;
        }
    }

    public class Ctx2D
    {
        public class TextCmd { public string Text, Baseline; public double X, Y, Size; public bool Bold; public Rgba Color; public string Shadow; }
        public readonly Canvas C;
        public readonly List<TextCmd> Texts = new List<TextCmd>();
        Paint fill = new Paint { Solid = new Rgba(0, 0, 0, 1) }, stroke = new Paint { Solid = new Rgba(0, 0, 0, 1) };
        public double LineWidth = 1;
        public string Font = "10px sans-serif";
        public string TextBaseline = "alphabetic";
        public string ShadowColor; public double ShadowBlur;
        readonly List<List<double>> subs = new List<List<double>>();
        readonly List<bool> closed = new List<bool>();
        List<double> cur;

        public Ctx2D(Canvas c) { C = c; }

        // ---------------- 색 ----------------
        public static Rgba ParseCss(string css)
        {
            css = css.Trim();
            if (css.StartsWith("rgba(") || css.StartsWith("rgb("))
            {
                var a = css.Substring(css.IndexOf('(') + 1).TrimEnd(')').Split(',');
                double P(int i) => double.Parse(a[i].Trim(), CultureInfo.InvariantCulture);
                return new Rgba((float)(P(0) / 255), (float)(P(1) / 255), (float)(P(2) / 255), a.Length > 3 ? (float)P(3) : 1);
            }
            if (css.Length == 4 && css[0] == '#') css = "#" + css[1] + css[1] + css[2] + css[2] + css[3] + css[3];
            return Rgba.FromHex(ColorUtil.Hex(css));
        }
        public string FillStyle { set => fill = new Paint { Solid = ParseCss(value) }; }
        public Gradient FillGradient { set { var g = value; fill = new Paint { Fn = g.At }; } }
        public string StrokeStyle { set => stroke = new Paint { Solid = ParseCss(value) }; }
        public Rgba FillColor => fill.Solid;

        // ---------------- 경로 ----------------
        public void BeginPath() { subs.Clear(); closed.Clear(); cur = null; }
        void Start(double x, double y) { cur = new List<double> { x, y }; subs.Add(cur); closed.Add(false); }
        public void MoveTo(double x, double y) => Start(x, y);
        public void LineTo(double x, double y) { if (cur == null) Start(x, y); else { cur.Add(x); cur.Add(y); } }
        public void ClosePath() { if (cur == null) return; closed[closed.Count - 1] = true; var x = cur[0]; var y = cur[1]; Start(x, y); }
        (double x, double y) Last => cur == null || cur.Count < 2 ? (0, 0) : (cur[cur.Count - 2], cur[cur.Count - 1]);
        public void QuadraticCurveTo(double cpx, double cpy, double x, double y)
        {
            var (x0, y0) = Last; if (cur == null) Start(x0, y0);
            const int N = 14;
            for (int i = 1; i <= N; i++)
            {
                double t = i / (double)N, u = 1 - t;
                LineTo(u * u * x0 + 2 * u * t * cpx + t * t * x, u * u * y0 + 2 * u * t * cpy + t * t * y);
            }
        }
        public void Arc(double cx, double cy, double r, double a0, double a1, bool ccw = false) => Ellipse(cx, cy, r, r, 0, a0, a1, ccw);
        public void Ellipse(double cx, double cy, double rx, double ry, double rot, double a0, double a1, bool ccw = false)
        {
            var TAU = Math.PI * 2;
            double sweep;
            if (!ccw) { sweep = a1 - a0; if (sweep >= TAU) sweep = TAU; else { while (sweep < 0) sweep += TAU; } }
            else { sweep = a1 - a0; if (sweep <= -TAU) sweep = -TAU; else { while (sweep > 0) sweep -= TAU; } }
            var n = Math.Max(8, (int)Math.Ceiling(Math.Abs(sweep) / TAU * 48));
            double cr = Math.Cos(rot), sr = Math.Sin(rot);
            for (int i = 0; i <= n; i++)
            {
                var a = a0 + sweep * i / n;
                double ex = rx * Math.Cos(a), ey = ry * Math.Sin(a);
                LineTo(cx + ex * cr - ey * sr, cy + ex * sr + ey * cr);
            }
        }
        public void Rect(double x, double y, double w, double h) { MoveTo(x, y); LineTo(x + w, y); LineTo(x + w, y + h); LineTo(x, y + h); ClosePath(); }
        public void RoundRect(double x, double y, double w, double h, double r)
        {
            r = Math.Max(0, Math.Min(r, Math.Min(Math.Abs(w), Math.Abs(h)) / 2));
            MoveTo(x + r, y);
            LineTo(x + w - r, y); Arc(x + w - r, y + r, r, -Math.PI / 2, 0);
            LineTo(x + w, y + h - r); Arc(x + w - r, y + h - r, r, 0, Math.PI / 2);
            LineTo(x + r, y + h); Arc(x + r, y + h - r, r, Math.PI / 2, Math.PI);
            LineTo(x, y + r); Arc(x + r, y + r, r, Math.PI, Math.PI * 1.5);
            ClosePath();
        }

        // ---------------- 그리기 ----------------
        public void Fill()
        {
            var polys = new List<double[]>();
            double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
            foreach (var s in subs)
            {
                if (s.Count < 6) continue;
                var a = s.ToArray(); polys.Add(a);
                for (int i = 0; i < a.Length; i += 2) { minX = Math.Min(minX, a[i]); maxX = Math.Max(maxX, a[i]); minY = Math.Min(minY, a[i + 1]); maxY = Math.Max(maxY, a[i + 1]); }
            }
            if (polys.Count == 0) return;
            var f = fill;
            C.Shade(minX, minY, maxX, maxY, (x, y) =>
            {
                int wn = 0;
                foreach (var p in polys)
                {
                    int n = p.Length / 2;
                    for (int i = 0, j = n - 1; i < n; j = i++)
                    {
                        double xi = p[i * 2], yi = p[i * 2 + 1], xj = p[j * 2], yj = p[j * 2 + 1];
                        if (yj <= y) { if (yi > y && (xi - xj) * (y - yj) - (x - xj) * (yi - yj) > 0) wn++; }
                        else if (yi <= y && (xi - xj) * (y - yj) - (x - xj) * (yi - yj) < 0) wn--;
                    }
                }
                return wn != 0;
            }, f.At);
        }
        static double SegDist(double px, double py, double x0, double y0, double x1, double y1)
        {
            double dx = x1 - x0, dy = y1 - y0; var l2 = dx * dx + dy * dy;
            var t = l2 == 0 ? 0 : Math.Max(0, Math.Min(1, ((px - x0) * dx + (py - y0) * dy) / l2));
            double qx = x0 + t * dx - px, qy = y0 + t * dy - py;
            return Math.Sqrt(qx * qx + qy * qy);
        }
        public void Stroke()
        {
            var segs = new List<double>();
            for (int k = 0; k < subs.Count; k++)
            {
                var s = subs[k];
                for (int i = 0; i + 3 < s.Count; i += 2) { segs.Add(s[i]); segs.Add(s[i + 1]); segs.Add(s[i + 2]); segs.Add(s[i + 3]); }
                if (closed[k] && s.Count >= 4) { segs.Add(s[s.Count - 2]); segs.Add(s[s.Count - 1]); segs.Add(s[0]); segs.Add(s[1]); }
            }
            if (segs.Count == 0) return;
            var hw = LineWidth / 2; var sg = segs.ToArray();
            double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
            for (int i = 0; i < sg.Length; i += 2) { minX = Math.Min(minX, sg[i]); maxX = Math.Max(maxX, sg[i]); minY = Math.Min(minY, sg[i + 1]); maxY = Math.Max(maxY, sg[i + 1]); }
            var st = stroke;
            C.Shade(minX - hw, minY - hw, maxX + hw, maxY + hw, (x, y) =>
            {
                for (int i = 0; i < sg.Length; i += 4) if (SegDist(x, y, sg[i], sg[i + 1], sg[i + 2], sg[i + 3]) <= hw) return true;
                return false;
            }, st.At);
        }
        public void FillRect(double x, double y, double w, double h)
        {
            if (w < 0) { x += w; w = -w; } if (h < 0) { y += h; h = -h; }
            var f = fill; C.Shade(x, y, x + w, y + h, (px, py) => px >= x && px < x + w && py >= y && py < y + h, f.At);
        }
        public void StrokeRect(double x, double y, double w, double h)
        {
            var keepS = new List<List<double>>(subs); var keepC = new List<bool>(closed); var keepCur = cur;
            BeginPath(); Rect(x, y, w, h); Stroke();
            subs.Clear(); subs.AddRange(keepS); closed.Clear(); closed.AddRange(keepC); cur = keepCur;
        }
        /// <summary>글자는 모아 둔다 (font "bold 21px ..." 에서 크기·굵기만 읽는다)</summary>
        public void FillText(string text, double x, double y)
        {
            double size = 10; bool bold = false;
            foreach (var part in Font.Split(' '))
            {
                if (part == "bold") bold = true;
                else if (part.EndsWith("px") && double.TryParse(part.Substring(0, part.Length - 2), NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) size = v;
            }
            Texts.Add(new TextCmd { Text = text, Baseline = TextBaseline, X = x, Y = y, Size = size, Bold = bold, Color = fill.Solid, Shadow = ShadowBlur > 0 ? ShadowColor : null });
        }
    }
}
