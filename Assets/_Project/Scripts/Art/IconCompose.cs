// u0.17.2 아이템 아이콘 합성 (엔진 비의존 — 게임·테스트가 같이 쓴다).
//   Fit: 그림을 칸(W×H) 안 가운데에 비율 그대로 · Weapon: 무기 그림(손잡이 왼쪽, 끝 오른쪽)을 칸 모양에 맞게 돌려서(세로 칸 = 끝이 위, 그 밖 = 대각선)
//   Tablet: 석판 + 문양(펜 선을 등급 색으로) · Outline: 그림 둘레에 등급 색 테두리.
using System;

namespace Game.Art
{
    public static class IconCompose
    {
        /// <summary>src를 W×H 캔버스 가운데에 비율 그대로 (안쪽 여백 pad 비율)</summary>
        public static Img Fit(Img src, int W, int H, double pad = 0.08)
        {
            var o = new Img(W, H);
            if (src == null || src.W == 0 || src.H == 0) return o;
            double bw = W * (1 - pad * 2), bh = H * (1 - pad * 2);
            var k = Math.Min(bw / src.W, bh / src.H);
            int w = Math.Max(1, (int)Math.Round(src.W * k)), h = Math.Max(1, (int)Math.Round(src.H * k));
            Over(o, CartoonSheet.Resize(src, w, h), (W - w) / 2, (H - h) / 2);
            return o;
        }

        /// <summary>src를 dst의 (x,y)에 알파 섞어 올린다</summary>
        public static void Over(Img dst, Img src, int x, int y)
        {
            for (int sy = 0; sy < src.H; sy++)
            {
                var dy = y + sy; if (dy < 0 || dy >= dst.H) continue;
                for (int sx = 0; sx < src.W; sx++)
                {
                    var dx = x + sx; if (dx < 0 || dx >= dst.W) continue;
                    int si = (sy * src.W + sx) * 4, di = (dy * dst.W + dx) * 4;
                    double sa = src.Px[si + 3] / 255.0; if (sa <= 0) continue;
                    double da = dst.Px[di + 3] / 255.0, oa = sa + da * (1 - sa);
                    for (int c = 0; c < 3; c++) dst.Px[di + c] = (byte)Math.Round((src.Px[si + c] * sa + dst.Px[di + c] * da * (1 - sa)) / oa);
                    dst.Px[di + 3] = (byte)Math.Round(oa * 255);
                }
            }
        }

