// u0.14.0 카툰 그림 처리 (엔진 비의존 — 에디터 도구·테스트가 같이 쓴다).
//   시트(ArtSource/cartoon/**.png) → 칸 나누기(격자 또는 불투명 덩어리 자동 감지) → 투명 여백 자르기 → 발 위치 피벗 → 고품질 축소.
//   도트 그림을 카툰 자리에 임시로 쓸 때는 Smooth4x(EPX 두 번)로 계단을 줄여 4배로 키운다.
// 이미지 = 위쪽 행부터 RGBA 8비트 (Png.Save와 같은 순서).
using System;
using System.Collections.Generic;

namespace Game.Art
{
    public sealed class Img
    {
        public readonly int W, H;
        public readonly byte[] Px;   // 위쪽 행부터 W*H*4
        public Img(int w, int h, byte[] px = null) { W = w; H = h; Px = px ?? new byte[w * h * 4]; }
        public byte A(int x, int y) => Px[(y * W + x) * 4 + 3];
        public uint Rgb(int x, int y) { var i = (y * W + x) * 4; return (uint)(Px[i] << 16 | Px[i + 1] << 8 | Px[i + 2]); }
        public Img Copy() => new Img(W, H, (byte[])Px.Clone());
        /// <summary>아래쪽 행부터 (Unity Texture2D.LoadRawTextureData 순서) ↔ 위쪽 행부터</summary>
        public static Img FromBottomUp(int w, int h, byte[] bottomUp)
        {
            var o = new Img(w, h);
            for (int y = 0; y < h; y++) Buffer.BlockCopy(bottomUp, (h - 1 - y) * w * 4, o.Px, y * w * 4, w * 4);
            return o;
        }
        public byte[] ToBottomUp()
        {
            var o = new byte[Px.Length];
            for (int y = 0; y < H; y++) Buffer.BlockCopy(Px, (H - 1 - y) * W * 4, o, y * W * 4, W * 4);
            return o;
        }
        public Canvas ToCanvas()
        {
            var c = new Canvas(W, H);
            for (int i = 0; i < Px.Length; i++) c.Px[i] = Px[i] / 255f;
            return c;
        }
    }

    public struct IRect
    {
        public int X, Y, W, H;
        public IRect(int x, int y, int w, int h) { X = x; Y = y; W = w; H = h; }
        public int Cx => X + W / 2; public int Cy => Y + H / 2;
        public int Area => W * H;
        public override string ToString() => $"({X},{Y} {W}×{H})";
    }

    /// <summary>한 칸 처리 결과: 그림 + 피벗(왼쪽 위 기준 비율) + 원본에서 쓴 영역</summary>
    public sealed class CellOut
    {
        public Img Image; public double PivotX, PivotY; public IRect Src; public bool Empty;
        /// <summary>원본 → 결과 배율 (u0.19.2 한 줄 같은 배율용)</summary>
        public double K;
    }

    public static class CartoonSheet
    {
        public const int AlphaCut = 16;

        public static Img Crop(Img s, IRect r)
        {
            var o = new Img(r.W, r.H);
            for (int y = 0; y < r.H; y++)
            {
                int sy = r.Y + y; if (sy < 0 || sy >= s.H) continue;
                for (int x = 0; x < r.W; x++)
                {
                    int sx = r.X + x; if (sx < 0 || sx >= s.W) continue;
                    Buffer.BlockCopy(s.Px, (sy * s.W + sx) * 4, o.Px, (y * r.W + x) * 4, 4);
                }
            }
            return o;
        }

        /// <summary>불투명(알파 > AlphaCut) 픽셀을 감싸는 사각형. 하나도 없으면 null</summary>
        public static IRect? OpaqueBounds(Img s, IRect? within = null)
        {
            var r = within ?? new IRect(0, 0, s.W, s.H);
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
            for (int y = Math.Max(0, r.Y); y < Math.Min(s.H, r.Y + r.H); y++)
                for (int x = Math.Max(0, r.X); x < Math.Min(s.W, r.X + r.W); x++)
                    if (s.A(x, y) > AlphaCut) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 < 0) return null;
            return new IRect(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }

