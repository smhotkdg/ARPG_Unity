// 함정·파괴 오브젝트 빛·독가스·발굴 흔적·우클릭 그림 (web Traps.ts · Breakables.ts · Dig.ts · RightClick.ts의 Phaser 그리기 부분).
using System;
using System.Collections.Generic;
using Game.Core;
using Game.Sim;
using UnityEngine;

namespace Game.Runtime
{
    public class HazardView
    {
        const double DEG = Math.PI / 180;
        readonly GameSession s; readonly Transform root;
        readonly Dictionary<object, SpriteRenderer> imgs = new Dictionary<object, SpriteRenderer>();
        readonly HashSet<object> seen = new HashSet<object>();
        readonly Gfx floorG, rcG, gaugeG, rangeG;
        readonly FxPool pool;
        double clock;

        /// <summary>u0.16.1 플레이어 몸 높이(px, 화면 그림 기준 — ActorView.Height). 없으면 Sim 값</summary>
        public Func<double> PlayerHeight;
        double PH(Game.Sim.Actor p) => PlayerHeight != null ? PlayerHeight() : p.View.Height;
        public HazardView(GameSession s, Transform parent)
        {
            this.s = s;
            root = WorldConfig.I.Prefabs.Spawn("Group", parent, "Hazards").transform;
            pool = new FxPool(root);
            floorG = Gfx.Make(root, "gas", Coords.Order(-3400));
            rcG = Gfx.Make(root, "rc", Coords.Order(-3320));
            gaugeG = Gfx.Make(root, "digGauge", Coords.Order(1e7 - 40));
            rangeG = Gfx.Make(root, "range", Coords.Order(-3310));
        }

        static Vec S(double tx, double ty) => Iso.TileToScreen(tx, ty);
        SpriteRenderer Img(object key, string tex, Func<string> name = null)
        {
            seen.Add(key);
            if (imgs.TryGetValue(key, out var sr) && sr) return sr;
            sr = pool.Sprite(tex); sr.gameObject.name = name?.Invoke() ?? tex;
            if (tex.StartsWith("dig_")) sr.sprite = DigSprite(tex);
            imgs[key] = sr; return sr;
        }
        static void Place(SpriteRenderer sr, double sx, double sy, uint tint, double alpha, double scx, double scy, int order, double rot = 0)
        {
            sr.transform.localPosition = Coords.Screen(sx, sy);
            sr.transform.localScale = new Vector3((float)scx, (float)scy, 1);
            sr.transform.localRotation = Quaternion.Euler(0, 0, (float)(-rot * 180 / Math.PI));
            sr.color = Coords.Col(tint, (float)alpha); sr.sortingOrder = order;
        }

        /// <summary>web PlayerController.drawRange: 주력 사거리 (근접 원 · 근접 부채꼴 · 총기 긴 원), 사거리 밖 적 위면 붉게</summary>
        void DrawRange()
        {
            var c = s.Ctrl; if (!c.RangeShown) return;
            var R = (Newtonsoft.Json.Linq.JObject)Controls.CONTROLS["range"];
            var outR = c.RangeOut; var p = s.World.Player;
            var color = (uint)Game.Art.ColorUtil.Hex(outR ? (string)R["outColor"] : (string)R["color"]);
            var reach = c.Runner.MainReach(); var id = c.Runner.MainId();
            if (id == null) return;
            var def = GameData.GetSkill(id); var q = c.Runner.Params(id);
            var pts = new System.Collections.Generic.List<Vector2>();
            void At(double x, double y) { var sp = S(x, y); pts.Add(new Vector2((float)sp.X, (float)sp.Y)); }
            var h = c.Hovered != null && !c.Hovered.Dead ? c.Hovered : null;
            if (def.Shape == "cone" && def.Tag != "ranged")
            {
                var dir = h != null ? SkillRunner.NormDir(p.Pos, h.Pos) : c.AimDir(); var a0 = System.Math.Atan2(dir.Y, dir.X); var half = q.Get("angle", 0) / 2 * System.Math.PI / 180;
                At(p.X, p.Y);
                for (int k = 0; k <= 16; k++) { var a = a0 - half + 2 * half * k / 16; At(p.X + System.Math.Cos(a) * reach, p.Y + System.Math.Sin(a) * reach); }
            }
            else for (int k = 0; k <= 48; k++) { var a = k / 48.0 * System.Math.PI * 2; At(p.X + System.Math.Cos(a) * reach, p.Y + System.Math.Sin(a) * reach); }
            rangeG.FillPoly(pts, color, (double)R["fillAlpha"]);
            rangeG.StrokePoly(pts, true, outR ? 2 : 1.5, color, outR ? 0.85 : (double)R["alpha"]);
        }

