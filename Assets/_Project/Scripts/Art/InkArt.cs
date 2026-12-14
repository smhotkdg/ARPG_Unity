// u0.14.0 흑백 잉크 낙서풍 코드 그림 (사용자 그림이 없을 때의 대체 경로 — 엔진 비의존).
//   InkFilter: 기존(도트) 그림을 4배로 부드럽게 키운 뒤 흑·백·회색만 남긴다 — 흰 면 + 검은 펜 외곽선 + 회색 빗금.
//   Paper: 이음새 없는 밝은 회색 종이 질감(잡음 + 아주 옅은 연필 선). Scribble: 검은 낙서 덩어리(수풀·잔해).
//   HatchEllipse: 회색 연필 빗금 타원(그림자). Crack·Stain: 종이 위 연필 균열·얼룩 장식.
// 무작위는 System.Random(고정 시드)만 쓴다 — 게임 규칙 rng와 상관없다.
using System;
using System.Collections.Generic;

namespace Game.Art
{
    public sealed class InkParams
    {
        public int Outline = 6;          // 바깥 펜 선 굵기 (4배 그림 픽셀). 1920×1080 기본 줌에서 3px (u0.19.0 주인공 선)
        public int InnerLine = 3;        // 안쪽 색 경계 선 굵기
        public double EdgeLum = 0.16;    // 이웃 밝기 차가 이보다 크면 안쪽 선
        public double White = 0.52;      // 이보다 밝으면 흰 면
        public double Mid = 0.28;        // White~Mid: 흰 면 + 옅은 빗금 / Mid 아래: 회색 + 촘촘한 빗금
        public int HatchGap = 14;        // 빗금 간격 (u0.19.0 7 → 14: 줄 수 절반)
        public byte Ink = 24;            // 펜 색 (거의 검정)
        public byte Paper = 250;         // 흰 면
        public byte Gray = 168;          // 어두운 면 회색
    }

    public static class InkArt
    {
        static double Lum(byte[] p, int i) => (p[i] * 0.299 + p[i + 1] * 0.587 + p[i + 2] * 0.114) / 255.0;