        /// <summary>각도(도, 반시계 +)만큼 돌린 새 그림 (쌍선형, 둘레를 넓힌다)</summary>
        public static Img Rotate(Img s, double deg)
        {
            double r = deg * Math.PI / 180, c = Math.Cos(r), sn = Math.Sin(r);
            int W = (int)Math.Ceiling(Math.Abs(s.W * c) + Math.Abs(s.H * sn)), H = (int)Math.Ceiling(Math.Abs(s.W * sn) + Math.Abs(s.H * c));
            var o = new Img(W, H);
            double cx = s.W / 2.0, cy = s.H / 2.0, ox = W / 2.0, oy = H / 2.0;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    // 화면 y는 아래로 → 반시계 회전의 역변환
                    double dx = x + 0.5 - ox, dy = y + 0.5 - oy;
                    double fx = dx * c - dy * sn + cx - 0.5, fy = dx * sn + dy * c + cy - 0.5;
                    if (fx < -1 || fy < -1 || fx > s.W || fy > s.H) continue;
                    int ix = (int)Math.Floor(fx), iy = (int)Math.Floor(fy); double tx = fx - ix, ty = fy - iy;
                    double R = 0, G = 0, B = 0, A = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        int px = ix + (k & 1), py = iy + (k >> 1);
                        if (px < 0 || py < 0 || px >= s.W || py >= s.H) continue;
                        double kw = ((k & 1) == 1 ? tx : 1 - tx) * ((k >> 1) == 1 ? ty : 1 - ty);
                        var i = (py * s.W + px) * 4; double a = s.Px[i + 3] * kw;
                        R += s.Px[i] * a; G += s.Px[i + 1] * a; B += s.Px[i + 2] * a; A += a;
                    }
                    if (A <= 0) continue;
                    var oi = (y * W + x) * 4;
                    o.Px[oi] = (byte)Math.Round(R / A); o.Px[oi + 1] = (byte)Math.Round(G / A); o.Px[oi + 2] = (byte)Math.Round(B / A); o.Px[oi + 3] = (byte)Math.Min(255, Math.Round(A));
                }
            return o;
        }

        /// <summary>무기 칸 각도: 세로로 긴 칸(높이 ≥ 폭×2) = 끝이 위(90°), 그 밖 = 대각선(칸 대각선 각도)</summary>
        public static double WeaponAngle(int cellsW, int cellsH) => cellsH >= cellsW * 2 ? 90 : Math.Atan2(cellsH, cellsW) * 180 / Math.PI;

        /// <summary>무기 그림(수평, 끝이 오른쪽)을 칸(W×H px, 칸 수 cw×ch)에 맞게 돌려 넣는다</summary>
        public static Img Weapon(Img wpn, int W, int H, int cw, int ch, double pad = 0.06) => Fit(Rotate(wpn, WeaponAngle(cw, ch)), W, H, pad);

        /// <summary>석판 + 문양: 문양의 펜 선(어두운 픽셀)을 ink 색으로 바꿔 석판 가운데(약간 위)에 glyphScale 크기로 얹는다</summary>
        public static Img Tablet(Img stone, Img glyph, byte[] ink, int W, int H, double glyphScale = 0.52)
        {
            var o = Fit(stone, W, H, 0.06);
            if (glyph == null) return o;
            var g = glyph.Copy();
            for (int i = 0; i < g.Px.Length; i += 4)
            {
                if (g.Px[i + 3] == 0) continue;
                // 어두운 선은 등급 색, 밝은 면은 그대로(흰 바탕은 석판과 겹치지 않게 투명)
                var lum = (g.Px[i] + g.Px[i + 1] + g.Px[i + 2]) / 3.0;
                if (lum < 140) { g.Px[i] = ink[0]; g.Px[i + 1] = ink[1]; g.Px[i + 2] = ink[2]; }
                else g.Px[i + 3] = (byte)(g.Px[i + 3] * Math.Max(0, (200 - lum) / 60.0));
            }
            var k = Math.Min(W * glyphScale / g.W, H * glyphScale / g.H);
            int w = Math.Max(1, (int)Math.Round(g.W * k)), h = Math.Max(1, (int)Math.Round(g.H * k));
            Over(o, CartoonSheet.Resize(g, w, h), (W - w) / 2, (int)Math.Round(H * 0.52 - h / 2.0));
            return o;
        }

        /// <summary>그림 둘레(투명한 곳 중 불투명 픽셀에서 r px 안)에 색 테두리 — 등급 테두리</summary>
        public static Img Outline(Img s, int r, byte[] rgb, byte alpha = 255)
        {
            var o = new Img(s.W, s.H);
            var solid = new bool[s.W * s.H];
            for (int i = 0; i < solid.Length; i++) solid[i] = s.Px[i * 4 + 3] >= 96;
            // 가로 → 세로 거리(체비셰프 근사 대신 원판): 원판 오프셋 목록
            var offs = new System.Collections.Generic.List<(int, int)>();
            for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++) if (dx * dx + dy * dy <= r * r + r) offs.Add((dx, dy));
            for (int y = 0; y < s.H; y++)
                for (int x = 0; x < s.W; x++)
                {
                    if (solid[y * s.W + x]) continue;
                    bool near = false;
                    foreach (var (dx, dy) in offs)
                    {
                        int xx = x + dx, yy = y + dy;
                        if (xx < 0 || yy < 0 || xx >= s.W || yy >= s.H) continue;
                        if (solid[yy * s.W + xx]) { near = true; break; }
                    }
                    if (!near) continue;
                    var i = (y * s.W + x) * 4; o.Px[i] = rgb[0]; o.Px[i + 1] = rgb[1]; o.Px[i + 2] = rgb[2]; o.Px[i + 3] = alpha;
                }
            Over(o, s, 0, 0);
            return o;
        }

        /// <summary>불투명 픽셀 수 (테스트·확인용)</summary>
        public static int Opaque(Img s, int cut = 16) { int n = 0; for (int i = 3; i < s.Px.Length; i += 4) if (s.Px[i] >= cut) n++; return n; }
    }
}
