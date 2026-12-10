// u0.17.0 무기 쥐는 점 = 마젠타 점 (#FF00FF ±40). 엔진 비의존.
//   FindAndErase: 칸(시트 좌표) 안 마젠타 덩어리를 찾아 중심을 돌려주고, 점과 그 둘레 검은 고리를 지운다
//     (점 바깥 고리 너머를 둘러보아 어두운 곳이 많으면 = 외곽선 위 → 검정, 아니면 둘레의 밝은 색 평균).
//   Default: 점이 없을 때 왼쪽 끝에서 폭 18%(보조 45%), 세로는 그 x의 불투명 구간 가운데.
//   비율 좌표는 그림 왼쪽 위 기준 (weaponAnchors.json cartoon.grips 와 같음).
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Art
{
    public static class WeaponGrip
    {
        public const int Tol = 40, MinPx = 6, Ring = 5;
        public struct Dot { public double X, Y; public int N; public double R; }

        /// <summary>#FF00FF ±40, 그리고 그림 생성기가 내놓는 분홍빛 마젠타(파랑 120~255)까지 — 흑백 그림에는 없는 색</summary>
        public static bool IsMagenta(byte[] px, int i) => px[i + 3] >= 128 && px[i] >= 200 && px[i + 1] <= 60 && px[i + 2] >= 120 && px[i] - px[i + 1] >= 150;

        /// <summary>마젠타 픽셀 수 (테스트: 결과 그림에 0이어야 함)</summary>
        public static int CountMagenta(Img s)
        {
            int n = 0; for (int i = 0; i < s.W * s.H; i++) if (IsMagenta(s.Px, i * 4)) n++;
            return n;
        }

        /// <summary>칸 안의 마젠타 점(왼쪽부터)을 찾아 지운다. 좌표는 시트 픽셀</summary>
        public static List<Dot> FindAndErase(Img s, IRect area)
        {
            int x0 = Math.Max(0, area.X), y0 = Math.Max(0, area.Y), x1 = Math.Min(s.W, area.X + area.W), y1 = Math.Min(s.H, area.Y + area.H);
            var seen = new bool[s.W * s.H]; var dots = new List<Dot>(); var comps = new List<List<int>>();
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    int i = y * s.W + x;
                    if (seen[i] || !IsMagenta(s.Px, i * 4)) continue;
                    var comp = new List<int>(); var st = new Stack<int>(); st.Push(i); seen[i] = true;
                    while (st.Count > 0)
                    {
                        var c = st.Pop(); comp.Add(c); int cx = c % s.W, cy = c / s.W;
                        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = cx + dx, ny = cy + dy; if (nx < x0 || ny < y0 || nx >= x1 || ny >= y1) continue;
                            int ni = ny * s.W + nx; if (seen[ni] || !IsMagenta(s.Px, ni * 4)) continue;
                            seen[ni] = true; st.Push(ni);
                        }
                    }
                    if (comp.Count >= MinPx) comps.Add(comp);
                }
            foreach (var comp in comps)
            {
                double sx = 0, sy = 0; foreach (var c in comp) { sx += c % s.W + 0.5; sy += c / s.W + 0.5; }
                var d = new Dot { X = sx / comp.Count, Y = sy / comp.Count, N = comp.Count, R = Math.Sqrt(comp.Count / Math.PI) };
                Erase(s, d);
                dots.Add(d);
            }
            return dots.OrderBy(d => d.X).ToList();
        }

        static bool Dark(byte[] px, int i) => px[i + 3] >= 128 && px[i] + px[i + 1] + px[i + 2] < 3 * 90;

        static void Erase(Img s, Dot d)
        {
            // 둘러보기: 고리 바깥 반지름에서 24방향
            double look = d.R + Ring + 3; int dark = 0, light = 0; double lr = 0, lg = 0, lb = 0;
            for (int k = 0; k < 24; k++)
            {
                var a = k * Math.PI * 2 / 24; int x = (int)(d.X + Math.Cos(a) * look), y = (int)(d.Y + Math.Sin(a) * look);
                if (x < 0 || y < 0 || x >= s.W || y >= s.H) continue;
                int i = (y * s.W + x) * 4; if (s.Px[i + 3] < 128) continue;
                if (Dark(s.Px, i)) dark++; else { light++; lr += s.Px[i]; lg += s.Px[i + 1]; lb += s.Px[i + 2]; }
            }
            var onLine = dark > light * 1.2;
            byte r = onLine ? (byte)20 : (byte)(light > 0 ? lr / light : 255), g = onLine ? (byte)20 : (byte)(light > 0 ? lg / light : 255), b = onLine ? (byte)20 : (byte)(light > 0 ? lb / light : 255);
            double rad = d.R + Ring; int xa = (int)Math.Floor(d.X - rad - 1), xb = (int)Math.Ceiling(d.X + rad + 1), ya = (int)Math.Floor(d.Y - rad - 1), yb = (int)Math.Ceiling(d.Y + rad + 1);
            for (int y = Math.Max(0, ya); y < Math.Min(s.H, yb); y++)
                for (int x = Math.Max(0, xa); x < Math.Min(s.W, xb); x++)
                {
                    double dx = x + 0.5 - d.X, dy = y + 0.5 - d.Y; if (dx * dx + dy * dy > rad * rad) continue;
                    int i = (y * s.W + x) * 4; if (s.Px[i + 3] < 16) continue;
                    s.Px[i] = r; s.Px[i + 1] = g; s.Px[i + 2] = b; s.Px[i + 3] = 255;
                }
        }

        /// <summary>그 x 비율 세로줄의 불투명 구간 가운데 (비율). 없으면 0.5</summary>
        public static double MidY(Img img, double fx)
        {
            int x = Math.Max(0, Math.Min(img.W - 1, (int)(fx * img.W)));
            for (int dx = 0; dx < img.W; dx++)
                foreach (var xx in new[] { x - dx, x + dx })
                {
                    if (xx < 0 || xx >= img.W) continue;
                    int top = -1, bot = -1;
                    for (int y = 0; y < img.H; y++) if (img.A(xx, y) >= 128) { if (top < 0) top = y; bot = y; }
                    if (top >= 0) return (top + bot + 1) / 2.0 / img.H;
                }
            return 0.5;
        }
        /// <summary>그림 안 불투명 x 범위 (비율)</summary>
        public static (double l, double r) SpanX(Img img)
        {
            int l = img.W, r = -1;
            for (int y = 0; y < img.H; y++) for (int x = 0; x < img.W; x++) if (img.A(x, y) >= 128) { if (x < l) l = x; if (x > r) r = x; }
            return r < 0 ? (0, 1) : (l / (double)img.W, (r + 1) / (double)img.W);
        }
        /// <summary>점이 없을 때: 왼쪽 끝에서 폭의 frac</summary>
        public static (double x, double y) Default(Img img, double frac)
        {
            var (l, r) = SpanX(img); var x = l + (r - l) * frac;
            return (Math.Round(x, 4), Math.Round(MidY(img, x), 4));
        }
        /// <summary>끝 = 오른쪽 끝 3% 안쪽의 세로 가운데</summary>
        public static (double x, double y) Tip(Img img)
        {
            var (l, r) = SpanX(img); var x = r - (r - l) * 0.03;
            return (Math.Round(x, 4), Math.Round(MidY(img, x), 4));
        }
    }
}