        /// <summary>그림 → 흑백 잉크. src는 이미 키운 그림(Smooth4x 결과)을 넣는다</summary>
        public static Img InkFilter(Img src, InkParams q = null)
        {
            q = q ?? new InkParams();
            int w = src.W, h = src.H; var o = new Img(w, h);
            // 1) 바깥까지 거리 (불투명 픽셀이 투명에서 몇 칸 떨어졌나, 체스판 거리 — Outline까지만)
            var dist = new int[w * h];
            for (int i = 0; i < w * h; i++) dist[i] = src.Px[i * 4 + 3] > CartoonSheet.AlphaCut ? int.MaxValue : 0;
            for (int pass = 0; pass < q.Outline; pass++)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        var i = y * w + x; if (dist[i] <= pass) continue;
                        bool edge = x == 0 || y == 0 || x == w - 1 || y == h - 1;
                        if (!edge)
                            for (int dy = -1; dy <= 1 && !edge; dy++) for (int dx = -1; dx <= 1; dx++) if (dist[(y + dy) * w + x + dx] == pass) { edge = true; break; }
                        if (edge) dist[i] = pass + 1;
                    }
            // 2) 안쪽 색 경계 (밝기 차)
            var inner = new bool[w * h];
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    int i = (y * w + x) * 4; if (src.Px[i + 3] <= CartoonSheet.AlphaCut) continue;
                    double l = Lum(src.Px, i);
                    int r = i + 4, d = i + w * 4;
                    if (src.Px[r + 3] > CartoonSheet.AlphaCut && Math.Abs(Lum(src.Px, r) - l) > q.EdgeLum) inner[y * w + x] = true;
                    if (src.Px[d + 3] > CartoonSheet.AlphaCut && Math.Abs(Lum(src.Px, d) - l) > q.EdgeLum) inner[y * w + x] = true;
                }
            var innerThick = Dilate(inner, w, h, q.InnerLine / 2);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int k = y * w + x, i = k * 4;
                    if (src.Px[i + 3] <= CartoonSheet.AlphaCut) continue;
                    byte v;
                    if (dist[k] <= q.Outline || innerThick[k]) v = q.Ink;
                    else
                    {
                        var l = Lum(src.Px, i);
                        if (l >= q.White) v = q.Paper;
                        else if (l >= q.Mid) v = (x + y) % q.HatchGap == 0 ? (byte)150 : q.Paper;
                        else v = (x + y) % Math.Max(2, q.HatchGap / 2) == 0 ? (byte)90 : q.Gray;
                    }
                    o.Px[i] = o.Px[i + 1] = o.Px[i + 2] = v; o.Px[i + 3] = 255;
                }
            return o;
        }

        static bool[] Dilate(bool[] m, int w, int h, int r)
        {
            if (r <= 0) return m;
            var o = new bool[m.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!m[y * w + x]) continue;
                    for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
                    {
                        int nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        o[ny * w + nx] = true;
                    }
                }
            return o;
        }

        /// <summary>그림이 이미 흑백(채도 낮음)인지 — 사용자 카툰 그림은 필터를 다시 걸지 않는다</summary>
        public static bool IsGrayscale(Img s, int tol = 18)
        {
            for (int i = 0; i < s.Px.Length; i += 4)
            {
                if (s.Px[i + 3] <= CartoonSheet.AlphaCut) continue;
                int r = s.Px[i], g = s.Px[i + 1], b = s.Px[i + 2];
                if (Math.Abs(r - g) > tol || Math.Abs(g - b) > tol || Math.Abs(r - b) > tol) return false;
            }
            return true;
        }

        static void Put(Img o, int x, int y, byte v, byte a)
        {
            if (x < 0 || y < 0 || x >= o.W || y >= o.H) return;
            var i = (y * o.W + x) * 4;
            // 진한 쪽이 이긴다 (연필을 겹쳐 칠한 느낌)
            if (o.Px[i + 3] > 0 && o.Px[i] <= v && o.Px[i + 3] >= a) return;
            o.Px[i] = o.Px[i + 1] = o.Px[i + 2] = v; o.Px[i + 3] = Math.Max(a, o.Px[i + 3]);
        }
        static void Dot(Img o, double x, double y, double r, byte v, byte a)
        {
            int x0 = (int)Math.Floor(x - r), x1 = (int)Math.Ceiling(x + r), y0 = (int)Math.Floor(y - r), y1 = (int)Math.Ceiling(y + r);
            for (int yy = y0; yy <= y1; yy++) for (int xx = x0; xx <= x1; xx++)
                if ((xx + 0.5 - x) * (xx + 0.5 - x) + (yy + 0.5 - y) * (yy + 0.5 - y) <= r * r) Put(o, xx, yy, v, a);
        }
        /// <summary>펜 선 한 줄 (굵기 = 지름)</summary>
        public static void Line(Img o, double x0, double y0, double x1, double y1, double width, byte v, byte a = 255)
        {
            var len = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)); int n = Math.Max(1, (int)(len * 2));
            for (int i = 0; i <= n; i++) { var t = i / (double)n; Dot(o, x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, width / 2, v, a); }
        }

        /// <summary>종이: 이음새 없는 밝은 회색 (잡음 + 아주 옅은 연필 선). tint = 바이옴 색조(0xRRGGBB, 섞는 비율 tintK)</summary>
        public static Img Paper(int size, int seed, uint tint = 0xd8d8d8, double tintK = 0.06)
        {
            var o = new Img(size, size); var rnd = new Random(seed);
            // 값 잡음 두 겹 (주기 = size → 이음새 없음)
            double[] Grid(int n) { var g = new double[n * n]; for (int i = 0; i < g.Length; i++) g[i] = rnd.NextDouble(); return g; }
            double Smooth(double[] g, int n, double x, double y)
            {
                double fx = x * n / size, fy = y * n / size; int ix = (int)fx, iy = (int)fy; double tx = fx - ix, ty = fy - iy;
                tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
                double G(int a, int b) => g[((b % n + n) % n) * n + (a % n + n) % n];
                return (G(ix, iy) * (1 - tx) + G(ix + 1, iy) * tx) * (1 - ty) + (G(ix, iy + 1) * (1 - tx) + G(ix + 1, iy + 1) * tx) * ty;
            }
            var g1 = Grid(8); var g2 = Grid(32);
            double tr = (tint >> 16 & 255), tg = (tint >> 8 & 255), tb = (tint & 255);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var n = 0.6 * Smooth(g1, 8, x, y) + 0.3 * Smooth(g2, 32, x, y) + 0.1 * rnd.NextDouble();
                    var v = 226 + (n - 0.5) * 16;
                    var i = (y * size + x) * 4;
                    o.Px[i] = B(v * (1 - tintK) + tr * tintK); o.Px[i + 1] = B(v * (1 - tintK) + tg * tintK); o.Px[i + 2] = B(v * (1 - tintK) + tb * tintK); o.Px[i + 3] = 255;
                }
            // 아주 옅은 연필 선 (감싸기 → 이음새 없음)
            for (int k = 0; k < size / 24; k++)
            {
                double x = rnd.NextDouble() * size, y = rnd.NextDouble() * size, a = rnd.NextDouble() * Math.PI, len = 20 + rnd.NextDouble() * 60;
                for (int s = 0; s < len * 2; s++)
                {
                    var t = s / 2.0; int px = (int)(x + Math.Cos(a) * t), py = (int)(y + Math.Sin(a) * t);
                    px = (px % size + size) % size; py = (py % size + size) % size;
                    var i = (py * size + px) * 4; for (int c = 0; c < 3; c++) o.Px[i + c] = (byte)Math.Max(0, o.Px[i + c] - 10);
                }
            }
            return o;
        }
        static byte B(double v) => (byte)(v <= 0 ? 0 : v >= 255 ? 255 : Math.Round(v));

        /// <summary>그림자: 회색 연필 빗금 타원 (채운 타원이 아님)</summary>
        public static Img HatchEllipse(int w, int h, int gap = 6, double width = 1.6)
        {
            var o = new Img(w, h); double cx = w / 2.0, cy = h / 2.0, rx = w / 2.0 - 2, ry = h / 2.0 - 2;
            bool In(double x, double y) => (x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry) <= 1;
            for (int k = -h; k < w + h; k += gap)
            {
                double? sx = null, sy = null, ex = 0, ey = 0;
                for (double t = 0; t <= h; t += 0.5)
                {
                    double x = k + t, y = h - t;   // 대각선 /
                    if (In(x, y)) { if (sx == null) { sx = x; sy = y; } ex = x; ey = y; }
                }
                if (sx != null) Line(o, sx.Value, sy.Value, ex.Value, ey.Value, width, 120, 150);
            }
            // 테두리 반쯤 끊긴 연필 선
            for (double a = 0.3; a < Math.PI * 2 - 0.5; a += 0.02)
                Dot(o, cx + Math.Cos(a) * rx, cy + Math.Sin(a) * ry, width / 2, 110, 120);
            return o;
        }

        /// <summary>검은 낙서 덩어리 (수풀·잔해): 둥글게 꼬인 펜 선 뭉치. 발(아래 가운데)이 피벗</summary>
        public static Img Scribble(int w, int h, int seed, int loops = 9, double width = 3)
        {
            var o = new Img(w, h); var rnd = new Random(seed);
            double cx = w / 2.0, cy = h * 0.6, rx = w * 0.38, ry = h * 0.32;
            double px = cx, py = cy;
            for (int i = 0; i < loops * 24; i++)
            {
                var a = i / 24.0 * Math.PI * 2 + rnd.NextDouble() * 0.6;
                var r = 0.45 + rnd.NextDouble() * 0.55;
                double nx = cx + Math.Cos(a) * rx * r, ny = cy + Math.Sin(a) * ry * r - rnd.NextDouble() * ry * 0.5;
                if (i > 0) Line(o, px, py, nx, ny, width, 28, 255);
                px = nx; py = ny;
            }
            return o;
        }

        /// <summary>종이 위 연필 균열 (가지 친 지그재그 선)</summary>
        public static Img Crack(int w, int h, int seed, double width = 2)
        {
            var o = new Img(w, h); var rnd = new Random(seed);
            void Branch(double x, double y, double a, double len, int depth)
            {
                for (int s = 0; s < 6 && len > 4; s++)
                {
                    a += (rnd.NextDouble() - 0.5) * 0.9; double nx = x + Math.Cos(a) * len / 6, ny = y + Math.Sin(a) * len / 6 * 0.6;
                    Line(o, x, y, nx, ny, width * (1 - s * 0.1), 70, 170); x = nx; y = ny;
                    if (depth < 2 && rnd.NextDouble() < 0.25) Branch(x, y, a + (rnd.NextDouble() < 0.5 ? 0.9 : -0.9), len * 0.5, depth + 1);
                }
            }
            Branch(w * 0.15, h * 0.5, 0, w * 0.75, 0);
            return o;
        }

        /// <summary>종이 위 연필 얼룩 (옅은 회색 번짐 + 빗금 몇 줄)</summary>
        public static Img Stain(int w, int h, int seed)
        {
            var o = new Img(w, h); var rnd = new Random(seed);
            double cx = w / 2.0, cy = h / 2.0;
            var rs = new double[16]; for (int i = 0; i < rs.Length; i++) rs[i] = 0.65 + rnd.NextDouble() * 0.35;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    double dx = (x - cx) / (w / 2.0), dy = (y - cy) / (h / 2.0), d = Math.Sqrt(dx * dx + dy * dy);
                    var a = (Math.Atan2(dy, dx) + Math.PI) / (Math.PI * 2) * rs.Length; int ia = (int)a % rs.Length; var t = a - Math.Floor(a);
                    var r = rs[ia] * (1 - t) + rs[(ia + 1) % rs.Length] * t;
                    if (d > r) continue;
                    var al = (byte)(40 * (1 - d / r) + 12);
                    var i = (y * w + x) * 4; o.Px[i] = o.Px[i + 1] = o.Px[i + 2] = 110; o.Px[i + 3] = al;
                }
            return o;
        }

        /// <summary>벽 (그림이 없을 때): 흰 면 + 검은 펜 외곽선 + 회색 빗금 — 블록 모양 (앞면·윗면)</summary>
        public static Img Wall(int w, int h, int topH, int seed)
        {
            var o = new Img(w, h); var rnd = new Random(seed);
            // 윗면 마름모 (w × topH) + 앞면 두 쪽
            double hw = w / 2.0, th = topH;
            bool Top(double x, double y) => Math.Abs(x - hw) / hw + Math.Abs(y - th / 2) / (th / 2) <= 1;
            bool Left(double x, double y) => x <= hw && y >= th / 2 + x / hw * th / 2 - 0.5 && y <= h - th / 2 + x / hw * th / 2 && y >= th / 2;
            bool Right(double x, double y) => x >= hw && y >= th - (x - hw) / hw * th / 2 - 0.5 && y <= h - (x - hw) / hw * th / 2 && y >= th / 2;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var i = (y * w + x) * 4; byte v;
                    if (Top(x, y)) v = 250;
                    else if (Left(x, y)) v = 236;
                    else if (Right(x, y)) v = (x + y) % 6 == 0 ? (byte)140 : (byte)228;   // 그늘진 쪽 = 빗금
                    else continue;
                    o.Px[i] = o.Px[i + 1] = o.Px[i + 2] = v; o.Px[i + 3] = 255;
                }
            byte ink = 26; double lw = 4;
            double J() => (rnd.NextDouble() - 0.5) * 2.5;   // 손그림 흔들림
            Line(o, 2, th / 2, hw, 2, lw, ink); Line(o, hw, 2, w - 2, th / 2, lw, ink);
            Line(o, w - 2, th / 2, hw, th, lw, ink); Line(o, hw, th, 2, th / 2, lw, ink);
            Line(o, 2 + J(), th / 2, 2 + J(), h - th / 2, lw, ink); Line(o, w - 2 + J(), th / 2, w - 2 + J(), h - th / 2, lw, ink);
            Line(o, hw + J(), th, hw + J(), h - 2, lw, ink);
            Line(o, 2, h - th / 2, hw, h - 2, lw, ink); Line(o, hw, h - 2, w - 2, h - th / 2, lw, ink);
            // 돌 줄눈 몇 개
            for (int k = 0; k < 4; k++) { var yy = th + (h - th * 1.5) * (k + 0.5) / 4; Line(o, 8 + J(), yy + J(), hw - 10, yy + th / 2 * 0.6 + J(), 2, 90, 200); }
            return o;
        }
    
        /// <summary>u0.19.0 낮은 벽 블록: 윗면 = 종이, 옆면 = 가는 빗금 2~3줄, 외곽선은 드러난 변에만(이웃 벽 쪽은 안 그림 → 이어진 벽은 한 덩어리).
        /// mask 비트 = 이웃 벽: 1 x−1(왼쪽 위) · 2 y−1(오른쪽 위) · 4 x+1(오른쪽 아래) · 8 y+1(왼쪽 아래). seam = 블록 이음새(몇 칸에 한 번).
        /// ghost = 가림 처리용(면은 비우고 선만). lw = 외곽선 굵기(그림 픽셀)</summary>
        public static Img WallInk(int w, int h, int topH, int mask, bool seam, bool ghost, double lw, uint paper, int seed)
        {
            var o = new Img(w, h); var rnd = new Random(seed);
            double hw = w / 2.0, th = topH, fh = h - th;
            bool nNW = (mask & 1) != 0, nNE = (mask & 2) != 0, nSE = (mask & 4) != 0, nSW = (mask & 8) != 0;
            byte pr = (byte)(paper >> 16), pg = (byte)(paper >> 8), pb = (byte)paper;
            bool Top(double x, double y) => Math.Abs(x - hw) / hw + Math.Abs(y - th / 2) / (th / 2) <= 1.02;
            bool Left(double x, double y) => x <= hw && y >= th / 2 + x / hw * th / 2 && y <= th / 2 + fh + x / hw * th / 2;
            bool Right(double x, double y) => x >= hw && y >= th - (x - hw) / hw * th / 2 && y <= th + fh - (x - hw) / hw * th / 2;
            if (!ghost)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int k; if (Top(x, y)) k = 0; else if (Left(x, y)) k = 6; else if (Right(x, y)) k = 14; else continue;
                        var i = (y * w + x) * 4; o.Px[i] = (byte)(pr - k); o.Px[i + 1] = (byte)(pg - k); o.Px[i + 2] = (byte)(pb - k); o.Px[i + 3] = 255;
                    }
            byte ink = 30; double J() => (rnd.NextDouble() - 0.5) * 2;
            // 윗면 테: 이웃이 없는 변만
            if (!nNW) Line(o, 1, th / 2, hw, 1, lw, ink);
            if (!nNE) Line(o, hw, 1, w - 1, th / 2, lw, ink);
            if (!nSE) Line(o, w - 1, th / 2, hw, th, lw, ink);
            if (!nSW) Line(o, hw, th, 1, th / 2, lw, ink);
            // 옆면: 보이는 면(앞쪽 이웃 없음)만 — 아래 변 · 세로 모서리 · 빗금
            bool left = !nSW, right = !nSE;
            if (left) Line(o, 1, th / 2 + fh, hw, th + fh - 1, lw, ink);
            if (right) Line(o, hw, th + fh - 1, w - 1, th / 2 + fh, lw, ink);
            if (left && (!nNW || seam)) Line(o, 1 + J(), th / 2, 1 + J(), th / 2 + fh, lw, ink);
            if (right && (!nNE || seam)) Line(o, w - 1 + J(), th / 2, w - 1 + J(), th / 2 + fh, lw, ink);
            if ((left && right) || (seam && (left || right))) Line(o, hw + J(), th, hw + J(), th + fh - 1, lw, ink);
            if (!ghost)
            {
                byte hv = 120; double hl = lw * 0.45;
                // 그늘진 오른쪽 면 3줄, 왼쪽 면 2줄 (짧은 사선 빗금)
                if (right) for (int k = 0; k < 3; k++) { var x0 = hw + (w - hw) * (0.25 + 0.22 * k); var y0 = th - (x0 - hw) / hw * th / 2 + fh * 0.25; Line(o, x0, y0, x0 + fh * 0.18, y0 + fh * 0.5, hl, hv, 200); }
                if (left) for (int k = 0; k < 2; k++) { var x0 = hw * (0.3 + 0.3 * k); var y0 = th / 2 + x0 / hw * th / 2 + fh * 0.3; Line(o, x0, y0, x0 + fh * 0.15, y0 + fh * 0.4, hl, hv, 150); }
            }
            return o;
        }

        /// <summary>u0.19.0 맵 바깥: 옅은 연필 빗금(이음새 없음, 알파만 — 바탕 색은 카메라 종이)</summary>
        public static Img OutsideHatch(int size, int seed)
        {
            var o = new Img(size, size); var rnd = new Random(seed);
            for (int k = 0; k < 14; k++)
            {
                double cx = rnd.NextDouble() * size, cy = rnd.NextDouble() * size; int n = 3 + rnd.Next(4); double len = 18 + rnd.NextDouble() * 26;
                for (int j = 0; j < n; j++)
                {
                    double x0 = cx + j * 6, y0 = cy;
                    for (int t = 0; t < len * 2; t++)
                    {
                        int px = (int)(x0 + t * 0.35) % size, py = (int)(y0 - t * 0.5 + size * 4) % size;
                        var i = (py * size + px) * 4; o.Px[i] = 90; o.Px[i + 1] = 86; o.Px[i + 2] = 80; o.Px[i + 3] = (byte)Math.Min(255, o.Px[i + 3] + 55);
                    }
                }
            }
            return o;
        }

        /// <summary>u0.19.0 부드러운 원판 (흰색, 가장자리로 갈수록 투명): 바닥 가장자리 번짐·플레이어 발밑 원</summary>
        public static Img SoftDisc(int size, double hard = 0.55, double rim = 0)
        {
            var o = new Img(size, size); double c = size / 2.0;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var d = Math.Sqrt((x + 0.5 - c) * (x + 0.5 - c) + (y + 0.5 - c) * (y + 0.5 - c)) / c; if (d > 1) continue;
                    var a = d <= hard ? 1 : 1 - (d - hard) / (1 - hard); a = a * a * (3 - 2 * a);
                    byte v = 255; if (rim > 0 && d > 0.78 && d < 0.9) { v = 150; a = Math.Max(a, 0.9); }
                    var i = (y * size + x) * 4; o.Px[i] = o.Px[i + 1] = o.Px[i + 2] = v; o.Px[i + 3] = (byte)(255 * a);
                }
            return o;
        }

        // ---------------- u0.15.0 잉크 이펙트 ----------------
        /// <summary>이펙트 그림에 검은 펜 외곽선을 두른다 (안쪽 색은 그대로 — 흰 그림이면 코드가 원소 색으로 물들인다).
        /// alphaCut보다 진한 픽셀 바깥 width 픽셀을 검게. 부드러운 빛(glow)은 넣지 않는다</summary>
        public static Img OutlineFx(Img src, int width = 4, int alphaCut = 90)
        {
            int w = src.W, h = src.H; var o = src.Copy(); var p = src.Px;
            bool Solid(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && p[(y * w + x) * 4 + 3] >= alphaCut;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (Solid(x, y)) continue;
                    bool near = false;
                    for (int dy = -width; dy <= width && !near; dy++)
                        for (int dx = -width; dx <= width && !near; dx++)
                            if (dx * dx + dy * dy <= width * width && Solid(x + dx, y + dy)) near = true;
                    if (!near) continue;
                    var i = (y * w + x) * 4; o.Px[i] = o.Px[i + 1] = o.Px[i + 2] = 20; o.Px[i + 3] = 255;
                }
            return o;
        }

        /// <summary>바닥 잉크 얼룩: 흰 덩어리(코드가 색을 입힌다) + 튄 방울 몇 개. 테두리는 살짝 진하게(흰 그림이라 물들면 진한 테)</summary>
        public static Img Splat(int size, int seed)
        {
            var o = new Img(size, size); var rnd = new Random(seed); double c = size / 2.0;
            var rs = new double[20]; for (int i = 0; i < rs.Length; i++) rs[i] = 0.55 + rnd.NextDouble() * 0.4;
            void Blob(double cx, double cy, double rad, double[] rr)
            {
                for (int y = (int)Math.Max(0, cy - rad - 1); y < Math.Min(size, cy + rad + 1); y++)
                    for (int x = (int)Math.Max(0, cx - rad - 1); x < Math.Min(size, cx + rad + 1); x++)
                    {
                        double dx = x + 0.5 - cx, dy = y + 0.5 - cy, d = Math.Sqrt(dx * dx + dy * dy) / rad;
                        double r = 1;
                        if (rr != null)
                        {
                            var a = (Math.Atan2(dy, dx) + Math.PI) / (Math.PI * 2) * rr.Length; int ia = (int)a % rr.Length; var t = a - Math.Floor(a);
                            r = rr[ia] * (1 - t) + rr[(ia + 1) % rr.Length] * t;
                        }
                        if (d > r) continue;
                        var edge = d > r - 0.12 ? 150 : 255;   // 가장자리 = 진하게 (흰색보다 어두움 → 물들면 진한 테)
                        var i = (y * size + x) * 4; var v = (byte)Math.Min(o.Px[i + 3] > 0 ? o.Px[i] : 255, edge);
                        o.Px[i] = o.Px[i + 1] = o.Px[i + 2] = v; o.Px[i + 3] = 235;
                    }
            }
            Blob(c, c, c * 0.62, rs);
            int n = 4 + rnd.Next(5);
            for (int k = 0; k < n; k++)
            {
                var a = rnd.NextDouble() * Math.PI * 2; var dist = c * (0.62 + rnd.NextDouble() * 0.3);
                Blob(c + Math.Cos(a) * dist, c + Math.Sin(a) * dist, c * (0.04 + rnd.NextDouble() * 0.07), null);
            }
            return o;
        }

        /// <summary>적 경고 장판: 흰 빗금 원판 + 진한 펜 테두리 (코드가 빨강으로 물들인다)</summary>
        public static Img HatchDisc(int w, int h, int gap = 9, double width = 2.4)
        {
            var o = new Img(w, h); double cx = w / 2.0, cy = h / 2.0, rx = w / 2.0 - 3, ry = h / 2.0 - 3;
            bool In(double x, double y) => (x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry) <= 1;
            for (int k = -h; k < w + h; k += gap)
            {
                double? sx = null, sy = null, ex = 0, ey = 0;
                for (double t = 0; t <= h; t += 0.5) { double x = k + t, y = h - t; if (In(x, y)) { if (sx == null) { sx = x; sy = y; } ex = x; ey = y; } }
                if (sx != null) Line(o, sx.Value, sy.Value, ex.Value, ey.Value, width, 255, 200);
            }
            for (double a = 0; a < Math.PI * 2; a += 0.01) Dot(o, cx + Math.Cos(a) * rx, cy + Math.Sin(a) * ry, 2.6, 200, 255);
            return o;
        }

        /// <summary>파티클 잉크 방울: 흰 원 + 검은 테 (물들이면 색 방울)</summary>
        public static Img InkDot(int size)
        {
            var o = new Img(size, size); double c = size / 2.0;
            Dot(o, c, c, c - 1, 20, 255);
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    double dx = x + 0.5 - c, dy = y + 0.5 - c; if (dx * dx + dy * dy > (c - 5) * (c - 5)) continue;
                    var i = (y * size + x) * 4; o.Px[i] = o.Px[i + 1] = o.Px[i + 2] = 255; o.Px[i + 3] = 255;
                }
            return o;
        }

        /// <summary>사슬 고리 한 칸 (가로로 이어 붙인다): 흰 타원 고리 + 검은 테</summary>
        public static Img ChainLink(int w, int h)
        {
            var o = new Img(w, h); double cx = w / 2.0, cy = h / 2.0, rx = w / 2.0 - 3, ry = h / 2.0 - 3;
            // 흰 고리 먼저, 검은 테는 안팎 두 줄 (진한 쪽이 이긴다)
            for (double a = 0; a < Math.PI * 2; a += 0.01) Dot(o, cx + Math.Cos(a) * rx, cy + Math.Sin(a) * ry, 3.4, 255, 255);
            for (double a = 0; a < Math.PI * 2; a += 0.01)
            {
                Dot(o, cx + Math.Cos(a) * (rx + 2.6), cy + Math.Sin(a) * (ry + 2.6), 1.2, 20, 255);
                Dot(o, cx + Math.Cos(a) * (rx - 2.6), cy + Math.Sin(a) * (ry - 2.6), 1.2, 20, 255);
            }
            return o;
        }
}
}
