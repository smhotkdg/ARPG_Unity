// u0.18.0 스킬 오브젝트 잉크 그림 (코드 그림): 흰 몸 + 검은 펜 테 + 회색 빗금. 색은 Game/InkTint가 원소 색으로 물들인다.
// 키 = ifx_<종류>. 그림 시트(ArtSource/cartoon/fx)가 생기면 Art/Overrides/ifx_<종류>.png가 먼저 쓰인다.
using System;

namespace Game.Art
{
    public static class InkFxArt
    {
        public static readonly string[] KEYS = { "ifx_tornado", "ifx_cloud", "ifx_orb", "ifx_puddle", "ifx_locust", "ifx_wave", "ifx_beam", "ifx_prism", "ifx_void", "ifx_dynamite", "ifx_gust", "ifx_pillar", "ifx_ice", "ifx_meteor" };

        /// <summary>(그림, 피벗 x, 피벗 y) — 모르는 키는 null</summary>
        public static (Img img, double px, double py)? Get(string key, int seed)
        {
            switch (key)
            {
                case "ifx_tornado": return (Tornado(160, 200, seed), 0.5, 0.92);
                case "ifx_cloud": return (Cloud(224, 128, seed), 0.5, 0.5);
                case "ifx_orb": return (Orb(64), 0.5, 0.5);
                case "ifx_puddle": return (Puddle(224, 112, seed), 0.5, 0.5);
                case "ifx_locust": return (Locust(40, 28), 0.5, 0.5);
                case "ifx_wave": return (Wave(192, 96, seed), 0.5, 0.5);
                case "ifx_beam": return (Beam(256, 40), 0.0, 0.5);
                case "ifx_prism": return (Prism(72, 112), 0.5, 0.85);
                case "ifx_void": return (Void(128, seed), 0.5, 0.5);
                case "ifx_dynamite": return (Dynamite(40, 72), 0.5, 0.9);
                case "ifx_gust": return (Gust(128, 64, seed), 0.5, 0.5);
                case "ifx_pillar": return (Pillar(80, 200, seed), 0.5, 0.95);
                case "ifx_ice": return (Ice(96, 80, seed), 0.5, 0.8);
                case "ifx_meteor": return (Meteor(96, seed), 0.5, 0.5);
            }
            return null;
        }

        // ---------------------------------------------------------------- 붓
        static void Put(Img o, int x, int y, byte v, byte a)
        {
            if (x < 0 || y < 0 || x >= o.W || y >= o.H) return;
            var i = (y * o.W + x) * 4;
            if (o.Px[i + 3] > 0 && o.Px[i] <= v && o.Px[i + 3] >= a) return;   // 진한 쪽이 이긴다
            o.Px[i] = o.Px[i + 1] = o.Px[i + 2] = v; o.Px[i + 3] = Math.Max(a, o.Px[i + 3]);
        }
        static void Dot(Img o, double x, double y, double r, byte v, byte a = 255)
        {
            int x0 = (int)Math.Floor(x - r), x1 = (int)Math.Ceiling(x + r), y0 = (int)Math.Floor(y - r), y1 = (int)Math.Ceiling(y + r);
            for (int yy = y0; yy <= y1; yy++) for (int xx = x0; xx <= x1; xx++)
                    if ((xx + 0.5 - x) * (xx + 0.5 - x) + (yy + 0.5 - y) * (yy + 0.5 - y) <= r * r) Put(o, xx, yy, v, a);
        }
        static void Line(Img o, double x0, double y0, double x1, double y1, double w, byte v, byte a = 255) => InkArt.Line(o, x0, y0, x1, y1, w, v, a);
        /// <summary>흰 속 + 검은 테 타원 (테 두께 t)</summary>
        static void Blob(Img o, double cx, double cy, double rx, double ry, double t = 3)
        {
            for (int y = 0; y < o.H; y++) for (int x = 0; x < o.W; x++)
                {
                    double dx = (x + 0.5 - cx) / rx, dy = (y + 0.5 - cy) / ry, d = dx * dx + dy * dy;
                    if (d > 1) continue;
                    var edge = 1 - t / Math.Min(rx, ry);
                    var i = (y * o.W + x) * 4;
                    if (d > edge * edge) { o.Px[i] = o.Px[i + 1] = o.Px[i + 2] = 18; o.Px[i + 3] = 255; }
                    else if (o.Px[i + 3] == 0 || o.Px[i] > 18) { o.Px[i] = o.Px[i + 1] = o.Px[i + 2] = 255; o.Px[i + 3] = 255; }
                }
        }
        static void Ring(Img o, double cx, double cy, double rx, double ry, double w, byte v, double a0 = 0, double a1 = Math.PI * 2, byte a = 255)
        {
            var n = (int)(Math.Max(rx, ry) * Math.Abs(a1 - a0) * 1.5) + 8;
            for (int k = 0; k <= n; k++) { var t = a0 + (a1 - a0) * k / n; Dot(o, cx + Math.Cos(t) * rx, cy + Math.Sin(t) * ry, w / 2, v, a); }
        }
        static double Rnd(ref uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xffffff) / (double)0x1000000; }