        public void Update(double dt)
        {
            clock += dt; seen.Clear();
            floorG.Clear(); rcG.Clear(); gaugeG.Clear(); rangeG.Clear();
            var w = s.World;
            DrawRange();
            // ---- 함정 ----
            var tr = s.Traps;
            if (tr != null)
            {
                foreach (var b in tr.Boulders)
                {
                    if (b.State != "roll") continue;
                    var p = S(b.X, b.Y);
                    Place(Img(b, "disc"), p.X, p.Y - 18, 0x8a7050, 1, 0.42, 0.42, Coords.OrderAt(b.X, b.Y, 0.6), b.Rot);
                }
                foreach (var h in tr.Holes)
                {
                    var p = S(h.Def.At.X + h.Def.Dir.X * 0.5, h.Def.At.Y + h.Def.Dir.Y * 0.5);
                    var a = h.Warned ? 1 : h.Revealed ? 0.6 : 0.15; var sc = h.Warned ? 2 : h.Revealed ? 1.6 : 1.2;
                    Place(Img(h, "spark"), p.X, p.Y - 26, 0xff6020, a, sc, sc, Coords.OrderAt(h.Def.At.X, h.Def.At.Y, 0.5));
                }
                foreach (var d in tr.Darts)
                {
                    var p = S(d.X, d.Y); var dir = S(d.Vx, d.Vy);
                    Place(Img(d, "arrow"), p.X, p.Y - 26, 0xffa060, 1, 1, 1, Coords.OrderAt(d.X, d.Y, 2), Math.Atan2(dir.Y, dir.X));
                }
                var warn = tr.WarnSec("floor");
                foreach (var pit in tr.Pits)
                {
                    var p = S(pit.Def.At.X, pit.Def.At.Y);
                    double sc = 0.55; uint tint = pit.Revealed ? 0xff7040u : 0x3a2a1au; double a = pit.Revealed ? 0.85 : 0.35;
                    if (pit.State == "crack") { var k = Math.Min(1, pit.T / warn); sc = 0.55 + 0.2 * k * k; tint = 0xff8040; a = 0.9; }
                    else if (pit.State == "open") { sc = 0.75; tint = 0xff8040; a = 0.9; Place(Img((pit, "hole"), "disc"), p.X, p.Y, 0x000000, 0.85, 0.6, 0.6, Coords.Order(-3500)); }
                    Place(Img(pit, "ring"), p.X, p.Y, tint, a, sc, sc, Coords.Order(-3600));
                }
            }
            // ---- 파괴 오브젝트: 드묾 빛 · 독가스 ----
            var br = s.Breakables;
            if (br != null)
            {
                foreach (var m in br.Objects)
                {
                    if (m.Dead || !br.Glows.Contains(m.Id)) continue;
                    var p = S(m.X, m.Y); var a = 0.35 + 0.15 * Math.Cos(clock * Math.PI / 0.9);
                    Place(Img(("glow", m.Id), "glow"), p.X, p.Y, 0xffd860, a, 1.4, 0.8, Coords.Order(-3500));
                }
                foreach (var g in br.Gases)
                {
                    var p = S(g.X, g.Y); var left = Math.Max(0, g.Until - w.Time);
                    floorG.FillEllipse(p.X, p.Y, g.R * 64, g.R * 32, 0x70c040, 0.22 * Math.Min(1, left));
                }
            }
            // ---- 발굴 흔적 ----
            var dig = s.Dig;
            foreach (var site in dig.Sites)
            {
                var p = S(site.X, site.Y);
                double a;
                if (site.Done) a = Math.Max(0, 0.95 * (1 - Math.Max(0, w.Time - site.DoneAt - 8) / 1.5));
                else if (!site.Revealed) a = 0;
                else a = 0.92 * Math.Min(1, (w.Time - site.RevealedAt) / 0.4 + (site.Hidden ? 0 : 1));
                var mound = Img(site, site.Done ? "dig_hole" : "dig_mound");
                var want = DigSprite(site.Done ? "dig_hole" : "dig_mound"); if (mound.sprite != want) mound.sprite = want;
                Place(mound, p.X, p.Y, 0xffffff, a, 1, 1, Coords.OrderAt(site.X, site.Y, -0.3));
                var since = w.Time - site.RevealedAt;
                if (site.Hidden && since < 1.6) Place(Img((site, "glow"), "glow"), p.X, p.Y, 0xffe0a0, 0.9 * (1 - since / 1.6) * (1 - since / 1.6), 0.9, 0.45, Coords.Order(-3500));
            }
            var r = dig.Active; if (r != null) DrawGauge(r, w);
            // ---- 우클릭 ----
            DrawRc(w);
            // ---- 무너진 갱 탈출 정신 집중 (web GameScene.updateChannel 그리기) ----
            var ch = s.ChannelProgress;
            if (ch != null)
            {
                var pl = w.Player; var sp = S(pl.X, pl.Y); var cy = sp.Y - PH(pl) - 18;
                gaugeG.StrokeCircle(sp.X, cy, 16, 5, 0x000000, 0.6);
                gaugeG.StrokeArc(sp.X, cy, 16, -Math.PI / 2, -Math.PI / 2 + Math.PI * 2 * ch.Value, 4, 0x8fd8ff, 1);
            }
            foreach (var m in s.Rc.Marks)
            {
                var p = S(m.X, m.Y); var a = 0.35 + 0.65 * (0.5 + 0.5 * Math.Cos(clock * Math.PI / 0.5));
                Place(Img(("mark", m.Id), "ring"), p.X, p.Y, m.Breakable?.Hazard == "gas" ? 0x90ff60u : 0xc060ffu, a, 0.7, 0.7, Coords.Order(-3500));
            }
            // 안 쓰인 그림 정리
            var drop = new List<object>();
            foreach (var kv in imgs) if (!seen.Contains(kv.Key)) { if (kv.Value) pool.Release(kv.Value.gameObject); drop.Add(kv.Key); }
            foreach (var k in drop) imgs.Remove(k);
            floorG.Apply(); rangeG.Apply(); rcG.Apply(); gaugeG.Apply();
        }

