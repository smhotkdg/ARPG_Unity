// u0.18.0 스킬 오브젝트 그리기: Sim World.Interact.Objects를 매 프레임 읽어 풀 스프라이트로 (HazardView와 같은 방식).
// 그림 = u0.18.1 이펙트 시트 칸(FxSheets: fx_<시트>_<칸>, 애니메이션 칸 순환) → 없으면 ifx_<종류>(흑백 잉크, ArtLib → InkFxArt 또는 Art/Overrides), 프리팹 = World/Prefabs/Fx/Fx_Obj_*(재질 Game/InkTint), 색 = 원소 색(fx.json ink.elements).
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

        // ---------------------------------------------------------------- u0.18.1 시트 칸
        /// <summary>그림 고르기: 시트 칸이 있으면 그것, 없으면 코드 그림(ifx_*). 고른 그림을 돌려준다</summary>
        static Sprite Art(SpriteRenderer sr, Sprite sheet, string codeKey)
        {
            var sp = sheet != null ? sheet : ArtLib.Code(codeKey);
            if (sr.sprite != sp) sr.sprite = sp;
            return sp;
        }
        /// <summary>크기 기준 그림 (애니메이션은 첫 칸 — 칸마다 크기가 달라도 튀지 않게)</summary>
        static Sprite Ref(string baseKey, Sprite fallback) { var a = FxSheets.Frames(baseKey); return a.Length > 0 ? a[0] : fallback; }
        static float FitS(Sprite sp, double px) => sp == null ? 1 : (float)(px / (sp.rect.width * Coords.PPU / sp.pixelsPerUnit));
        static double HeightPx(Sprite sp) => sp == null ? 1 : sp.rect.height * Coords.PPU / sp.pixelsPerUnit;
        static double WidthPx(Sprite sp) => sp == null ? 1 : sp.rect.width * Coords.PPU / sp.pixelsPerUnit;
        /// <summary>그림을 넣고 폭 px에 맞춘 배율 (크기 기준 = ref, 없으면 넣은 그림)</summary>
        static float Put(SpriteRenderer sr, Sprite sheet, string codeKey, double px, Sprite refSp = null)
        {
            var sp = Art(sr, sheet, codeKey);
            return FitS(sheet != null && refSp != null ? refSp : sp, px);
        }
        bool SplitNow(SkillObject o)
        {
            foreach (var p in s.World.PlayerProjectiles)
                if (p.Split.Contains(o.Id) && (p.X - o.X) * (p.X - o.X) + (p.Y - o.Y) * (p.Y - o.Y) < 2.25) return true;
            return false;
        }
        const string TOR = "fx_tornado_tornado", MEGA = "fx_tornado_mega", ORB = "fx_lightning_orb", PILLAR = "fx_fire_pillar", FLAME = "fx_fire_flame",
            VOID = "fx_blood_void_void", SWARM = "fx_plague_swarm", WAVE = "fx_frost_water_wave", BWAVE = "fx_blood_void_blood_wave", SHARD = "fx_frost_water_shard";

        void Draw(SkillObject o, double now)
        {
            Iso.TileToScreen(o.X, o.Y, out var sx, out var sy);
            var age = now - o.Born; var left = o.Until - now;
            var a = Math.Min(1, age / 0.15) * Math.Max(0, Math.Min(1, left / 0.25));
            var col = ColorOf(o); var key = ArtKey(o.Kind);
            var osc = InkRules.ObjectScale(o.Kind);
            int ground = Coords.Order(-3380), up = Coords.OrderAt(o.X, o.Y, 0.8);
            SpriteRenderer sr;
            switch (o.Kind)
            {
                case "tornado":
                {
                    // 거대 회오리 = mega_0~3, 보통 = tornado_0~7 (손그림 꿈틀거림 그대로 순환), 바닥 = base_swirl, 주변에 debris·scrap
                    var bk = o.Variants.Contains("mega_tornado") && FxSheets.Frames(MEGA).Length > 0 ? MEGA : TOR;
                    sr = Img(o, 0, key); var fr = FxSheets.Loop(bk, clock, o.Id);
                    var f = Put(sr, fr, key, Px(o.R) * 0.9 * o.Scale * osc, Ref(bk, null));
                    var wob = fr != null ? 1f : (float)(1 + 0.06 * Math.Sin(clock * 18 + o.Id));
                    Place(sr, sx, sy, col, a, f * wob, f * (2 - wob), up, Math.Sin(clock * 7 + o.Id) * (fr != null ? 0.03 : 0.06));
                    // 흡수한 원소가 둘 이상이면 두 번째 색으로 겹쳐 돈다
                    if (o.Absorbed.Count > 1)
                    {
                        var s2 = Img(o, 1, key); Art(s2, FxSheets.Loop(bk, clock, o.Id + 3), key);
                        Place(s2, sx + Math.Sin(clock * 9) * 4, sy, InkRules.ElementColor(o.Absorbed[0]), a * 0.55, -f * 0.8f, f * 0.85f, up + 1);
                    }
                    var bs = FxSheets.Get("fx_tornado_base_swirl");
                    if (bs != null)
                    {
                        var b = Img(o, 2, key); var bf = Put(b, bs, key, Px(o.R) * 1.1 * o.Scale * osc);
                        Place(b, sx, sy, col, a * 0.8, bf, bf * 0.55f, ground, clock * 4);
                        for (int i = 0; i < 2; i++)
                        {
                            var dsp = FxSheets.Get(i == 0 ? "fx_tornado_debris" : "fx_tornado_scrap"); if (dsp == null) continue;
                            var d = Img(o, 3 + i, key); var df = Put(d, dsp, key, 16 * o.Scale);
                            var ang = clock * (5 + i) + o.Id + i * Math.PI; var rr = Px(o.R) * 0.5 * o.Scale;
                            Place(d, sx + Math.Cos(ang) * rr, sy - 30 * o.Scale - Math.Sin(ang) * rr * 0.35 - i * 24, 0x3a3a3a, a, df, df, Math.Sin(ang) > 0 ? up + 2 : up - 1, ang * 2);
                        }
                    }
                    break;
                }
                case "cloud":
                {
                    // cloud_0, 뇌운·슈퍼셀은 cloud_1 겹침
                    sr = Img(o, 0, key); var f = Put(sr, FxSheets.Get("fx_lightning_cloud_0"), key, 150 * o.Scale * osc);
                    var cy = sy - 120 + Math.Sin(clock * 2 + o.Id) * 4;
                    var storm = o.Variants.Contains("supercell") || o.Absorbed.Contains("lightning");
                    Place(sr, sx, cy, storm ? 0x6a6a8au : 0xd8d8e0u, a, f, f, Coords.OrderAt(o.X, o.Y, 4));
                    var c1 = storm ? FxSheets.Get("fx_lightning_cloud_1") : null;
                    if (c1 != null) { var s1 = Img(o, 2, key); var f1 = Put(s1, c1, key, 150 * o.Scale * osc); Place(s1, sx + 6, cy + 6, InkRules.ElementColor("lightning"), a * (0.6 + 0.3 * Math.Sin(clock * 9)), f1, f1, Coords.OrderAt(o.X, o.Y, 4) + 1); }
                    var sh = Img(o, 1, "ifx_puddle"); Art(sh, null, "ifx_puddle");
                    Place(sh, sx, sy, 0x202020, a * 0.25, FitS(sh.sprite, 120), FitS(sh.sprite, 120) * 0.6f, ground);
                    break;
                }
                case "orb":
                {
                    sr = Img(o, 0, key); var f = Put(sr, FxSheets.Loop(ORB, clock, o.Id), key, 22 * osc, Ref(ORB, null));
                    Place(sr, sx, sy - 30, col, a, f, f, up); break;
                }
                case "puddle_oil": case "puddle_water": case "puddle_poison":
                {
                    // 기름 = oil_puddle, 물 = water_puddle, 산성·독 = acid_puddle
                    var pk = o.Kind == "puddle_oil" ? "fx_fire_oil_puddle" : o.Kind == "puddle_water" ? "fx_frost_water_water_puddle" : "fx_plague_acid_puddle";
                    sr = Img(o, 0, key); var f = Put(sr, FxSheets.Get(pk), key, Px(o.R) * osc);
                    var shimmer = o.Variants.Contains("conduction_field") ? 0.75 + 0.25 * Math.Sin(clock * 30) : 1;
                    Place(sr, sx, sy, col, a * 0.85 * shimmer, f, f, ground);
                    if (o.Variants.Contains("inferno_field"))
                    {
                        var fl = Img(o, 1, "ifx_pillar"); var ff = Put(fl, FxSheets.Loop(FLAME, clock, o.Id), "ifx_pillar", Px(o.R) * 0.35, Ref(FLAME, null));
                        Place(fl, sx, sy, InkRules.ElementColor("fire"), a * (0.6 + 0.3 * Math.Sin(clock * 12)), ff, ff * 0.7f, up);
                    }
                    break;
                }
                case "swarm":
                {
                    // 한 마리 = locust (14px → objectScale), 떼 전체 윤곽 = swarm_0~2
                    int n = Math.Min(12, 3 + o.Size * 2);
                    var tint = o.Variants.Contains("burning_swarm") ? InkRules.ElementColor("fire") : 0x2a2a2au;
                    var cloud = FxSheets.Loop(SWARM, clock, o.Id);
                    if (cloud != null) { var c = Img(o, 100, key); var cf = Put(c, cloud, key, (44 + n * 4) * osc, Ref(SWARM, null)); Place(c, sx, sy - 26, tint, a * 0.45, cf, cf, up - 1); }
                    var one = FxSheets.Get("fx_plague_locust");
                    for (int i = 0; i < n; i++)
                    {
                        var ang = clock * (3 + i % 3) + i * 2.4; var rr = (14 + (i * 7) % 18) * Math.Sqrt(osc);
                        var l = Img(o, i, key); var f = Put(l, one, key, 14 * osc);
                        Place(l, sx + Math.Cos(ang) * rr, sy - 26 + Math.Sin(ang * 1.3) * rr * 0.5, tint, a, Math.Cos(ang) < 0 ? -f : f, f, up);
                    }
                    break;
                }
                case "wave":
                {
                    // 피 = blood_wave_0~2, 물 = wave_0~3
                    var bk = o.Element == "blood" || o.Absorbed.Contains("blood") ? BWAVE : WAVE;
                    sr = Img(o, 0, key);
                    Iso.TileToScreen(o.Dir.X, o.Dir.Y, out var dx, out var dy);
                    var f = Put(sr, FxSheets.Loop(bk, clock, o.Id), key, Px(o.Width) * 1.1 * osc, Ref(bk, null));
                    Place(sr, sx, sy - 10, col, a, dx < 0 ? -f : f, f, up, dx < 0 ? Math.Atan2(-dy, -dx) * 0.4 : Math.Atan2(dy, dx) * 0.4);
                    break;
                }
                case "beam": DrawBeam(o, now, col, a, key); break;
                case "prism":
                {
                    // prism, 분광 순간(갈라진 투사체가 옆에 있을 때) = prism_split
                    var split = SplitNow(o);
                    var ps = split ? FxSheets.Get("fx_light_powder_prism_split") : null;
                    sr = Img(o, 0, key); var f = Put(sr, ps ?? FxSheets.Get("fx_light_powder_prism"), key, (split && ps != null ? 52 : 34) * osc);
                    Place(sr, sx, sy - 8 + Math.Sin(clock * 3) * 3, 0xfff8d0, a, f, f, up); break;
                }
                case "void":
                {
                    sr = Img(o, 0, key);
                    var grow = 1 + 0.08 * o.Data.Get("absorbed", 0);
                    var fr = FxSheets.Loop(VOID, clock, o.Id);
                    var f = Put(sr, fr, key, Px(o.R) * grow * osc, Ref(VOID, null));
                    Place(sr, sx, sy - 24, col, a, f, f, up, clock * (fr != null ? 1.2 : 3));
                    break;
                }
                case "explosive":
                {
                    // dynamite (묶음 던지기 = dynamite_string), 불붙은 도화선 = fuse_spark
                    var dk = o.SkillId == "dynamite_line" ? "fx_light_powder_dynamite_string" : "fx_light_powder_dynamite";
                    sr = Img(o, 0, key); var dsp = FxSheets.Get(dk) ?? FxSheets.Get("fx_light_powder_dynamite");
                    var f = Put(sr, dsp, key, (dsp != null && dk.EndsWith("string") ? 30 : 16) * osc);
                    var blink = o.Fuse - now < 0.4 && Math.Sin(clock * 40) > 0;
                    Place(sr, sx, sy, blink ? 0xffffffu : 0xd8402au, a, f, f, up);
                    var spark = FxSheets.Get("fx_light_powder_fuse_spark");
                    if (spark != null) { var k = Img(o, 1, key); var kf = Put(k, spark, key, 12 * osc * (1 + 0.2 * Math.Sin(clock * 50))); Place(k, sx + 4, sy - HeightPx(sr.sprite) * f * 0.5, InkRules.ElementColor("fire"), a, kf, kf, up + 1, Math.Sin(clock * 31) * 0.4); }
                    break;
                }
                case "gust":
                {
                    sr = Img(o, 0, key); var f = Put(sr, FxSheets.Get("fx_tornado_gust_line"), key, 46 * osc);
                    Place(sr, sx + Math.Sin(clock * 6 + o.Id) * 3, sy - 14, 0xc8e8d8, a * 0.7, f, f, up); break;
                }
                case "pillar":
                {
                    sr = Img(o, 0, key); var f = Put(sr, FxSheets.Loop(PILLAR, clock, o.Id), key, Px(o.R) * 0.6 * osc, Ref(PILLAR, null));
                    Place(sr, sx, sy, col, a, f, f, up); break;
                }
                case "ice":
                {
                    // 빙판(검은 얼음) = frozen_patch, 큰 것 = crystal_burst, 그 밖 shard_0~2 무작위
                    sr = Img(o, 0, key);
                    if (o.Variants.Contains("black_ice") && FxSheets.Has("fx_frost_water_frozen_patch"))
                    {
                        var pf = Put(sr, FxSheets.Get("fx_frost_water_frozen_patch"), key, Px(o.R) * osc);
                        Place(sr, sx, sy, col, a * 0.9, pf, pf, ground); break;
                    }
                    var ice = o.R >= 1.2 ? FxSheets.Get("fx_frost_water_crystal_burst") : FxSheets.Pick(SHARD, o.Id);
                    var f = Put(sr, ice, key, Px(o.R) * osc);
                    Place(sr, sx, sy, col, a, f, f, up); break;
                }
                case "meteor":
                {
                    // meteor, 서리 혜성 = comet
                    var cold = o.Element == "cold" || o.Absorbed.Contains("cold");
                    sr = Img(o, 0, key); var f = Put(sr, FxSheets.Get(cold ? "fx_frost_water_comet" : "fx_fire_meteor"), key, Px(o.R) * osc);
                    Place(sr, sx, sy, col, a, f, f, up); break;
                }
                default:
                    sr = Img(o, 0, "ifx_orb"); Art(sr, null, "ifx_orb"); Place(sr, sx, sy - 10, col, a, FitS(sr.sprite, 20), FitS(sr.sprite, 20), up); break;
            }
            Drawn++;
        }

        /// <summary>광선: beam_start + beam_seg 이어 붙임 + beam_end (시트가 없으면 코드 그림 하나를 늘린다)</summary>
        void DrawBeam(SkillObject o, double now, uint col, double a, string key)
        {
            var p = s.World.Player; var k = o.Life01(now);
            var ang = o.A0 + o.Sweep * (k - 0.5);
            Iso.TileToScreen(p.X, p.Y, out var px, out var py);
            Iso.TileToScreen(p.X + Math.Cos(ang) * o.Len, p.Y + Math.Sin(ang) * o.Len, out var ex, out var ey);
            var len = Math.Sqrt((ex - px) * (ex - px) + (ey - py) * (ey - py));
            var rot = Math.Atan2(ey - py, ex - px); double cx = Math.Cos(rot), cy = Math.Sin(rot);
            int order = Coords.OrderAt(p.X, p.Y, 3); py -= 30;
            var seg = FxSheets.Get("fx_light_powder_beam_seg");
            var sr = Img(o, 0, key);
            if (seg == null)
            {
                Art(sr, null, key); var f0 = FitS(sr.sprite, len);
                Place(sr, px, py, col, a, f0, (float)(f0 * 0.5 * Math.Max(0.6, o.Width)), order, rot);
                return;
            }
            var thick = 26 * Math.Max(0.6, o.Width) * InkRules.ObjectScale("beam");
            var f = (float)(thick / HeightPx(seg)); var segLen = WidthPx(seg) * f * 0.92;
            int n = Math.Max(1, Math.Min(24, (int)Math.Ceiling(len / segLen)));
            for (int i = 0; i < n; i++)
            {
                var r = i == 0 ? sr : Img(o, 10 + i, key); Art(r, seg, key);
                var rest = Math.Min(1, (len - i * segLen) / segLen);
                // 0.08초마다 조각 앞뒤를 뒤집어 흐르는 느낌
                var flip = ((int)(clock / 0.08) + i) % 2 == 0 ? 1f : -1f;
                Place(r, px + cx * segLen * i, py + cy * segLen * i, col, a, (float)(f * rest), f * flip, order, rot);
            }
            var st = FxSheets.Get("fx_light_powder_beam_start"); var en = FxSheets.Get("fx_light_powder_beam_end");
            if (st != null) { var r = Img(o, 1, key); var sf = Put(r, st, key, thick * 2.2); Place(r, px, py, col, a, sf, sf, order + 1, rot); }
            if (en != null) { var r = Img(o, 2, key); var ef = Put(r, en, key, thick * 2.2); Place(r, ex, ey - 30, col, a, ef, ef, order + 1, rot); }
        }
    }
}