        public static bool HasTransparency(Img s)
        {
            for (int i = 3; i < s.Px.Length; i += 4) if (s.Px[i] < 250) return true;
            return false;
        }

        /// <summary>바탕이 불투명한 시트(GPT가 흰 바탕·회색 바탕으로 줄 때): 테두리에서 바탕색과 비슷한 픽셀을 채우기로 지운다</summary>
        public static int KeyOutBackground(Img s, int tolerance = 28)
        {
            int w = s.W, h = s.H; var seen = new bool[w * h]; var q = new Queue<int>(); int removed = 0;
            uint bg = s.Rgb(0, 0);
            bool Near(int i)
            {
                int r = s.Px[i * 4], g = s.Px[i * 4 + 1], b = s.Px[i * 4 + 2];
                int dr = r - (int)(bg >> 16 & 255), dg = g - (int)(bg >> 8 & 255), db = b - (int)(bg & 255);
                return Math.Abs(dr) <= tolerance && Math.Abs(dg) <= tolerance && Math.Abs(db) <= tolerance;
            }
            void Push(int x, int y) { var i = y * w + x; if (seen[i]) return; seen[i] = true; if (Near(i)) q.Enqueue(i); }
            for (int x = 0; x < w; x++) { Push(x, 0); Push(x, h - 1); }
            for (int y = 0; y < h; y++) { Push(0, y); Push(w - 1, y); }
            while (q.Count > 0)
            {
                var i = q.Dequeue(); s.Px[i * 4 + 3] = 0; removed++;
                int x = i % w, y = i / w;
                if (x > 0) Push(x - 1, y); if (x < w - 1) Push(x + 1, y); if (y > 0) Push(x, y - 1); if (y < h - 1) Push(x, y + 1);
            }
            return removed;
        }

        /// <summary>불투명 덩어리 찾기. 가까운 조각(gap px 안)은 한 덩어리로 묶는다(칼날과 손잡이가 떨어진 그림). 작은 것(minArea 미만 사각형)은 버린다.
        /// 결과는 읽는 순서(행 → 열): 세로 중심이 비슷한 것끼리 한 줄</summary>
        public static List<IRect> Blobs(Img s, int gap = 6, int minArea = 64)
        {
            // 거친 격자(gap 크기 칸)에서 연결 요소를 찾는다 — 빠르고, 칸 하나 차이의 틈은 이어진다
            int cs = Math.Max(1, gap); int gw = (s.W + cs - 1) / cs, gh = (s.H + cs - 1) / cs;
            var on = new bool[gw * gh];
            for (int y = 0; y < s.H; y++) for (int x = 0; x < s.W; x++) if (s.A(x, y) > AlphaCut) on[(y / cs) * gw + x / cs] = true;
            var label = new int[gw * gh]; var rects = new List<IRect>(); int next = 0;
            var stack = new Stack<int>();
            for (int i = 0; i < on.Length; i++)
            {
                if (!on[i] || label[i] != 0) continue;
                next++; int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
                stack.Push(i); label[i] = next;
                while (stack.Count > 0)
                {
                    var c = stack.Pop(); int cx = c % gw, cy = c / gw;
                    if (cx < x0) x0 = cx; if (cx > x1) x1 = cx; if (cy < y0) y0 = cy; if (cy > y1) y1 = cy;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = cx + dx, ny = cy + dy; if (nx < 0 || ny < 0 || nx >= gw || ny >= gh) continue;
                        var n = ny * gw + nx; if (on[n] && label[n] == 0) { label[n] = next; stack.Push(n); }
                    }
                }
                var coarse = new IRect(x0 * cs, y0 * cs, Math.Min(s.W, (x1 + 1) * cs) - x0 * cs, Math.Min(s.H, (y1 + 1) * cs) - y0 * cs);
                var tight = OpaqueBounds(s, coarse);
                if (tight.HasValue && tight.Value.Area >= minArea) rects.Add(tight.Value);
            }
            return ReadingOrder(rects);
        }

