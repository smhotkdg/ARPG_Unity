// u0.18.0 스킬 오브젝트 그리기: Sim World.Interact.Objects를 매 프레임 읽어 풀 스프라이트로 (HazardView와 같은 방식).
// 그림 = ifx_<종류>(흑백 잉크, ArtLib → InkFxArt 또는 Art/Overrides), 프리팹 = World/Prefabs/Fx/Fx_Obj_*(재질 Game/InkTint), 색 = 원소 색(fx.json ink.elements).
// 매 프레임 할당 없음: 키는 (오브젝트, 번호) 값 튜플, 목록은 재사용.
using System;
using System.Collections.Generic;
using Game.Core;
using Game.Sim;
using UnityEngine;

namespace Game.Runtime
{
    public class SkillObjectView
    {
        readonly GameSession s; readonly Transform root; readonly FxPool pool;
        readonly Dictionary<(SkillObject, int), SpriteRenderer> imgs = new Dictionary<(SkillObject, int), SpriteRenderer>();
        readonly HashSet<(SkillObject, int)> seen = new HashSet<(SkillObject, int)>();
        readonly List<(SkillObject, int)> drop = new List<(SkillObject, int)>();
        double clock;
        public int Drawn;

        public SkillObjectView(GameSession s, Transform parent)
        {
            this.s = s;
            root = WorldConfig.I.Prefabs.Spawn("Group", parent, "SkillObjects").transform;
            pool = new FxPool(root);
        }

        /// <summary>종류 → 그림 키</summary>
        public static string ArtKey(string kind)
        {
            switch (kind)
            {
                case "puddle_oil": case "puddle_water": case "puddle_poison": return "ifx_puddle";
                case "explosive": return "ifx_dynamite";
                case "swarm": return "ifx_locust";
                default: return "ifx_" + kind;
            }
        }
        /// <summary>오브젝트 색: 흡수한 마지막 원소 → 원소 색 → 오브젝트 색</summary>
        static uint ColorOf(SkillObject o)
        {
            if (o.Kind == "puddle_oil") return 0x3a3428;
            if (o.Kind == "puddle_water") return o.Variants.Contains("black_ice") ? 0xbfe8ffu : o.Variants.Contains("conduction_field") ? InkRules.ElementColor("lightning") : 0x4a90d8u;
            if (o.Kind == "puddle_poison") return InkRules.ElementColor("poison");
            if (o.Absorbed.Count > 0) return InkRules.ElementColor(o.Absorbed[o.Absorbed.Count - 1]);
            if (o.Variants.Contains("inferno_field")) return InkRules.ElementColor("fire");
            if (o.Element != null) return InkRules.ElementColor(o.Element);
            return o.Color;
        }

        SpriteRenderer Img(SkillObject o, int i, string key)
        {
            var k = (o, i); seen.Add(k);
            if (imgs.TryGetValue(k, out var sr) && sr) return sr;
            sr = pool.Sprite(key);
            imgs[k] = sr; return sr;
        }
        /// <summary>화면 픽셀 폭 px에 맞춘 배율 (그림 크기·PPU와 무관)</summary>
        static float Fit(SpriteRenderer sr, double px)
        {
            var sp = sr.sprite; if (sp == null) return 1;
            return (float)(px / (sp.rect.width * Coords.PPU / sp.pixelsPerUnit));
        }
        static void Place(SpriteRenderer sr, double sx, double sy, uint tint, double alpha, float scx, float scy, int order, double rotRad = 0)
        {
            var t = sr.transform;
            t.localPosition = Coords.Screen(sx, sy);
            t.localScale = new Vector3(scx, scy, 1);
            t.localRotation = Quaternion.Euler(0, 0, (float)(-rotRad * 180 / Math.PI));
            sr.color = Coords.Col(tint, (float)alpha); sr.sortingOrder = order;
        }
        /// <summary>바닥 지름 R(타일) → 화면 픽셀 폭</summary>
        static double Px(double r) => r * 2 * Iso.TILE_W * 0.7;

        public void Update(double dt)
        {
            clock += dt; seen.Clear(); Drawn = 0;
            var w = s.World; var ie = w.Interact; var now = w.Time;
            if (ie != null)
                foreach (var o in ie.Objects)
                {
                    if (o.Dead) continue;
                    Draw(o, now);
                }
            drop.Clear();
            foreach (var kv in imgs) if (!seen.Contains(kv.Key)) { if (kv.Value) pool.Release(kv.Value.gameObject); drop.Add(kv.Key); }
            foreach (var k in drop) imgs.Remove(k);
        }

