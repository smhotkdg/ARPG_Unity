// view/textures.ts 이식 — 코드로 그리는 플레이스홀더 그림(타일·이펙트·캐릭터·바이옴·파괴 오브젝트·주먹).
// 같은 키·같은 크기·같은 그리기 명령. 피벗(원점)은 쓰는 쪽이 웹과 같은 값으로 정한다(Pivots).
using System;
using System.Collections.Generic;

namespace Game.Art
{
    public class TexDef { public string Key; public int W, H; public Action<Canvas> Draw; public double PivotX = 0.5, PivotY = 0.5; }

    public static class Textures
    {
        public const int TILE_W = 64, TILE_H = 32;
        public const int CHAR_W = 72, CHAR_H = 96, CHAR_FOOT = 90;
        public const int WALL_H = 30;
        public const int BRK_W = 48, BRK_H = 60, BRK_FOOT = 54;

        static readonly Dictionary<string, TexDef> defs = new Dictionary<string, TexDef>();
        static readonly object gate = new object();

        static void Bake(string key, int w, int h, Action<Canvas> draw, double px = 0.5, double py = 0.5) => defs[key] = new TexDef { Key = key, W = w, H = h, Draw = draw, PivotX = px, PivotY = py };
        static void Poly(Canvas g, params double[] p) => g.FillPoly(p);

        public static TexDef Get(string key) { lock (gate) { if (defs.Count == 0) Generate(); return defs.TryGetValue(key, out var d) ? d : null; } }
        public static IEnumerable<string> Keys { get { lock (gate) { if (defs.Count == 0) Generate(); return new List<string>(defs.Keys); } } }
        public static Canvas Render(TexDef d) { var c = new Canvas(d.W, d.H); d.Draw(c); return c; }