        void DrawGauge(DigSystem.DigRun r, World w)
        {
            var g = gaugeG; var site = r.Site; var sp = S(site.X, site.Y);
            double cx = sp.X, cy = sp.Y - 46; const double R = 17;
            double ToRad(double deg) => (deg - 90) * Math.PI / 180;
            g.FillCircle(cx, cy, R + 5, 0x140c06, 0.78);
            g.StrokeCircle(cx, cy, R, 4, 0x4a3a28, 1);
            if ((r.Phase != "ready" || site.Round > 0) && r.Zone.Width > 0)
                g.StrokeArc(cx, cy, R, ToRad(r.Zone.Start), ToRad(r.Zone.Start + r.Zone.Width), 5, 0xffd25a, r.Phase == "spin" ? 1 : 0.45);
            if (r.Phase == "spin")
            {
                var a = ToRad(Game.Core.Dig.NeedleAngle(r.T) ?? 360);
                g.Line(cx, cy, cx + Math.Cos(a) * (R + 2), cy + Math.Sin(a) * (R + 2), 2.5, 0xffffff, 1);
            }
            else if (r.Phase == "ready") g.FillTriangle(cx - 5, cy - 6, cx - 5, cy + 6, cx + 6, cy, 0xffe0a0, 0.6 + Math.Sin(w.Time * 8) * 0.3);
            if (r.FlashOk != null && w.Time - r.FlashAt < 0.35) g.StrokeCircle(cx, cy, R + 7, 3, r.FlashOk.Value ? 0x90ff80u : 0xff6040u, 1);
            g.FillCircle(cx, cy, 2.5, 0xffffff, 1);
            var rounds = (int)(double)Game.Core.Dig.DIG["rounds"];
            for (int i = 0; i < rounds; i++)
            {
                uint col = i >= site.Results.Count ? 0x6a5a48u : site.Results[i] ? 0x8cff70u : 0xff5a40u;
                g.FillCircle(cx - 12 + i * 12, cy + R + 11, 3.5, col, 1);
            }
        }