        // ---------------------------------------------------------------- 그림
        /// <summary>회오리: 위가 넓은 깔때기, 흰 소용돌이 띠 + 검은 테 + 회색 속 줄</summary>
        public static Img Tornado(int w, int h, int seed)
        {
            var o = new Img(w, h); uint s = (uint)seed | 1;
            int bands = 9;
            for (int k = 0; k < bands; k++)
            {
                var t = k / (double)(bands - 1);           // 0 위 → 1 아래
                var cy = 14 + t * (h - 30);
                var rx = (w / 2.0 - 8) * (1 - t * 0.78); var ry = Math.Max(4, rx * 0.22);
                var cx = w / 2.0 + Math.Sin(t * 5 + seed % 7) * 8 * t;
                Ring(o, cx, cy, rx + 2, ry + 2, 7, 18);
                Ring(o, cx, cy, rx, ry, 5, 255);
                if (k % 2 == 0) Ring(o, cx, cy, rx * 0.6, ry * 0.6, 2.2, 120, 0.3, 2.6);
            }
            for (int i = 0; i < 6; i++) { var y = 20 + Rnd(ref s) * (h - 50); var x = w / 2.0 + (Rnd(ref s) - 0.5) * w * 0.7 * (1 - y / h); Line(o, x - 10, y, x + 10, y - 3, 2.2, 18); }
            return o;
        }
        /// <summary>구름: 둥근 덩어리 다섯 + 아래 평평한 바닥선 + 회색 빗금</summary>
        public static Img Cloud(int w, int h, int seed)
        {
            var o = new Img(w, h); uint s = (uint)seed | 1;
            double[,] c = { { 0.28, 0.6, 0.22 }, { 0.45, 0.42, 0.28 }, { 0.65, 0.45, 0.25 }, { 0.8, 0.62, 0.18 }, { 0.5, 0.66, 0.24 } };
            for (int i = 0; i < 5; i++) Blob(o, c[i, 0] * w, c[i, 1] * h, c[i, 2] * w, c[i, 2] * w * 0.85, 3.5);
            for (int i = 0; i < 5; i++) { var cx = c[i, 0] * w; var cy = c[i, 1] * h; var r = c[i, 2] * w; Ring(o, cx, cy, r - 6, (r - 6) * 0.85, 2, 150, Math.PI * 0.15, Math.PI * 0.85); }
            for (int i = 0; i < 9; i++) { var x = w * (0.25 + Rnd(ref s) * 0.5); var y = h * (0.62 + Rnd(ref s) * 0.12); Line(o, x, y, x + 8, y + 6, 1.8, 120); }
            return o;
        }
        public static Img Orb(int size)
        {
            var o = new Img(size, size); double c = size / 2.0;
            Blob(o, c, c, c - 2, c - 2, 3.5);
            Ring(o, c - c * 0.25, c - c * 0.25, c * 0.22, c * 0.22, 2, 140, Math.PI, Math.PI * 1.6);
            Dot(o, c + c * 0.25, c + c * 0.2, 2.2, 18);
            return o;
        }
        /// <summary>웅덩이: 울퉁불퉁 납작한 얼룩 + 물결 원 두 개</summary>
        public static Img Puddle(int w, int h, int seed)
        {
            var o = new Img(w, h); uint s = (uint)seed | 1;
            Blob(o, w * 0.5, h * 0.5, w * 0.46, h * 0.42, 3.5);
            Blob(o, w * 0.22, h * 0.58, w * 0.16, h * 0.3, 3.5);
            Blob(o, w * 0.76, h * 0.42, w * 0.18, h * 0.3, 3.5);
            Blob(o, w * 0.5, h * 0.5, w * 0.44, h * 0.38, 0.1);   // 이음매 지우기
            Ring(o, w * 0.45, h * 0.5, w * 0.16, h * 0.16, 2, 130);
            Ring(o, w * 0.62, h * 0.45, w * 0.08, h * 0.08, 2, 130);
            for (int i = 0; i < 5; i++) { var x = w * (0.2 + Rnd(ref s) * 0.6); var y = h * (0.3 + Rnd(ref s) * 0.4); Line(o, x, y, x + 10, y, 1.6, 170); }
            return o;
        }
        /// <summary>메뚜기 한 마리: 검은 몸 + 흰 날개 둘</summary>
        public static Img Locust(int w, int h)
        {
            var o = new Img(w, h);
            Blob(o, w * 0.32, h * 0.35, w * 0.2, h * 0.24, 2);
            Blob(o, w * 0.62, h * 0.35, w * 0.2, h * 0.24, 2);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    double dx = (x + 0.5 - w * 0.5) / (w * 0.4), dy = (y + 0.5 - h * 0.65) / (h * 0.2);
                    if (dx * dx + dy * dy <= 1) Put(o, x, y, 18, 255);
                }
            Line(o, w * 0.85, h * 0.6, w * 0.98, h * 0.35, 1.5, 18);
            return o;
        }
        /// <summary>물결: 말려 오르는 물마루 세 겹 (오른쪽이 앞)</summary>
        public static Img Wave(int w, int h, int seed)
        {
            var o = new Img(w, h);
            for (int k = 0; k < 3; k++)
            {
                var ox = k * w * 0.12; var top = h * (0.2 + k * 0.15);
                for (double t = 0; t <= 1; t += 0.004)
                {
                    var x = ox + t * (w * 0.75); var y = h - 8 - Math.Sin(t * Math.PI * 0.9) * (h - 8 - top);
                    Dot(o, x, y, 6, 18); Dot(o, x, y + 6, 6, 255);
                }
                Ring(o, ox + w * 0.75, top + 14, 12, 12, 4, 18, -Math.PI / 2, Math.PI * 0.8);
            }
            for (int y = (int)(h * 0.6); y < h - 6; y += 6) Line(o, w * 0.05, y, w * 0.7, y, 1.4, 150);
            return o;
        }
        /// <summary>광선: 흰 띠 + 검은 위아래 선 + 가운데 회색 줄 (왼쪽이 시작)</summary>
        public static Img Beam(int w, int h)
        {
            var o = new Img(w, h);
            for (int y = 4; y < h - 4; y++) for (int x = 0; x < w; x++) Put(o, x, y, 255, (byte)(x > w - 24 ? 255 * (w - x) / 24 : 255));
            Line(o, 0, 3, w - 12, 3, 3, 18); Line(o, 0, h - 4, w - 12, h - 4, 3, 18);
            Line(o, 0, h / 2.0, w - 30, h / 2.0, 2, 150);
            return o;
        }
        public static Img Prism(int w, int h)
        {
            var o = new Img(w, h);
            double cx = w / 2.0, top = 6, mid = h * 0.45, bot = h - 6;
            for (int y = 0; y < h; y++)
            {
                var hw = y < mid ? (y - top) / (mid - top) * (w / 2.0 - 6) : (bot - y) / (bot - mid) * (w / 2.0 - 6);
                for (int x = 0; x < w; x++) if (Math.Abs(x + 0.5 - cx) <= hw) Put(o, x, y, 255, 255);
            }
            Line(o, cx, top, 6, mid, 3.5, 18); Line(o, cx, top, w - 6, mid, 3.5, 18); Line(o, 6, mid, cx, bot, 3.5, 18); Line(o, w - 6, mid, cx, bot, 3.5, 18);
            Line(o, cx, top, cx, bot, 2, 140); Line(o, 6, mid, w - 6, mid, 2, 140);
            return o;
        }
        /// <summary>공허: 검은 원 + 흰 소용돌이 팔 셋</summary>
        public static Img Void(int size, int seed)
        {
            var o = new Img(size, size); double c = size / 2.0;
            Dot(o, c, c, c - 4, 255); Dot(o, c, c, c - 8, 18);
            for (int arm = 0; arm < 3; arm++)
                for (double t = 0; t < 1; t += 0.005)
                {
                    var a = arm * Math.PI * 2 / 3 + t * 4.2; var r = (c - 10) * t;
                    Dot(o, c + Math.Cos(a) * r, c + Math.Sin(a) * r, 1 + 2.5 * t, 235);
                }
            return o;
        }
        public static Img Dynamite(int w, int h)
        {
            var o = new Img(w, h);
            for (int y = (int)(h * 0.3); y < h - 3; y++) for (int x = 6; x < w - 6; x++) Put(o, x, y, (byte)(x < 10 || x > w - 11 || y > h - 6 ? 18 : 255), 255);
            Line(o, 6, h * 0.3, w - 6, h * 0.3, 3, 18); Line(o, 8, h * 0.55, w - 8, h * 0.55, 2, 18); Line(o, 8, h * 0.75, w - 8, h * 0.75, 2, 18);
            for (double t = 0; t < 1; t += 0.02) Dot(o, w / 2.0 + Math.Sin(t * 6) * 6, h * 0.3 - t * h * 0.24, 1.6, 18);
            Dot(o, w / 2.0 + Math.Sin(6) * 6, h * 0.06, 4, 255); Ring(o, w / 2.0 + Math.Sin(6) * 6, h * 0.06, 4, 4, 1.5, 18);
            return o;
        }
        /// <summary>돌풍: 회색 바람 줄 세 개 (끝이 말린다)</summary>
        public static Img Gust(int w, int h, int seed)
        {
            var o = new Img(w, h);
            for (int k = 0; k < 3; k++)
            {
                var y = h * (0.25 + k * 0.25); var x0 = w * (0.05 + (k % 2) * 0.12); var x1 = w * (0.7 + k * 0.08);
                Line(o, x0, y, x1, y, 3.2, (byte)(k == 1 ? 18 : 90));
                Ring(o, x1, y - 7, 7, 7, 3, (byte)(k == 1 ? 18 : 90), Math.PI / 2, Math.PI * 2.1);
            }
            return o;
        }
        /// <summary>불기둥: 위로 솟는 혀 모양 불꽃 + 검은 테</summary>
        public static Img Pillar(int w, int h, int seed)
        {
            var o = new Img(w, h); uint s = (uint)seed | 1;
            for (int y = 0; y < h; y++)
            {
                var t = y / (double)h; var hw = (w / 2.0 - 6) * (0.35 + 0.65 * t) * (1 + 0.15 * Math.Sin(t * 14 + seed));
                for (int x = 0; x < w; x++)
                {
                    var d = Math.Abs(x + 0.5 - w / 2.0);
                    if (d <= hw) Put(o, x, y, (byte)(d > hw - 3.5 ? 18 : 255), 255);
                }
            }
            for (int i = 0; i < 7; i++) { var y = h * (0.15 + Rnd(ref s) * 0.75); var x = w / 2.0 + (Rnd(ref s) - 0.5) * w * 0.35; Line(o, x, y, x + 3, y - 16, 2, 130); }
            return o;
        }
        public static Img Ice(int w, int h, int seed)
        {
            var o = new Img(w, h); uint s = (uint)seed | 1;
            for (int k = 0; k < 4; k++)
            {
                var bx = w * (0.2 + k * 0.2); var tw = 9 + Rnd(ref s) * 6; var th = h * (0.45 + Rnd(ref s) * 0.45); var lean = (Rnd(ref s) - 0.5) * 16;
                for (int y = 0; y < h; y++)
                {
                    var t = (h - 4 - y) / th; if (t < 0 || t > 1) continue;
                    var hw = tw * (1 - t); var cx = bx + lean * t;
                    for (int x = 0; x < w; x++) { var d = Math.Abs(x + 0.5 - cx); if (d <= hw) Put(o, x, y, (byte)(d > hw - 3 ? 18 : 255), 255); }
                }
            }
            return o;
        }
        public static Img Meteor(int size, int seed)
        {
            var o = new Img(size, size); double c = size / 2.0;
            for (int k = 0; k < 5; k++) Line(o, c - 4 - k * 6, c - 4 - k * 8, c - 30 - k * 4, c - 40 - k * 2, 3, 120);
            Blob(o, c + 8, c + 8, c * 0.45, c * 0.42, 3.5);
            Dot(o, c + 2, c + 4, 4, 140); Dot(o, c + 16, c + 14, 3, 140);
            return o;
        }
    }
}