        static void Generate()
        {
            // ---- 타일 ----
            uint[] floorColors = { 0x3a3a33, 0x36362f, 0x3e3c34, 0x34322d };
            for (int i = 0; i < floorColors.Length; i++)
            {
                var c = floorColors[i]; var ii = i;
                Bake($"floor{i}", TILE_W, TILE_H, g =>
                {
                    g.FillStyle(c); g.Diamond(TILE_W / 2.0, TILE_H / 2.0, TILE_W, TILE_H);
                    g.FillStyle(0x000000, 0.18); g.Diamond(TILE_W / 2.0, TILE_H / 2.0 + 1, TILE_W - 4, TILE_H - 4);
                    g.FillStyle(c, 1); g.Diamond(TILE_W / 2.0, TILE_H / 2.0, TILE_W - 6, TILE_H - 5);
                    g.FillStyle(ii % 2 == 1 ? 0x4a4a36u : 0x2d2c27u, 0.6);
                    g.FillEllipse(18 + ii * 7, 14 + (ii % 3) * 2, 8, 3);
                    g.FillStyle(0x56603a, 0.45); g.FillEllipse(40 - ii * 3, 18, 6, 2);
                });
            }
            Bake("wall", TILE_W, TILE_H + WALL_H, g =>
            {
                const int top = 16;
                g.FillStyle(0x1f1d24); Poly(g, 0, top, 32, top + 16, 32, top + 16 + WALL_H, 0, top + WALL_H);
                g.FillStyle(0x2b2833); Poly(g, 64, top, 32, top + 16, 32, top + 16 + WALL_H, 64, top + WALL_H);
                g.FillStyle(0x4a4656); g.Diamond(32, top, TILE_W, TILE_H);
                g.FillStyle(0x57536a); g.Diamond(32, top, TILE_W - 10, TILE_H - 6);
                g.LineStyle(1, 0x16141a, 0.8);
                g.LineBetween(8, top + 14, 8, top + 14 + 18); g.LineBetween(46, top + 22, 46, top + 22 + 20);
            }, 0.5, 46.0 / 62);
            Bake("shadow", 48, 20, g => { g.FillStyle(0x000000, 0.38); g.FillEllipse(24, 10, 46, 18); });
            Bake("px", 4, 4, g => { g.FillStyle(0xffffff); g.FillRect(0, 0, 4, 4); });
            Bake("shard", 6, 6, g => { g.FillStyle(0xffffff); Poly(g, 0, 2, 3, 0, 6, 3, 2, 6); });
            Bake("spark", 16, 16, g =>
            {
                g.FillStyle(0xffffff, 0.25); g.FillCircle(8, 8, 8);
                g.FillStyle(0xffffff, 0.6); g.FillCircle(8, 8, 5);
                g.FillStyle(0xffffff, 1); g.FillCircle(8, 8, 2.5);
            });
            Bake("ring", 128, 64, g => { g.LineStyle(4, 0xffffff, 1); g.StrokeEllipse(64, 32, 120, 58); });
            Bake("disc", 128, 64, g => { g.FillStyle(0xffffff, 1); g.FillEllipse(64, 32, 128, 64); });
            Bake("beam", 28, 260, g =>
            {
                for (int i = 0; i < 260; i += 2)
                {
                    var a = Math.Pow(i / 260.0, 1.6) * 0.75;
                    g.FillStyle(0xffffff, a); g.FillRect(6, i, 16, 2);
                    g.FillStyle(0xffffff, a * 0.35); g.FillRect(0, i, 28, 2);
                }
            }, 0.5, 1);
            Bake("arrow", 24, 6, g =>
            {
                g.FillStyle(0xcfc6a8); g.FillRect(0, 2, 18, 2);
                g.FillStyle(0xeeeeee); Poly(g, 18, 0, 24, 3, 18, 6);
                g.FillStyle(0x8a5a3a); g.FillRect(0, 0, 4, 6);
            });
            Bake("player_arrow", 34, 8, g =>
            {
                g.FillStyle(0xfff4d8); g.FillRect(0, 3, 26, 2);
                g.FillStyle(0xffffff); Poly(g, 26, 0, 34, 4, 26, 8);
                g.FillStyle(0x9fd0ff); g.FillRect(0, 1, 6, 2); g.FillRect(0, 5, 6, 2);
            });
            Bake("bullet", 30, 6, g =>
            {
                for (int i = 0; i < 24; i++) { g.FillStyle(0xffe8a0, (i / 24.0) * 0.8); g.FillRect(i, 2, 1, 2); }
                g.FillStyle(0xffffff); g.FillRect(24, 1, 6, 4);
            });
            Bake("axe", 26, 26, g =>
            {
                g.FillStyle(0x6a4a2a); g.FillRect(11, 4, 4, 20);
                g.FillStyle(0xd8dde4); Poly(g, 13, 2, 25, 6, 25, 16, 13, 12);
                g.FillStyle(0xffffff, 0.7); Poly(g, 24, 7, 25, 15, 22, 12);
            });
            Bake("trap", 40, 22, g =>
            {
                g.LineStyle(2, 0x8a7040); g.StrokeEllipse(20, 11, 36, 18);
                g.FillStyle(0xc8c0a8);
                for (int i = 0; i < 8; i++) { var a = (i / 8.0) * Math.PI * 2; double x = 20 + Math.Cos(a) * 14, y = 11 + Math.Sin(a) * 7; Poly(g, x - 2, y + 2, x + 2, y + 2, x, y - 5); }
            });
            Bake("banner", 30, 64, g =>
            {
                g.FillStyle(0x5a3a1a); g.FillRect(4, 4, 3, 60);
                g.FillStyle(0xc89a20); Poly(g, 7, 6, 28, 10, 22, 20, 28, 30, 7, 30);
                g.FillStyle(0xffe08a); g.FillRect(10, 14, 8, 3);
            }, 0.15, 1);
            Bake("portal", 64, 96, g =>
            {
                g.FillStyle(0x2b6cff, 0.25); g.FillEllipse(32, 52, 60, 88);
                g.FillStyle(0x4f8dff, 0.55); g.FillEllipse(32, 52, 44, 72);
                g.FillStyle(0xbfe0ff, 0.9); g.FillEllipse(32, 52, 22, 48);
            }, 0.5, 0.92);
            Bake("fragment", 24, 24, g =>
            {
                g.FillStyle(0xd8c690); g.FillRect(4, 3, 16, 18);
                g.FillStyle(0xa58e55); g.FillRect(4, 3, 16, 3); g.FillRect(4, 18, 16, 3);
                g.FillStyle(0x5a4a2a); g.FillRect(7, 9, 10, 1); g.FillRect(7, 12, 8, 1); g.FillRect(7, 15, 9, 1);
            });
            Bake("globe", 22, 22, g =>
            {
                g.FillStyle(0xff2020, 0.25); g.FillCircle(11, 11, 11);
                g.FillStyle(0xd01818); g.FillCircle(11, 11, 7.5);
                g.FillStyle(0xff7a6a); g.FillCircle(9, 8.5, 3);
            });
            Bake("gold", 20, 12, g =>
            {
                g.FillStyle(0x8a6a10); g.FillEllipse(10, 8, 18, 7);
                g.FillStyle(0xf2c537); g.FillEllipse(8, 6, 9, 5); g.FillEllipse(13, 7, 8, 4);
            });
            // ---- 타격/스킬 이펙트 ----
            Bake("slash", 128, 128, g =>
            {
                const int N = 48;
                for (int i = 0; i <= N; i++)
                {
                    var t = i / (double)N; var a = -1.25 + t * 2.5;
                    var thick = Math.Sin(t * Math.PI);
                    g.FillStyle(0xffffff, 0.25 + thick * 0.75);
                    g.FillCircle(64 + Math.Cos(a) * 46, 64 + Math.Sin(a) * 46, 1 + thick * 9);
                }
                for (int i = 0; i <= N; i++)
                {
                    var t = i / (double)N; var a = -1.1 + t * 2.2;
                    g.FillStyle(0xffffff, 1);
                    g.FillCircle(64 + Math.Cos(a) * 50, 64 + Math.Sin(a) * 50, 0.5 + Math.Sin(t * Math.PI) * 3);
                }
            });
            Bake("glow", 64, 64, g => { for (int r = 32; r > 0; r -= 2) { g.FillStyle(0xffffff, 0.06); g.FillCircle(32, 32, r); } });
            Bake("spike", 20, 40, g =>
            {
                g.FillStyle(0x6a5a44); Poly(g, 0, 40, 10, 0, 20, 40);
                g.FillStyle(0x8a7a60); Poly(g, 10, 0, 20, 40, 12, 40);
            }, 0.5, 1);
            Bake("streak", 64, 8, g => { for (int i = 0; i < 64; i += 2) { g.FillStyle(0xffffff, (i / 64.0) * 0.9); g.FillRect(i, 2, 2, 4); } });

            // ---- 캐릭터 (발끝 = (36, 90)) ----
            const double cx = CHAR_W / 2.0, F = CHAR_FOOT;
            void C(string key, Action<Canvas> draw) => Bake(key, CHAR_W, CHAR_H, draw, 0.5, F / CHAR_H);
            C("warrior", g =>
            {
                g.FillStyle(0x5a4a32); g.FillRect(cx - 9, F - 20, 7, 20); g.FillRect(cx + 2, F - 20, 7, 20);
                g.FillStyle(0x3a2a1a); g.FillRect(cx - 10, F - 5, 9, 5); g.FillRect(cx + 1, F - 5, 9, 5);
                g.FillStyle(0xb09a68); g.FillRoundedRect(cx - 13, F - 48, 26, 30, 6);
                g.FillStyle(0x9a845a); g.FillRect(cx - 1, F - 48, 2, 26); g.FillRect(cx - 11, F - 42, 8, 6); g.FillRect(cx + 3, F - 42, 8, 6);
                g.FillStyle(0x6a4a2a); g.FillRect(cx - 13, F - 24, 26, 4);
                g.FillStyle(0x8a6a40); Poly(g, cx - 13, F - 46, cx + 13, F - 28, cx + 13, F - 25, cx - 13, F - 43);
                g.FillStyle(0xe0b48a); g.FillCircle(cx, F - 55, 8.5);
                g.FillStyle(0xe8dcb8); g.FillEllipse(cx, F - 61, 30, 8);
                g.FillStyle(0xf0e6c8); g.FillEllipse(cx, F - 66, 20, 14);
                g.FillStyle(0x9a845a); g.FillRect(cx - 10, F - 63, 20, 2);
                g.FillStyle(0xc8ccd0); Poly(g, cx + 16, F - 34, cx + 20, F - 34, cx + 22, F - 70, cx + 16, F - 66);
                g.FillStyle(0x5b3b1e); g.FillRect(cx + 15, F - 34, 6, 9);
                g.FillStyle(0x5a4a30); g.FillRect(cx - 22, F - 42, 10, 3);
                g.FillStyle(0xffc860, 0.9); g.FillRoundedRect(cx - 21, F - 40, 8, 11, 2);
                g.FillStyle(0x3a2a1a); g.FillRect(cx - 21, F - 30, 8, 2);
            });
            C("mummy_laborer", g =>
            {
                g.FillStyle(0xc8b890);
                g.FillRect(cx - 9, F - 22, 7, 22); g.FillRect(cx + 2, F - 22, 7, 22);
                g.FillRoundedRect(cx - 11, F - 48, 22, 28, 5);
                g.FillCircle(cx, F - 55, 9);
                g.FillStyle(0x9a8a66);
                for (int i = 0; i < 6; i++) g.FillRect(cx - 11, F - 46 + i * 5, 22, 1.5);
                for (int i = 0; i < 3; i++) g.FillRect(cx - 9, F - 60 + i * 4, 18, 1.5);
                g.FillStyle(0xffb040); g.FillCircle(cx - 3.5, F - 56, 1.8); g.FillCircle(cx + 3.5, F - 56, 1.8);
                g.FillStyle(0xc8b890); g.FillRect(cx + 10, F - 44, 4, 18); g.FillRect(cx - 14, F - 44, 4, 18);
                g.FillStyle(0xe0d4b0, 0.8); Poly(g, cx - 14, F - 26, cx - 18, F - 14, cx - 15, F - 14);
                g.FillStyle(0x5e4a30); g.FillRect(cx + 14, F - 62, 3, 36);
                g.FillStyle(0x7a7a72); Poly(g, cx + 4, F - 62, cx + 26, F - 66, cx + 27, F - 63, cx + 6, F - 59);
            });
            C("cursed_marksman", g =>
            {
                g.FillStyle(0x4a4a3a); g.FillRect(cx - 8, F - 20, 6, 20); g.FillRect(cx + 2, F - 20, 6, 20);
                g.FillStyle(0x6a7060); g.FillRoundedRect(cx - 11, F - 46, 22, 28, 5);
                g.FillStyle(0x50564a); g.FillRect(cx - 11, F - 24, 22, 3);
                g.FillStyle(0xa8c8b8, 0.9); g.FillCircle(cx, F - 53, 8);
                g.FillStyle(0x8a8670); g.FillEllipse(cx, F - 59, 24, 6); g.FillEllipse(cx, F - 63, 16, 10);
                g.FillStyle(0x60ffd0); g.FillCircle(cx - 3, F - 53, 1.8); g.FillCircle(cx + 3, F - 53, 1.8);
                g.FillStyle(0x5a3a20); g.FillRect(cx + 6, F - 40, 22, 4);
                g.FillStyle(0x6a6a70); g.FillRect(cx + 22, F - 41, 12, 2);
                g.FillStyle(0x60ffd0, 0.18); g.FillEllipse(cx, F - 40, 34, 52);
            });
            C("sand_jackal", g =>
            {
                g.FillStyle(0x8a6a3a); g.FillRect(cx - 14, F - 14, 4, 14); g.FillRect(cx - 6, F - 14, 4, 14); g.FillRect(cx + 6, F - 14, 4, 14); g.FillRect(cx + 13, F - 14, 4, 14);
                g.FillStyle(0xb0884a); g.FillEllipse(cx, F - 20, 36, 14);
                g.FillStyle(0xa07a40); Poly(g, cx + 14, F - 26, cx + 28, F - 30, cx + 32, F - 24, cx + 18, F - 18);
                g.FillStyle(0xb0884a); g.FillCircle(cx + 16, F - 27, 6);
                g.FillStyle(0x8a6a3a); Poly(g, cx + 12, F - 30, cx + 13, F - 42, cx + 17, F - 31); Poly(g, cx + 17, F - 31, cx + 19, F - 42, cx + 21, F - 30);
                g.FillStyle(0xffd040); g.FillCircle(cx + 19, F - 28, 1.6);
                g.FillStyle(0x8a6a3a); Poly(g, cx - 17, F - 22, cx - 28, F - 30, cx - 18, F - 18);
            });
            C("scarab_swarm", g =>
            {
                void Bug(double x, double y, double s)
                {
                    g.FillStyle(0x1e3a32); g.FillEllipse(x, y, 10 * s, 13 * s);
                    g.FillStyle(0x3a7a62); g.FillEllipse(x - 2 * s, y - 2 * s, 4 * s, 6 * s);
                    g.FillStyle(0x10201a); g.FillRect(x - 0.5, y - 6 * s, 1, 12 * s);
                    g.FillStyle(0x2a4a40); g.FillCircle(x, y - 7 * s, 2.5 * s);
                }
                Bug(cx, F - 40, 1.2); Bug(cx - 13, F - 34, 0.9); Bug(cx + 12, F - 46, 0.9); Bug(cx + 10, F - 30, 0.7); Bug(cx - 9, F - 50, 0.7);
            });
            C("shield_mummy", g =>
            {
                g.FillStyle(0xb0a07a);
                g.FillRect(cx - 10, F - 22, 8, 22); g.FillRect(cx + 2, F - 22, 8, 22);
                g.FillRoundedRect(cx - 13, F - 50, 26, 30, 5);
                g.FillCircle(cx, F - 57, 9.5);
                g.FillStyle(0x857552);
                for (int i = 0; i < 6; i++) g.FillRect(cx - 13, F - 48 + i * 5, 26, 1.5);
                for (int i = 0; i < 3; i++) g.FillRect(cx - 9, F - 62 + i * 4, 18, 1.5);
                g.FillStyle(0x6a3a20); g.FillRect(cx - 14, F - 50, 28, 4);
                g.FillStyle(0xffb040); g.FillCircle(cx - 3.5, F - 58, 1.8); g.FillCircle(cx + 3.5, F - 58, 1.8);
                g.FillStyle(0x5e4a30); g.FillRect(cx - 16, F - 46, 4, 20);
            });
            Bake("mummy_shield", 18, 26, g =>
            {
                g.FillStyle(0x3a2a18); g.FillRoundedRect(0, 0, 18, 26, 4);
                g.FillStyle(0x7a6040); g.FillRoundedRect(2, 2, 14, 22, 3);
                g.FillStyle(0xc8a860); g.FillRect(8, 3, 2, 20); g.FillRect(3, 11, 12, 2);
                g.FillStyle(0x9a845a); g.FillCircle(9, 12, 3);
            });
            Bake("guard_arc", 72, 40, g =>
            {
                g.LineStyle(3, 0x9fc8ff, 1); g.StrokeArc(36, 20, 30, -Math.PI / 3, Math.PI / 3);
                g.LineStyle(1, 0x9fc8ff, 0.6); g.StrokeArc(36, 20, 24, -Math.PI / 3, Math.PI / 3);
            });
            C("blast_scarab", g =>
            {
                g.FillStyle(0x3a1a10); g.FillEllipse(cx, F - 10, 22, 14);
                g.FillStyle(0xa04020); g.FillEllipse(cx, F - 13, 18, 11);
                g.FillStyle(0xff8030); g.FillEllipse(cx - 2, F - 16, 9, 6);
                g.FillStyle(0xffd060); g.FillCircle(cx - 2, F - 17, 2.2);
                g.FillStyle(0x1a0a06); g.FillCircle(cx + 9, F - 12, 3);
                g.FillStyle(0x2a1408); for (int i = -1; i <= 1; i++) { g.FillRect(cx - 12, F - 10 + i * 3, 4, 1.5); g.FillRect(cx + 8, F - 10 + i * 3, 4, 1.5); }
            });
            C("tomb_robber", g =>
            {
                g.FillStyle(0x3a3028); g.FillRect(cx - 7, F - 16, 5, 16); g.FillRect(cx + 2, F - 16, 5, 16);
                g.FillStyle(0x6a5038); g.FillRoundedRect(cx - 10, F - 38, 20, 24, 5);
                g.FillStyle(0xd0a070); g.FillCircle(cx, F - 45, 7.5);
                g.FillStyle(0x2a2420); g.FillRect(cx - 8, F - 45, 16, 6);
                g.FillStyle(0x4a3a2a); g.FillEllipse(cx, F - 51, 18, 6);
                g.FillStyle(0x9a7a4a); g.FillCircle(cx - 13, F - 40, 12);
                g.FillStyle(0xf2c537); g.FillCircle(cx - 15, F - 50, 3); g.FillCircle(cx - 9, F - 52, 2.5);
                g.FillStyle(0x60e0d0); g.FillRect(cx - 18, F - 47, 4, 4);
            });
            Bake("cursed_high_priest", 140, 170, g =>
            {
                const double x = 70, f = 162;
                g.FillStyle(0x2a1a38); Poly(g, x - 42, f, x + 42, f, x + 30, f - 82, x - 30, f - 82);
                g.FillStyle(0x4a2a5a); Poly(g, x - 30, f - 2, x + 30, f - 2, x + 22, f - 76, x - 22, f - 76);
                g.FillStyle(0xc9a227); for (int i = 0; i < 4; i++) g.FillRect(x - 24 + i * 2, f - 60 + i * 14, 48 - i * 4, 3);
                g.FillStyle(0x3a2a48); g.FillRoundedRect(x - 34, f - 114, 68, 42, 10);
                g.FillStyle(0xc9a227); Poly(g, x - 22, f - 140, x + 22, f - 140, x + 16, f - 96, x - 16, f - 96);
                g.FillStyle(0xe8c050); g.FillRoundedRect(x - 13, f - 134, 26, 30, 6);
                g.FillStyle(0x7d2fd0); g.FillCircle(x - 5, f - 122, 3.5); g.FillCircle(x + 5, f - 122, 3.5);
                g.FillStyle(0x3a2a10); g.FillRect(x - 5, f - 110, 10, 2);
                g.FillStyle(0xc8b890); g.FillRect(x - 46, f - 100, 10, 34); g.FillRect(x + 36, f - 100, 10, 30);
                g.FillStyle(0x8a6a20); g.FillRect(x + 42, f - 150, 5, 124);
                g.LineStyle(5, 0xe8c050); g.StrokeEllipse(x + 44, f - 158, 16, 20);
                g.FillStyle(0xe8c050); g.FillRect(x + 34, f - 148, 20, 4);
            }, 0.5, 162.0 / 170);
        }