        void DrawRc(World w)
        {
            var rc = s.Rc; var p = w.Player; var g = rcG; var RC = RightClick.RC;
            // 작살 줄
            var end = rc.LineEnd();
            if (end != null)
            {
                var a = S(p.X, p.Y); var b = S(end.X, end.Y);
                g.Line(a.X, a.Y - 30, b.X, b.Y - 28, 2, 0x2a2018, 0.9); g.Line(a.X, a.Y - 30, b.X, b.Y - 28, 1, 0xd8c8a8, 0.9);
            }
            if (!rc.Held || rc.ActiveAction == null) return;
            var d = s.Ctrl.AimDir(); var a0 = Math.Atan2(d.Y, d.X);
            List<Vector2> Fan(double range, double half, int n, bool withCenter)
            {
                var pts = new List<Vector2>();
                if (withCenter) { var c0 = S(p.X, p.Y); pts.Add(new Vector2((float)c0.X, (float)c0.Y)); }
                for (int k = 0; k <= n; k++) { var a = a0 - half + 2 * half * k / n; var q = S(p.X + Math.Cos(a) * range, p.Y + Math.Sin(a) * range); pts.Add(new Vector2((float)q.X, (float)q.Y)); }
                return pts;
            }
            switch (rc.ActiveAction)
            {
                case "block":
                    {
                        var open = rc.ParryOpen;
                        g.StrokePoly(Fan(0.9, (double)RC["block"]["arcDeg"] / 2 * DEG, 16, false), false, open ? 4 : 2.5, open ? 0xffffffu : 0x9fc8ffu, open ? 1 : 0.75);
                        break;
                    }
                case "light":
                    {
                        var pts = Fan((double)RC["light"]["range"], (double)RC["light"]["arcDeg"] / 2 * DEG, 14, true);
                        g.FillPoly(pts, 0xffd080, 0.2 + Math.Sin(w.Time * 9) * 0.02);
                        g.StrokePoly(pts, true, 1, 0xffe0a0, 0.35);
                        break;
                    }
                case "charge":
                    {
                        var st = rc.ChargeStageNow; var sp = S(p.X, p.Y);
                        uint[] cols = { 0x9a8060, 0xffe0a0, 0xffc060, 0xff8a30 }; var col = cols[Math.Min(3, st)];
                        g.FillEllipse(sp.X, sp.Y, 50 + st * 10, 25 + st * 5, col, 0.12 + st * 0.08);
                        var frac = rc.ChargeT / (double)RC["charge"]["maxSec"];
                        g.StrokeArc(sp.X, sp.Y - PH(p) - 14, 10, -Math.PI / 2, -Math.PI / 2 + Math.PI * 2 * frac, 3, col, 0.9);
                        var rr = RightClick.ChargeStrike(st).Radius;
                        g.StrokePoly(Fan(rr, (double)RC["charge"]["arcDeg"] / 2 * DEG, 16, true), true, 1.5, col, 0.6);
                        break;
                    }
                case "aim":
                    {
                        var q = s.Ctrl.Runner.Params(s.Ctrl.Runner.MainId());
                        var range = (q.TryGetValue("range", out var qr) ? qr : 9) * (1 + (double)RC["aim"]["rangePct"] / 100);
                        var sway = RightClick.AimSway(rc.AimT) * DEG;
                        double dx = d.X * Math.Cos(sway) - d.Y * Math.Sin(sway), dy = d.X * Math.Sin(sway) + d.Y * Math.Cos(sway);
                        var a = S(p.X, p.Y); var b = S(p.X + dx * range, p.Y + dy * range);
                        var settled = rc.AimT >= (double)RC["aim"]["settleSec"];
                        g.Line(a.X, a.Y - 30, b.X, b.Y - 30, 1.5, settled ? 0xff5040u : 0xffb090u, settled ? 0.85 : 0.5);
                        g.FillCircle(b.X, b.Y - 30, 2.5, settled ? 0xff5040u : 0xffb090u, 0.9);
                        break;
                    }
            }
        }

        // 흙더미 · 판 구덩이 (web ensureDigTextures — 캔버스 2D 그리기를 Raster로)
        [ResetOnPlay] static readonly Dictionary<string, Sprite> digSprites = new Dictionary<string, Sprite>();
        static Sprite DigSprite(string key)
        {
            if (UnityCache.CacheGet(digSprites, key, out var sp) && sp) return sp;
            var c = new Game.Art.Canvas(44, 24);
            if (key == "dig_mound")
            {
                c.FillStyle(0x000000, 0.25); c.FillEllipse(22, 16, 40, 14);
                c.FillStyle(0x7a5a36, 1); c.FillEllipse(22, 13, 32, 14);
                c.FillStyle(0x9a7446, 1); c.FillEllipse(20, 11, 20, 9);
                c.FillStyle(0x5a4026, 1); foreach (var (x, y) in new[] { (12, 14), (28, 15), (24, 10), (16, 9), (31, 12) }) c.FillRect(x, y, 2, 1);
                c.FillStyle(0xc8b48a, 1); c.FillRect(25, 8, 3, 2);
            }
            else
            {
                c.FillStyle(0x6a4e30, 1); c.FillEllipse(22, 13, 36, 16);
                c.FillStyle(0x20140a, 1); c.FillEllipse(22, 13, 24, 10);
            }
            var tex = new Texture2D(44, 24, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.LoadRawTextureData(c.ToBytes(true)); tex.Apply();
            sp = Sprite.Create(tex, new Rect(0, 0, 44, 24), new Vector2(0.5f, 1 - 0.62f), Coords.PPU);
            digSprites[key] = sp; return sp;
        }

        public void Destroy() { if (root) UnityEngine.Object.Destroy(root.gameObject); }
    }
}