        /// <summary>세로로 겹치는 것끼리 한 줄 → 줄은 위에서 아래, 줄 안은 왼쪽에서 오른쪽</summary>
        public static List<IRect> ReadingOrder(List<IRect> rs)
        {
            var sorted = new List<IRect>(rs); sorted.Sort((a, b) => a.Cy.CompareTo(b.Cy));
            var rows = new List<List<IRect>>();
            foreach (var r in sorted)
            {
                List<IRect> row = null;
                foreach (var rw in rows) { var f = rw[0]; if (r.Cy >= f.Y && r.Cy < f.Y + f.H || f.Cy >= r.Y && f.Cy < r.Y + r.H) { row = rw; break; } }
                if (row == null) rows.Add(row = new List<IRect>());
                row.Add(r);
            }
            var o = new List<IRect>();
            foreach (var rw in rows) { rw.Sort((a, b) => a.Cx.CompareTo(b.Cx)); o.AddRange(rw); }
            return o;
        }

        /// <summary>발 위치: 가장 아래 불투명 줄들(아래에서 footRows줄)의 불투명 픽셀 x 평균. 반환은 그림 안 픽셀 좌표</summary>
        public static (double x, double y) Foot(Img s, int footRows = 6)
        {
            var b = OpaqueBounds(s); if (!b.HasValue) return (s.W / 2.0, s.H);
            var r = b.Value; long sum = 0; int n = 0;
            for (int y = r.Y + r.H - 1; y >= Math.Max(r.Y, r.Y + r.H - footRows); y--)
                for (int x = r.X; x < r.X + r.W; x++) if (s.A(x, y) > AlphaCut) { sum += x; n++; }
            return (n > 0 ? (double)sum / n + 0.5 : r.Cx, r.Y + r.H);
        }