        // ================= 바이옴 =================
        /// <summary>floor_b{idx}_{0..3} · wall_b{idx} · decor_* (bio: depths.json biome 색)</summary>
        public static void EnsureBiome(int idx, string[] floor, string wall, string wallTop, string accent)
        {
            lock (gate)
            {
                if (defs.Count == 0) Generate();
                if (defs.ContainsKey($"wall_b{idx}")) return;
                var acc = ColorUtil.Hex(accent); var wl = ColorUtil.Hex(wall); var top = ColorUtil.Hex(wallTop);
                for (int i = 0; i < floor.Length; i++)
                {
                    var c = ColorUtil.Hex(floor[i]); var ii = i;
                    Bake($"floor_b{idx}_{i}", TILE_W, TILE_H, g =>
                    {
                        g.FillStyle(c); g.Diamond(TILE_W / 2.0, TILE_H / 2.0, TILE_W, TILE_H);
                        g.FillStyle(0x000000, 0.2); g.Diamond(TILE_W / 2.0, TILE_H / 2.0 + 1, TILE_W - 4, TILE_H - 4);
                        g.FillStyle(c, 1); g.Diamond(TILE_W / 2.0, TILE_H / 2.0, TILE_W - 6, TILE_H - 5);
                        g.LineStyle(1, 0x000000, 0.18); g.LineBetween(16 + ii * 4, 10, 30 + ii * 3, 18);
                        g.FillStyle(0xffffff, 0.05); g.FillEllipse(20 + ii * 6, 12 + (ii % 2) * 4, 10, 3);
                        if (idx == 1 && ii == 2) { g.FillStyle(0x80e0e0, 0.25); g.FillEllipse(32, 17, 26, 8); }
                        if (idx == 2 && ii % 2 == 1) { g.FillStyle(0x6a9a40, 0.35); g.FillEllipse(24, 16, 12, 4); }
                        if (idx == 3 && ii == 1) { g.LineStyle(1, acc, 0.35); g.StrokeEllipse(32, 16, 14, 6); }
                    });
                }
                Bake($"wall_b{idx}", TILE_W, TILE_H + WALL_H, g =>
                {
                    const int t = 16;
                    g.FillStyle(ColorUtil.Darken(wl, 20)); Poly(g, 0, t, 32, t + 16, 32, t + 16 + WALL_H, 0, t + WALL_H);
                    g.FillStyle(wl); Poly(g, 64, t, 32, t + 16, 32, t + 16 + WALL_H, 64, t + WALL_H);
                    g.FillStyle(top); g.Diamond(32, t, TILE_W, TILE_H);
                    g.FillStyle(ColorUtil.Lighten(top, 8)); g.Diamond(32, t, TILE_W - 10, TILE_H - 6);
                    g.LineStyle(1, 0x000000, 0.5); g.LineBetween(8, t + 14, 8, t + 32); g.LineBetween(46, t + 22, 46, t + 42);
                    g.FillStyle(acc, 0.25); g.FillRect(14, t + 22, 10, 2);
                }, 0.5, 46.0 / 62);
                void D(string key, Action<Canvas> draw) { if (!defs.ContainsKey($"decor_{key}")) Bake($"decor_{key}", TILE_W, TILE_H + 40, draw, 0.5, 56.0 / 72); }
                void Base(Canvas g) { g.FillStyle(0x000000, 0.3); g.FillEllipse(32, 40 + 18, 30, 10); }
                // 장식은 키에 바이옴 번호가 없다 — 웹도 처음 만든 바이옴의 accent로 굳는다(같은 동작)
                D("sarcophagus", g => { Base(g); g.FillStyle(0x8a6a40); g.FillRoundedRect(18, 14, 28, 44, 8); g.FillStyle(0xc9a227); g.FillRoundedRect(23, 18, 18, 14, 6); g.FillStyle(0x3a2a10); g.FillRect(28, 24, 2, 2); g.FillRect(34, 24, 2, 2); });
                D("jar", g => { Base(g); g.FillStyle(0xa86a3a); g.FillEllipse(32, 42, 22, 28); g.FillStyle(0x8a5228); g.FillRect(26, 24, 12, 6); g.FillStyle(0x3a2a1a); g.FillRect(24, 40, 16, 2); });
                D("mural", g => { Base(g); g.FillStyle(0x7a6040); g.FillRect(16, 10, 32, 48); g.FillStyle(0xd08040); g.FillCircle(32, 24, 5); g.FillStyle(0x3a6a8a); g.FillRect(22, 34, 20, 3); g.FillRect(26, 42, 12, 3); });
                D("puddle", g => { g.FillStyle(0x40a0a0, 0.55); g.FillEllipse(32, 52, 40, 14); g.FillStyle(0xc0ffff, 0.4); g.FillEllipse(26, 50, 10, 3); });
                D("fallen_statue", g => { Base(g); g.FillStyle(0x5a7a7a); g.FillRoundedRect(10, 40, 44, 14, 6); g.FillStyle(0x6a8a8a); g.FillCircle(48, 40, 9); g.FillStyle(0x2a3a3a); g.FillRect(46, 38, 2, 2); });
                D("roots", g => { Base(g); g.LineStyle(4, 0x5a3a20); g.MoveTo(10, 56); g.LineTo(26, 30); g.LineTo(34, 12); g.StrokePath(); g.MoveTo(54, 54); g.LineTo(38, 34); g.StrokePath(); g.FillStyle(0x4a7a30); g.FillCircle(34, 12, 7); });
                D("vines", g => { Base(g); g.FillStyle(0x3a6a28); for (int i = 0; i < 6; i++) g.FillEllipse(20 + (i % 3) * 12, 14 + i * 7, 10, 6); g.FillStyle(0x5a3a20); g.FillRect(30, 8, 3, 50); });
                D("steps", g => { for (int i = 0; i < 4; i++) { g.FillStyle(i % 2 == 1 ? 0x4e6a3au : 0x5a7a44u); g.FillRect(12 + i * 3, 22 + i * 9, 40 - i * 6, 9); } });
                D("twisted_pillar", g => { Base(g); g.FillStyle(0x3a2a52); for (int i = 0; i < 8; i++) g.FillEllipse(32 + Math.Sin(i * 0.9) * 6, 56 - i * 6, 16, 8); g.FillStyle(acc, 0.6); g.FillCircle(32, 8, 4); });
                D("glyph_stone", g => { Base(g); g.FillStyle(0x2a1e3a); g.FillRoundedRect(20, 16, 24, 40, 4); g.LineStyle(1.5, acc, 0.9); g.StrokeCircle(32, 30, 6); g.LineBetween(26, 44, 38, 40); });
            }
        }