        void Draw(SkillObject o, double now)
        {
            Iso.TileToScreen(o.X, o.Y, out var sx, out var sy);
            var age = now - o.Born; var left = o.Until - now;
            var a = Math.Min(1, age / 0.15) * Math.Max(0, Math.Min(1, left / 0.25));
            var col = ColorOf(o); var key = ArtKey(o.Kind);
            int ground = Coords.Order(-3380), up = Coords.OrderAt(o.X, o.Y, 0.8);
            SpriteRenderer sr;
            switch (o.Kind)
            {
                case "tornado":
                {
                    sr = Img(o, 0, key); var f = Fit(sr, Px(o.R) * 0.9 * o.Scale);
                    var wob = (float)(1 + 0.06 * Math.Sin(clock * 18 + o.Id));
                    Place(sr, sx, sy, col, a, f * wob, f * (2 - wob), up, Math.Sin(clock * 7 + o.Id) * 0.06);
                    // 흡수한 원소가 둘 이상이면 두 번째 색으로 겹쳐 돈다
                    if (o.Absorbed.Count > 1)
                    {
                        var s2 = Img(o, 1, key);
                        Place(s2, sx + Math.Sin(clock * 9) * 4, sy, InkRules.ElementColor(o.Absorbed[0]), a * 0.55, -f * 0.8f, f * 0.85f, up + 1);
                    }
                    break;
                }
                case "cloud":
                {
                    sr = Img(o, 0, key); var f = Fit(sr, 150 * o.Scale);
                    Place(sr, sx, sy - 120 + Math.Sin(clock * 2 + o.Id) * 4, o.Variants.Contains("supercell") ? 0x6a6a8au : 0xd8d8e0u, a, f, f, Coords.OrderAt(o.X, o.Y, 4));
                    var sh = Img(o, 1, "ifx_puddle");
                    Place(sh, sx, sy, 0x202020, a * 0.25, Fit(sh, 120), Fit(sh, 120) * 0.6f, ground);
                    break;
                }
                case "orb":
                    sr = Img(o, 0, key); Place(sr, sx, sy - 30, col, a, Fit(sr, 22), Fit(sr, 22), up); break;
                case "puddle_oil": case "puddle_water": case "puddle_poison":
                {
                    sr = Img(o, 0, key); var f = Fit(sr, Px(o.R));
                    var shimmer = o.Variants.Contains("conduction_field") ? 0.75 + 0.25 * Math.Sin(clock * 30) : 1;
                    Place(sr, sx, sy, col, a * 0.85 * shimmer, f, f, ground);
                    if (o.Variants.Contains("inferno_field"))
                    {
                        var fl = Img(o, 1, "ifx_pillar"); var ff = Fit(fl, Px(o.R) * 0.35);
                        Place(fl, sx, sy, InkRules.ElementColor("fire"), a * (0.6 + 0.3 * Math.Sin(clock * 12)), ff, ff * 0.7f, up);
                    }
                    break;
                }
                case "swarm":
                {
                    int n = Math.Min(12, 3 + o.Size * 2);
                    for (int i = 0; i < n; i++)
                    {
                        var ang = clock * (3 + i % 3) + i * 2.4; var rr = 14 + (i * 7) % 18;
                        var l = Img(o, i, key); var f = Fit(l, 14);
                        Place(l, sx + Math.Cos(ang) * rr, sy - 26 + Math.Sin(ang * 1.3) * rr * 0.5, o.Variants.Contains("burning_swarm") ? InkRules.ElementColor("fire") : 0x2a2a2au, a, Math.Cos(ang) < 0 ? -f : f, f, up);
                    }
                    break;
                }
                case "wave":
                {
                    sr = Img(o, 0, key);
                    Iso.TileToScreen(o.Dir.X, o.Dir.Y, out var dx, out var dy);
                    var f = Fit(sr, Px(o.Width) * 1.1);
                    Place(sr, sx, sy - 10, col, a, dx < 0 ? -f : f, f, up, dx < 0 ? Math.Atan2(-dy, -dx) * 0.4 : Math.Atan2(dy, dx) * 0.4);
                    break;
                }
                case "beam":
                {
                    var p = s.World.Player; var k = o.Life01(now);
                    var ang = o.A0 + o.Sweep * (k - 0.5);
                    Iso.TileToScreen(p.X, p.Y, out var px, out var py);
                    Iso.TileToScreen(p.X + Math.Cos(ang) * o.Len, p.Y + Math.Sin(ang) * o.Len, out var ex, out var ey);
                    var len = Math.Sqrt((ex - px) * (ex - px) + (ey - py) * (ey - py));
                    sr = Img(o, 0, key); var f = Fit(sr, len);
                    Place(sr, px, py - 30, col, a, f, (float)(f * 0.5 * Math.Max(0.6, o.Width)), Coords.OrderAt(p.X, p.Y, 3), Math.Atan2(ey - py, ex - px));
                    break;
                }
                case "prism":
                    sr = Img(o, 0, key); Place(sr, sx, sy - 8 + Math.Sin(clock * 3) * 3, 0xfff8d0, a, Fit(sr, 34), Fit(sr, 34), up); break;
                case "void":
                {
                    sr = Img(o, 0, key);
                    var grow = 1 + 0.08 * o.Data.Get("absorbed", 0);
                    var f = Fit(sr, Px(o.R) * grow);
                    Place(sr, sx, sy - 24, col, a, f, f, up, clock * 3);
                    break;
                }
                case "explosive":
                {
                    sr = Img(o, 0, key); var f = Fit(sr, 16);
                    var blink = o.Fuse - now < 0.4 && Math.Sin(clock * 40) > 0;
                    Place(sr, sx, sy, blink ? 0xffffffu : 0xd8402au, a, f, f, up);
                    break;
                }
                case "gust":
                    sr = Img(o, 0, key); Place(sr, sx + Math.Sin(clock * 6 + o.Id) * 3, sy - 14, 0xc8e8d8, a * 0.7, Fit(sr, 46), Fit(sr, 46), up); break;
                case "pillar": case "meteor": case "ice":
                {
                    sr = Img(o, 0, key); var f = Fit(sr, Px(o.R) * (o.Kind == "pillar" ? 0.6 : 1));
                    Place(sr, sx, sy, col, a, f, f, up);
                    break;
                }
                default:
                    sr = Img(o, 0, "ifx_orb"); Place(sr, sx, sy - 10, col, a, Fit(sr, 20), Fit(sr, 20), up); break;
            }
            Drawn++;
        }
    }
}