        /// <summary>고품질 크기 바꾸기: 줄일 때 면적 평균(박스), 키울 때 쌍선형. 알파 곱한 색으로 섞어 테두리에 검은 띠가 생기지 않게</summary>
        public static Img Resize(Img s, int w, int h)
        {
            if (w == s.W && h == s.H) return s.Copy();
            var o = new Img(w, h);
            double sx = (double)s.W / w, sy = (double)s.H / h;
            bool shrink = sx >= 1 && sy >= 1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    double r = 0, g = 0, b = 0, a = 0, wt = 0;
                    if (shrink)
                    {
                        double fx0 = x * sx, fx1 = (x + 1) * sx, fy0 = y * sy, fy1 = (y + 1) * sy;
                        for (int yy = (int)fy0; yy < Math.Min(s.H, (int)Math.Ceiling(fy1)); yy++)
                        {
                            double wy = Math.Min(yy + 1, fy1) - Math.Max(yy, fy0); if (wy <= 0) continue;
                            for (int xx = (int)fx0; xx < Math.Min(s.W, (int)Math.Ceiling(fx1)); xx++)
                            {
                                double wx = Math.Min(xx + 1, fx1) - Math.Max(xx, fx0); if (wx <= 0) continue;
                                Acc(s, xx, yy, wx * wy, ref r, ref g, ref b, ref a, ref wt);
                            }
                        }
                    }
                    else
                    {
                        double fx = (x + 0.5) * sx - 0.5, fy = (y + 0.5) * sy - 0.5;
                        int ix = (int)Math.Floor(fx), iy = (int)Math.Floor(fy); double tx = fx - ix, ty = fy - iy;
                        for (int k = 0; k < 4; k++)
                        {
                            int px = Clamp(ix + (k & 1), 0, s.W - 1), py = Clamp(iy + (k >> 1), 0, s.H - 1);
                            double kw = ((k & 1) == 1 ? tx : 1 - tx) * ((k >> 1) == 1 ? ty : 1 - ty);
                            Acc(s, px, py, kw, ref r, ref g, ref b, ref a, ref wt);
                        }
                    }
                    var i = (y * w + x) * 4;
                    if (wt <= 0 || a <= 0) continue;
                    o.Px[i] = B(r / a); o.Px[i + 1] = B(g / a); o.Px[i + 2] = B(b / a); o.Px[i + 3] = B(a / wt);
                }
            return o;
        }
        static void Acc(Img s, int x, int y, double k, ref double r, ref double g, ref double b, ref double a, ref double wt)
        {
            var i = (y * s.W + x) * 4; double al = s.Px[i + 3] * k;
            r += s.Px[i] * al; g += s.Px[i + 1] * al; b += s.Px[i + 2] * al; a += al; wt += k;
        }
        static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
        static byte B(double v) => (byte)(v <= 0 ? 0 : v >= 255 ? 255 : Math.Round(v));

        /// <summary>한 칸 처리: (투명 여백 자르기) → 발 피벗 → 목표 크기로 축소.
        /// fit: "height"(키 = target.h, 폭은 비율, 단 target.w를 넘으면 폭에 맞춤) · "box"(target 상자 안에 비율 유지) · "exact"(자르지 않고 target 크기로 — 타일)</summary>
        public static CellOut ProcessCell(Img sheet, IRect area, string fit, int tw, int th, string pivot = "foot", int pad = 2, bool cleanHalo = false, double? forceK = null)
        {
            if (fit == "exact")
            {
                var full = Crop(sheet, area);
                var ob = OpaqueBounds(full);
                return new CellOut { Image = Resize(full, tw, th), PivotX = 0.5, PivotY = 0.5, Src = area, Empty = !ob.HasValue };
            }
            if (cleanHalo)
            {
                // u0.16.1 번짐을 먼저 지우고 여백을 잰다 (번짐까지 그림 크기로 재지 않게)
                var region = Crop(sheet, area); CleanHalo(region);
                var cb = OpaqueBounds(region);
                if (!cb.HasValue) return new CellOut { Empty = true, Src = area };
                var cr = cb.Value; var clean = Crop(region, new IRect(cr.X - pad, cr.Y - pad, cr.W + pad * 2, cr.H + pad * 2));
                return Finish(clean, new IRect(area.X + cr.X, area.Y + cr.Y, cr.W, cr.H), fit, tw, th, pivot, pad, forceK);
            }
            var b = OpaqueBounds(sheet, area);
            if (!b.HasValue) return new CellOut { Empty = true, Src = area };
            var r = b.Value;
            var img = Crop(sheet, new IRect(r.X - pad, r.Y - pad, r.W + pad * 2, r.H + pad * 2));
            return Finish(img, r, fit, tw, th, pivot, pad, forceK);
        }
        static CellOut Finish(Img img, IRect r, string fit, int tw, int th, string pivot, int pad, double? forceK = null)
        {
            double k;
            if (forceK.HasValue) k = forceK.Value;   // u0.19.2 한 줄을 첫 칸 배율로 (쓰러진 자세가 키에 맞춰 부풀지 않게)
            else if (fit == "box") k = Math.Min((double)tw / img.W, (double)th / img.H);
            else { k = (double)th / img.H; if (tw > 0 && img.W * k > tw) k = (double)tw / img.W; }
            int ow = Math.Max(1, (int)Math.Round(img.W * k)), oh = Math.Max(1, (int)Math.Round(img.H * k));
            var outImg = Resize(img, ow, oh);
            double px = 0.5, py = 0.5;
            if (pivot == "foot") { var f = Foot(img); px = f.x / img.W; py = Math.Min(1, (f.y - 0.5) / img.H); }
            else if (pivot == "bottom") { px = 0.5; py = 1 - (double)pad / img.H; }
            else if (pivot == "left") { px = (double)pad / img.W; py = 0.5; }   // u0.18.1 이어 붙이는 조각(사슬·번개·광선): 왼쪽 가운데
            return new CellOut { Image = outImg, PivotX = px, PivotY = py, Src = r, K = k };
        }

        // ---------------- u0.16.1 번짐(글로우) 지우기 ----------------
        public const int HaloSolidAlpha = 224;
        /// <summary>펜 선 픽셀: 알파 ≥ 128이고 어두운 것</summary>
        public static bool IsLine(Img s, int i) { var p = i * 4; return s.Px[p + 3] >= 128 && s.Px[p] + s.Px[p + 1] + s.Px[p + 2] < 3 * 90; }
        /// <summary>바깥(테두리·완전 투명 픽셀에서 펜 선과 불투명 면을 건너지 않고 닿는 곳)의 반투명 픽셀 표시.
        /// edge[i] = 그중 펜 선 바로 옆(8방향) 1px</summary>
        static bool[] Outside(Img s, out bool[] edge)
        {
            int w = s.W, h = s.H, n = w * h; var seen = new bool[n]; edge = new bool[n];
            var q = new Stack<int>();
            bool Pass(int i) => s.Px[i * 4 + 3] < HaloSolidAlpha && !IsLine(s, i);
            for (int i = 0; i < n; i++)
            {
                int x = i % w, y = i / w;
                if ((s.Px[i * 4 + 3] == 0 || x == 0 || y == 0 || x == w - 1 || y == h - 1) && Pass(i)) { seen[i] = true; q.Push(i); }
            }
            while (q.Count > 0)
            {
                var i = q.Pop(); int x = i % w, y = i / w;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    var j = ny * w + nx;
                    if (IsLine(s, j)) edge[i] = true;
                    if (!seen[j] && Pass(j)) { seen[j] = true; q.Push(j); }
                }
            }
            return seen;
        }
        /// <summary>검은 외곽선 바깥의 반투명 픽셀(GPT 그림의 흰 번짐)을 지운다: 바깥 = 알파 0, 선 바로 옆 1px만 선 색으로 부드럽게 남긴다. 지운 수를 돌려준다</summary>
        public static int CleanHalo(Img s)
        {
            var outside = Outside(s, out var edge); int removed = 0;
            int w = s.W, h = s.H;
            for (int i = 0; i < outside.Length; i++)
            {
                if (!outside[i]) continue; var p = i * 4; var a = s.Px[p + 3]; if (a == 0) continue;
                if (edge[i])
                {
                    // 가장 어두운 이웃 선 색으로, 알파는 절반 (안티에일리어스 한 겹)
                    int x = i % w, y = i / w, best = -1, bl = int.MaxValue;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        var j = ny * w + nx; if (!IsLine(s, j)) continue; var l = s.Px[j * 4] + s.Px[j * 4 + 1] + s.Px[j * 4 + 2]; if (l < bl) { bl = l; best = j; }
                    }
                    if (best >= 0) { s.Px[p] = s.Px[best * 4]; s.Px[p + 1] = s.Px[best * 4 + 1]; s.Px[p + 2] = s.Px[best * 4 + 2]; }
                    s.Px[p + 3] = (byte)(a / 2);
                    continue;
                }
                s.Px[p + 3] = 0; s.Px[p] = s.Px[p + 1] = s.Px[p + 2] = 0; removed++;
            }
            return removed;
        }
        /// <summary>외곽선 바깥에 남은 반투명 픽셀 수 (선 바로 옆 1px 제외) — 검사용</summary>
        public static int OuterSemiCount(Img s)
        {
            var outside = Outside(s, out var edge); int n = 0;
            for (int i = 0; i < outside.Length; i++) { if (!outside[i] || edge[i]) continue; var a = s.Px[i * 4 + 3]; if (a > 0 && a < HaloSolidAlpha) n++; }
            return n;
        }

        /// <summary>격자 칸 사각형 (cols × rows, 읽는 순서)</summary>
        public static List<IRect> Grid(int w, int h, int cols, int rows)
        {
            var o = new List<IRect>();
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++)
            {
                int x0 = w * c / cols, x1 = w * (c + 1) / cols, y0 = h * r / rows, y1 = h * (r + 1) / rows;
                o.Add(new IRect(x0, y0, x1 - x0, y1 - y0));
            }
            return o;
        }

        /// <summary>칸 이름 정하기. 덩어리 수 = 칸 수면 읽는 순서대로. 다르면 덩어리 중심이 들어간 격자 칸의 이름 (빈 칸 = 빠진 키).
        /// 두 덩어리가 같은 칸이면 격자가 맞지 않는 것 → 읽는 순서대로 앞에서부터 채우고 남은 이름은 빠진 것으로.</summary>
        public static (List<(string name, IRect rect)> found, List<string> missing, string how) Assign(Img sheet, int cols, int rows, IList<string> names, int gap = 6)
        {
            var grid = Grid(sheet.W, sheet.H, cols, rows);
            var blobs = Blobs(sheet, gap, Math.Max(64, sheet.W * sheet.H / (cols * rows) / 200));
            var found = new List<(string, IRect)>(); var missing = new List<string>();
            int n = Math.Min(names.Count, grid.Count);
            if (blobs.Count == n)
            {
                for (int i = 0; i < n; i++) found.Add((names[i], Expand(blobs[i], sheet)));
                return (found, missing, "덩어리");
            }
            var byCell = new Dictionary<int, IRect>(); bool clash = false;
            foreach (var bl in blobs)
            {
                int ci = -1; for (int i = 0; i < n; i++) { var g = grid[i]; if (bl.Cx >= g.X && bl.Cx < g.X + g.W && bl.Cy >= g.Y && bl.Cy < g.Y + g.H) { ci = i; break; } }
                if (ci < 0) continue;
                if (byCell.ContainsKey(ci)) { clash = true; break; }
                byCell[ci] = bl;
            }
            if (!clash)
            {
                for (int i = 0; i < n; i++) if (byCell.TryGetValue(i, out var bl)) found.Add((names[i], Expand(bl, sheet))); else missing.Add(names[i]);
                return (found, missing, blobs.Count < n ? "격자(빈 칸 있음)" : "격자");
            }
            for (int i = 0; i < n; i++) if (i < blobs.Count) found.Add((names[i], Expand(blobs[i], sheet))); else missing.Add(names[i]);
            return (found, missing, "읽는 순서(격자 안 맞음)");
        }
        static IRect Expand(IRect r, Img s, int m = 3)
        {
            int x0 = Math.Max(0, r.X - m), y0 = Math.Max(0, r.Y - m), x1 = Math.Min(s.W, r.X + r.W + m), y1 = Math.Min(s.H, r.Y + r.H + m);
            return new IRect(x0, y0, x1 - x0, y1 - y0);
        }

        // ---------------- 도트 → 부드러운 4배 (카툰 그림이 없을 때) ----------------
        /// <summary>EPX(Scale2x): 같은 색 대각선을 이어 계단을 줄인다. 알파까지 같은 색으로 비교</summary>
        public static Img Scale2x(Img s)
        {
            int w = s.W, h = s.H; var o = new Img(w * 2, h * 2);
            uint P(int x, int y) { x = Clamp(x, 0, w - 1); y = Clamp(y, 0, h - 1); var i = (y * w + x) * 4; return (uint)(s.Px[i] << 24 | s.Px[i + 1] << 16 | s.Px[i + 2] << 8 | s.Px[i + 3]); }
            void Put(int x, int y, uint c) { var i = (y * o.W + x) * 4; o.Px[i] = (byte)(c >> 24); o.Px[i + 1] = (byte)(c >> 16); o.Px[i + 2] = (byte)(c >> 8); o.Px[i + 3] = (byte)c; }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    uint p = P(x, y), a = P(x, y - 1), b = P(x + 1, y), c = P(x - 1, y), d = P(x, y + 1);
                    uint e0 = p, e1 = p, e2 = p, e3 = p;
                    if (c == a && c != d && a != b) e0 = a;
                    if (a == b && a != c && b != d) e1 = b;
                    if (d == c && d != b && c != a) e2 = c;
                    if (b == d && b != a && d != c) e3 = d;
                    Put(x * 2, y * 2, e0); Put(x * 2 + 1, y * 2, e1); Put(x * 2, y * 2 + 1, e2); Put(x * 2 + 1, y * 2 + 1, e3);
                }
            return o;
        }
        public static Img Smooth4x(Img s) => Scale2x(Scale2x(s));
    }
}