        // ================= 파괴 오브젝트 (48×60, 발끝 y=54) =================
        public static void EnsureBreakable(string id, string color)
        {
            lock (gate)
            {
                if (defs.Count == 0) Generate();
                if (defs.ContainsKey($"brk_{id}")) return;
                var c = ColorUtil.Hex(color);
                uint Dk(uint x, double n) => ColorUtil.Darken(x, n);
                uint Lt(uint x, double n) => ColorUtil.Lighten(x, n);
                Bake($"brk_{id}", BRK_W, BRK_H, g =>
                {
                    g.FillStyle(0x000000, 0.32); g.FillEllipse(24, 54, 30, 9);
                    void Jar(double w, double h, double neck = 10)
                    {
                        g.FillStyle(Dk(c, 18)); g.FillEllipse(24, 54 - h / 2, w, h);
                        g.FillStyle(c); g.FillEllipse(22, 53 - h / 2, w - 4, h - 3);
                        g.FillStyle(Lt(c, 18), 0.7); g.FillEllipse(17, 48 - h / 2, 5, h * 0.45);
                        g.FillStyle(Dk(c, 25)); g.FillRect(24 - neck / 2, 54 - h - 4, neck, 7);
                        g.FillStyle(Lt(c, 10)); g.FillRect(24 - neck / 2 - 2, 54 - h - 6, neck + 4, 3);
                    }
                    void Box(double w, double h)
                    {
                        g.FillStyle(Dk(c, 25)); g.FillRect(24 - w / 2, 54 - h, w, h);
                        g.FillStyle(c); g.FillRect(24 - w / 2 + 2, 54 - h + 2, w - 4, h - 4);
                        g.FillStyle(Lt(c, 15)); g.FillRect(24 - w / 2, 54 - h, w, 4);
                    }
                    switch (id)
                    {
                        case "clay_jar": Jar(24, 30); g.LineStyle(1.5, Dk(c, 35)); g.LineBetween(14, 40, 34, 40); break;
                        case "water_jar": Jar(22, 32, 8); g.FillStyle(0x9fe0f0, 0.6); g.FillEllipse(24, 22, 8, 3); break;
                        case "root_jar": Jar(24, 30); g.LineStyle(2.5, 0x4a3a1a); g.MoveTo(12, 50); g.LineTo(22, 32); g.LineTo(34, 26); g.StrokePath(); g.FillStyle(0x4a7a30); g.FillCircle(34, 26, 3); break;
                        case "twisted_jar": g.FillStyle(0x000000, 0.32); g.FillEllipse(24, 54, 30, 9); for (int i = 0; i < 6; i++) { g.FillStyle(i % 2 == 1 ? c : Dk(c, 15)); g.FillEllipse(24 + Math.Sin(i * 1.1) * 4, 50 - i * 5, 22 - i * 1.5, 9); } g.FillStyle(0xc0a0ff, 0.7); g.FillCircle(24, 26, 2); break;
                        case "gilded_jar": Jar(26, 32, 11); g.LineStyle(2, 0xfff0a0); g.StrokeEllipse(24, 38, 22, 6); g.FillStyle(0xffffff, 0.9); g.FillCircle(17, 32, 2); break;
                        case "pearl_clam_jar": Jar(26, 28, 12); g.FillStyle(0xf8f0ff); g.FillCircle(24, 22, 4); g.FillStyle(0xd8a8c0, 0.8); g.FillEllipse(24, 40, 18, 5); break;
                        case "supply_crate": Box(30, 24); g.LineStyle(2, Dk(c, 40)); g.LineBetween(9, 30, 39, 54); g.LineBetween(39, 30, 9, 54); g.FillStyle(0xd8c8a0); g.FillRect(19, 36, 10, 6); break;
                        case "rotten_crate": Box(30, 22); g.FillStyle(0x3a5a20, 0.8); g.FillEllipse(14, 34, 9, 5); g.FillEllipse(32, 50, 10, 5); g.LineStyle(1.5, 0x2a1a0a); g.LineBetween(10, 40, 38, 42); break;
                        case "small_sarcophagus": g.FillStyle(Dk(c, 25)); g.FillRoundedRect(12, 12, 24, 42, 9); g.FillStyle(c); g.FillRoundedRect(14, 14, 20, 38, 8); g.FillStyle(0xd4af37); g.FillRoundedRect(17, 17, 14, 11, 5); g.FillStyle(0x2a1a0a); g.FillRect(20, 21, 2, 2); g.FillRect(26, 21, 2, 2); g.FillStyle(0x3a6a8a); g.FillRect(17, 34, 14, 2); break;
                        case "broken_statue": g.FillStyle(Dk(c, 20)); g.FillRect(14, 40, 20, 14); g.FillStyle(c); g.FillRect(16, 22, 16, 20); g.FillCircle(24, 18, 7); g.FillStyle(Dk(c, 35)); g.FillTriangle(30, 12, 34, 22, 26, 20); g.LineStyle(1, Dk(c, 40)); g.LineBetween(18, 28, 26, 36); break;
                        case "offering_box": Box(26, 20); g.FillStyle(0xc9a227); g.FillRect(21, 40, 6, 5); g.FillStyle(0x2a3a3a); g.FillRect(14, 36, 20, 2); break;
                        case "offering_basket": g.FillStyle(Dk(c, 20)); g.FillEllipse(24, 46, 30, 18); g.FillStyle(c); g.FillEllipse(24, 44, 28, 15); g.LineStyle(1, Dk(c, 35)); for (int i = 0; i < 5; i++) g.LineBetween(12 + i * 6, 38, 14 + i * 6, 52); g.FillStyle(0xc04040); g.FillCircle(19, 37, 3); g.FillStyle(0xe8c040); g.FillCircle(27, 36, 3); break;
                        case "jade_box": Box(28, 22); g.FillStyle(0xd0ffe8, 0.8); g.FillRect(14, 36, 20, 2); g.FillStyle(0xffd060); g.FillCircle(24, 44, 3); g.FillStyle(0xffffff, 0.9); g.FillCircle(13, 35, 1.6); break;
                        case "egg_sac": g.FillStyle(Dk(c, 20)); g.FillEllipse(24, 40, 28, 28); g.FillStyle(c); g.FillEllipse(22, 38, 24, 24); g.FillStyle(0xffc0e0, 0.5); g.FillCircle(17, 33, 4); g.FillCircle(28, 42, 3); g.LineStyle(1.5, Dk(c, 40)); g.StrokeEllipse(24, 40, 28, 28); break;
                        case "abyss_reliquary": Box(28, 26); g.FillStyle(0x1a0a2a); g.FillRect(14, 34, 20, 14); g.FillStyle(0xd0a0ff); g.FillEllipse(24, 41, 10, 5); g.FillStyle(0x1a0a2a); g.FillCircle(24, 41, 2); break;
                        default: Jar(24, 28); break;
                    }
                }, 0.5, (double)BRK_FOOT / BRK_H);
                Bake($"brk_rubble_{id}", BRK_W, BRK_H, g =>
                {
                    g.FillStyle(0x000000, 0.25); g.FillEllipse(24, 54, 34, 9);
                    int[][] pts = { new[] { 14, 52, 7, 4 }, new[] { 26, 54, 9, 5 }, new[] { 34, 50, 6, 4 }, new[] { 20, 48, 5, 3 }, new[] { 30, 56, 5, 3 } };
                    foreach (var p in pts) { g.FillStyle(Dk(c, 10 + (p[0] % 3) * 8)); g.FillEllipse(p[0], p[1], p[2], p[3]); }
                }, 0.5, (double)BRK_FOOT / BRK_H);
            }
        }

        /// <summary>HandRig 주먹 (지름 n: 외곽선 1px + 피부색 + 아래쪽 음영 1px) — 픽셀 단위 그대로</summary>
        public static void EnsureFist(int n, string outline, string skin, string skinShade)
        {
            lock (gate)
            {
                if (defs.Count == 0) Generate();
                if (defs.ContainsKey("hand_fist")) return;
                Bake("hand_fist", n, n, g =>
                {
                    var r = n / 2.0;
                    for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                        {
                            var d = Math.Sqrt((x + 0.5 - r) * (x + 0.5 - r) + (y + 0.5 - r) * (y + 0.5 - r));
                            if (d > r) continue;
                            var col = d > r - 1.05 ? outline : y >= n - 2 ? skinShade : skin;
                            var i = (y * n + x) * 4; var c = ColorUtil.Hex(col);
                            g.Px[i] = ((c >> 16) & 255) / 255f; g.Px[i + 1] = ((c >> 8) & 255) / 255f; g.Px[i + 2] = (c & 255) / 255f; g.Px[i + 3] = 1;
                        }
                });
            }
        }
    }
}
