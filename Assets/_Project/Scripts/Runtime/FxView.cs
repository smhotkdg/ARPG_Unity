// view/fx.ts 이식: Sim이 쌓은 SimFx 이벤트를 매 프레임 꺼내 그린다 (피해 숫자·불꽃·링·궤적·흔들림 …).
// Phaser ADD 블렌드(경고 장판)는 FxBlend가 가산 재질로 바꾼다 (FeelSettings.AddBlend, u0.13.0). 무작위 값은 연출 전용이라 UnityEngine.Random.
using System;
using System.Collections.Generic;
using Game.Core;
using Game.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Runtime
{
    public class FxView
    {
        public const int FXO = 31000;   // 웹 FX_DEPTH
        static readonly double ISO_RX = 32 * Math.Sqrt(2), ISO_RY = 16 * Math.Sqrt(2);
        static JObject FX = Db.Raw("fx");

        class Piece { public GameObject Go; public double T; public Func<double, bool> Step; }
        readonly List<Piece> pieces = new List<Piece>();
        readonly Transform root;
        readonly Dictionary<int, GameObject> telegraphs = new Dictionary<int, GameObject>();
        readonly Dictionary<int, TMPro.TextMeshPro> numbers = new Dictionary<int, TMPro.TextMeshPro>();
        /// <summary>u0.19.1 대상마다 떠 있는 피해 숫자 줄 (최대 3줄, 새 숫자가 아래에 오고 이전 것은 위로 밀린다)</summary>
        readonly NumberStacks<TMPro.TextMeshPro> lines = new NumberStacks<TMPro.TextMeshPro>();
        /// <summary>대상의 지금 떠 있는 피해 숫자 줄 수 (테스트·디버그)</summary>
        public int NumberLines(int target) => lines.Count(target);
        public readonly Dictionary<FxKind, int> Counts = new Dictionary<FxKind, int>();
        /// <summary>u0.19.1 큰 이펙트 예산 (FxView·InkFx 공용, 최대 12개 · 넘치면 오래된 것부터 0.15초에 사라짐)</summary>
        public readonly BigFxBudget<GameObject> Big = new BigFxBudget<GameObject>();
        /// <summary>u0.19.2 지금 떠 있는 적 경고 영역 — 플레이어가 안에 있으면 경고 위에 그린다 (GameRunner)</summary>
        public readonly WarnZones Warns = new WarnZones();
        /// <summary>(x, y)가 적 경고 안인가 (잉크 스타일에서만 경고가 개체 위에 그려진다)</summary>
        public bool InWarning(double x, double y, double pad) => InkFx.On && Warns.Contains(x, y, pad);
        readonly List<SpriteRenderer> fadeSr = new List<SpriteRenderer>(8);
        readonly List<LineRenderer> fadeLr = new List<LineRenderer>(4);
        /// <summary>큰 이펙트로 등록 (잉크 화면에서만 예산을 쓴다)</summary>
        public void AddBig(GameObject go) { if (InkFx.On && go) Big.Add(go); }
        /// <summary>조각 갱신 뒤 예산 처리: 사라지는 중이면 불투명도를 곱하고, 다 사라졌으면 alive = false. 끝난 조각은 예산에서 뺀다</summary>
        public void Budget(GameObject go, ref bool alive)
        {
            if (alive && Big.Fading(go, out var k))
            {
                if (k <= 0) alive = false;
                else
                {
                    go.GetComponentsInChildren(fadeSr); foreach (var s in fadeSr) { var c = s.color; c.a *= k; s.color = c; }
                    go.GetComponentsInChildren(fadeLr); foreach (var l in fadeLr) { var c = l.startColor; c.a *= k; l.startColor = c; c = l.endColor; c.a *= k; l.endColor = c; }
                }
            }
            if (!alive) Big.Gone(go);
        }
        /// <summary>u0.19.1 한 이펙트의 화면 폭 상한 (화면 가로의 35%, 폭주 때는 제한 없음). px = 웹 픽셀</summary>
        public double CapPx(double px)
        {
            if (!InkFx.On || FxBlend.Overload || Cam == null || Cam.Cam == null) return px;
            var screenPx = Cam.Cam.orthographicSize * 2 * Cam.Cam.aspect * Coords.PPU;
            return Math.Min(px, screenPx * InkRules.MaxScreenShare);
        }
        public Func<Actor, ActorView> ViewOf;
        public Action<string, double, double, string, double> OnSfx;
        public Action<string, double?> OnRigPlay;
        public Action OnRigFire;
        /// <summary>u0.16.2 내가 낸 치명타 숫자 (표정)</summary>
        public Action OnPlayerCrit;
        public Action<string> OnRigPlayRc;
        public CameraRig Cam;
        public Settings Settings;
        double now;
        double lastShakeAt = -1, lastShakeK; double lastZoom = -1;

        public readonly FxPool Pool;
        /// <summary>u0.15.0 잉크 이펙트 (Cartoon): 얼룩·임팩트 프레임·파티클·연쇄 연출</summary>
        public readonly InkFx Ink;
        public FxView(Transform parent) { root = WorldConfig.I.Prefabs.Spawn("Group", parent, "Fx").transform; Pool = new FxPool(root); Ink = new InkFx(this, Pool, root); }
        /// <summary>내 이펙트 불투명도 (설정 fxOpacity) — Img·Alpha가 곱한다. 적 경고·피해 숫자는 곱하지 않는다</summary>
        static float mine = 1;
        static FeelSettings Feel => Tune.Feel;
        public int Live => pieces.Count;

        // ---------------- 도구 ----------------
        SpriteRenderer Img(string key, double sx, double sy, uint tint, int order, double alpha = 1)
        {
            var sr = Pool.Sprite(key); sr.transform.position = Coords.Screen(sx, sy);
            if (InkFx.On) tint = InkRules.Saturate(tint);
            sr.color = Coords.Col(tint, (float)alpha * mine); sr.sortingOrder = order;
            return sr;
        }
        /// <summary>u0.18.1 이펙트 시트 칸이 있으면 그 그림(코드 그림과 같은 폭), 없으면 코드 그림</summary>
        SpriteRenderer Img(string key, string sheet, double sx, double sy, uint tint, int order, double alpha = 1)
        {
            var sr = Img(key, sx, sy, tint, order, alpha);
            if (InkFx.On) { var sp = FxSheets.Fit(sheet, key); if (sp != null) sr.sprite = sp; }
            return sr;
        }
        double lastPow = -9;
        /// <summary>시트 칸으로 바뀐 납작한 그림(고리·원판 128×64)의 세로 보정: 코드 그림 세로/가로 ÷ 지금 그림 세로/가로</summary>
        static double YK(SpriteRenderer sr, string codeKey)
        {
            var code = ArtLib.Code(codeKey); var sp = sr.sprite;
            if (code == null || sp == null || sp == code) return 1;
            double ca = code.rect.height / code.rect.width, sa = sp.rect.height / sp.rect.width;
            return sa > 0 ? ca / sa : 1;
        }
        /// <summary>프리팹 안 스프라이트에 값 넣기 (그림이 비어 있으면 코드 그림)</summary>
        static SpriteRenderer Part(SpriteRenderer sr, string key, double sx, double sy, uint tint, int order, double alpha)
        {
            if (sr.sprite == null) sr.sprite = ArtLib.Code(key);
            sr.transform.position = Coords.Screen(sx, sy); sr.color = Coords.Col(tint, (float)alpha); sr.sortingOrder = order;
            return sr;
        }
        void Run(GameObject go, Func<double, bool> step) { pieces.Add(new Piece { Go = go, Step = step }); }
        /// <summary>단순 트윈: dur초 동안 k(0..1)를 set에 넘기고 끝나면 지운다</summary>
        void Tween(GameObject go, double dur, Action<double> set, double delay = 0, double keepAfter = 0)
            => Run(go, t => { var x = t - delay; if (x < 0) return true; set(dur <= 0 ? 1 : Math.Min(1, x / dur)); return x < dur + keepAfter; });
        static double CubicOut(double t) => 1 - Math.Pow(1 - t, 3);
        static double QuadOut(double t) => 1 - (1 - t) * (1 - t);
        static double BackOut(double t) { const double c1 = 1.70158, c3 = c1 + 1; return 1 + c3 * Math.Pow(t - 1, 3) + c1 * Math.Pow(t - 1, 2); }
        static double Bounce(double x) { const double n = 7.5625, d = 2.75; if (x < 1 / d) return n * x * x; if (x < 2 / d) { x -= 1.5 / d; return n * x * x + 0.75; } if (x < 2.5 / d) { x -= 2.25 / d; return n * x * x + 0.9375; } x -= 2.625 / d; return n * x * x + 0.984375; }
        static void Alpha(SpriteRenderer s, double a) { var c = s.color; c.a = (float)a * mine; s.color = c; }
        static void Scale(Component c, double sx, double sy) => c.transform.localScale = new Vector3((float)sx, (float)sy, 1);
        static void Pos(Component c, double sx, double sy) => c.transform.position = Coords.Screen(sx, sy);
        static Vec S(double tx, double ty) => Iso.TileToScreen(tx, ty);
        static double R(double a, double b) => a + Random.value * (b - a);

        /// <summary>u0.14.0 카툰 사망 "펑": 회색 연기 뭉치가 퍼지고 검은 고리 (화면만)</summary>
        public void Poof(double tx, double ty, double size = 1)
        {
            var p = S(tx, ty); var order = Coords.Order(Iso.DepthOf(tx, ty, 2.5));
            for (int i = 0; i < 7; i++)
            {
                var s = Img("glow", p.X, p.Y - 18, 0xd8d8d8, order, 0.9); Scale(s, 0.3, 0.3);
                var a = i / 7.0 * Math.PI * 2 + R(-0.3, 0.3); var r = R(14, 26) * size; var dur = R(0.3, 0.45);
                double x1 = p.X + Math.Cos(a) * r, y1 = p.Y - 18 + Math.Sin(a) * r * 0.6;
                Tween(s.gameObject, dur, k => { var c = CubicOut(k); Pos(s, p.X + (x1 - p.X) * c, p.Y - 18 + (y1 - p.Y + 18) * c); Scale(s, (0.3 + 0.6 * c) * size, (0.3 + 0.6 * c) * size); Alpha(s, 0.9 * (1 - k * k)); });
            }
            var ring = Img("ring", p.X, p.Y - 18, 0x202020, order + 1, 0.8);
            Tween(ring.gameObject, 0.25, k => { Scale(ring, (0.2 + 0.6 * k) * size, (0.2 + 0.6 * k) * size * 0.6); Alpha(ring, 0.8 * (1 - k)); });
        }

        // ---------------- 매 프레임 ----------------
        public void Update(double dt, SimFx fx, World w)
        {
            now += dt; Warns.Tick(now);
            Big.Max = InkRules.BigMax; Big.FadeSec = InkRules.BigFade; Big.Tick(dt);
            mine = (float)FxPrefs.Opacity(Settings); Ink.Settings = Settings;
            foreach (var e in fx.Events) { Counts[e.Kind] = (Counts.TryGetValue(e.Kind, out var n) ? n : 0) + 1; try { Handle(e, w); } catch (Exception ex) { Debug.LogException(ex); } }
            fx.Events.Clear();
            for (int i = pieces.Count - 1; i >= 0; i--)
            {
                var p = pieces[i]; p.T += dt;
                bool alive;
                if (!p.Go) alive = false; else alive = p.Step(p.T);
                Budget(p.Go, ref alive);
                if (!alive) { Pool.Release(p.Go); pieces.RemoveAt(i); }
            }
            Ink.Update(dt);
        }

        void Handle(FxEvent e, World w)
        {
            switch (e.Kind)
            {
                case FxKind.DamageNumber: DamageNumber(e); break;
                case FxKind.BumpNumber:
                    if (numbers.TryGetValue(e.Key, out var tm) && tm)
                    {
                        WorldText.Set(tm, $"{JsMath.Round(e.A)}{(e.Flag ? "!" : "")}", e.Flag ? Coords.Css("#ffe14a") : (Color?)null);
                    }
                    break;
                case FxKind.FloatingText: Floating(e.X, e.Y, e.H, e.Text, e.Css ?? "#ffffff", e.Scale <= 0 ? 16 : e.Scale); break;
                case FxKind.Callout: Callout(e); break;
                case FxKind.HitSpark:
                    {
                        var p = S(e.X, e.Y); var s = Img("spark", "fx_hit_impact_s", p.X, p.Y - e.H * 0.6, e.Color, FXO);
                        // u0.19.1 작은 타격 = 몸 높이의 0.6 이하
                        var sw = s.sprite ? s.sprite.rect.width * Coords.PPU / s.sprite.pixelsPerUnit : 0; var hf = InkFx.On && sw > 0 && e.H > 0 ? Math.Min(1, InkRules.HitBodyShare * e.H / (sw * 2.2)) : 1;
                        Tween(s.gameObject, 0.14, k => { var sc = (0.6 + 1.6 * k) * hf; Scale(s, sc, sc); Alpha(s, 1 - k); });
                        // u0.19.1 맞을 때는 튀김만 (바닥 얼룩은 처치 때만, fx.json ink.splat.hitSplat)
                        if (InkFx.On) { var ic = InkRules.StainColor(e.Color); if (InkRules.SplatOnHit) Ink.Splat(e.X, e.Y, ic, InkRules.SplatSize(false)); Ink.Burst(p.X, p.Y - e.H * 0.6, ic, 4, 0.8 * InkRules.SplatSpread, 0.8); }
                        break;
                    }
                case FxKind.DeathBurst:
                    DeathBurst(e);
                    if (InkFx.On)
                    {
                        // u0.19.1 처치 = 큰 얼룩 1 + 작은 방울 2 (흩뿌림 반경 절반)
                        var ic = InkRules.StainColor(e.Color); Ink.Splat(e.X, e.Y, ic, InkRules.SplatSize(true));
                        var sp = InkRules.SplatSpread;
                        for (int d = 0; d < InkRules.SplatKillDrops; d++) { var a = Random.Range(0, Mathf.PI * 2); Ink.Splat(e.X + Mathf.Cos(a) * 0.7 * sp, e.Y + Mathf.Sin(a) * 0.7 * sp, ic, InkRules.SplatDropSize); }
                        var dp = S(e.X, e.Y); Ink.Burst(dp.X, dp.Y - e.H * 0.5, ic, 8, 1.2 * sp, 1.0, -30 * sp);
                    }
                    break;
                case FxKind.CascadeHop: Ink.Hop(e.X, e.Y, e.X2, e.Y2, e.H, Math.Max(1, e.Count), e.Text, e.Css, e.Key); if (e.Count > 0) OnSfx?.Invoke(e.Css == "chain" || e.Css == "tether" || e.Css == "pull" ? "chain_bind" : e.Css == "spread" || e.Css == "detonate" ? "spread" : "zap_hop", 0.7, InkRules.Pitch(e.Count), "sfx", InkRules.HopDelay * Math.Max(0, e.Key)); break;
                case FxKind.Combo: Ink.Combo(e.Text, e.Flag, e.Css); OnSfx?.Invoke("combo_found", e.Flag ? 1 : 0.7, 1, "sfx", 0); break;
                case FxKind.Ring:
                    {
                        var p = S(e.X, e.Y); var s = Img(e.Flag ? "disc" : "ring", e.Flag ? null : e.R >= 2.5 ? "fx_hit_ring_crack" : "fx_hit_ring", p.X, p.Y, e.Color, Coords.Order(Iso.DepthOf(e.X, e.Y, -2)), e.Flag ? 0.5 : 1);
                        double d0 = e.R * ISO_RX * 2, cap = d0 > 0 ? CapPx(d0) / d0 : 1;
                        double sx = e.R * ISO_RX * 2 / 128 * cap, sy = e.R * ISO_RY * 2 / 64 * YK(s, "ring") * cap; var a0 = e.Flag ? 0.5 : 1;
                        if (e.R >= InkRules.BigTiles) AddBig(s.gameObject);
                        Tween(s.gameObject, e.Ms / 1000, k => { var c = CubicOut(k); Scale(s, sx * (0.3 + 0.7 * c), sy * (0.3 + 0.7 * c)); Alpha(s, a0 * (1 - c)); });
                        break;
                    }
                case FxKind.TelegraphCircle:
                    {
                        var p = S(e.X, e.Y); double sx = e.R * ISO_RX * 2 / 128, sy = e.R * ISO_RY * 2 / 64;
                        var tp = Pool.Spawn("Fx_Warning").GetComponent<TelegraphParts>(); var go = tp.gameObject; go.transform.localPosition = Vector3.zero;
                        // u0.15.0 잉크: 빨간 빗금 + 빨간 펜 외곽선, 항상 맨 위 (바닥 → 개체 → 내 이펙트 → 적 경고 → UI)
                        bool ink = InkFx.On; var tc = ink ? InkRules.Telegraph : e.Color; int to = ink ? FXO + 200 : -30000;
                        tp.Fill.sprite = ArtLib.Code(ink ? "hatch_disc" : "disc"); tp.Grow.sprite = ArtLib.Code("disc"); tp.Edge.sprite = ArtLib.Code("ring");
                        var b = Part(tp.Fill, "disc", p.X, p.Y, tc, to, ink ? 0.75 : 0.22); Scale(b, sx, sy);
                        var g = Part(tp.Grow, "disc", p.X, p.Y, tc, to + 1, ink ? 0.22 : 0.35); Scale(g, 0, 0);
                        var ed = Part(tp.Edge, "ring", p.X, p.Y, tc, to + 2, ink ? 1 : 0.9); Scale(ed, sx, sy);
                        FxBlend.Apply(tp.Fill, tp.Grow, tp.Edge);
                        var dur = Math.Max(0.05, e.Ms / 1000);
                        Warns.Circle(e.X, e.Y, e.R, now + dur);
                        Run(go, t => { var k = Math.Min(1, t / dur); if (g) Scale(g, sx * k, sy * k); return t < dur; });
                        break;
                    }
                case FxKind.TelegraphLine: TelegraphLine(e); break;
                case FxKind.ClearTelegraph: Warns.Clear(e.Key); if (telegraphs.TryGetValue(e.Key, out var tg)) { if (tg) Pool.Release(tg); telegraphs.Remove(e.Key); } break;
                case FxKind.Crack:
                    {
                        var p = S(e.X, e.Y); var d = Img("disc", "fx_hit_ring_crack", p.X, p.Y, e.Color, -29000, 0.7); var dy = YK(d, "disc"); Scale(d, 0.35, 0.35 * dy);
                        Tween(d.gameObject, 0.45, k => { Scale(d, 0.35 + 0.25 * k, (0.35 + 0.25 * k) * dy); Alpha(d, 0.7 * (1 - k)); });
                        for (int i = 0; i < 4; i++)
                        {
                            var x = p.X + R(-12, 12); var s = Img("shard", x, p.Y, 0x6a5a44, Coords.Order(Iso.DepthOf(e.X, e.Y, 3))); var up = R(16, 36);
                            Tween(s.gameObject, 0.36, k => { var q = k < 0.5 ? QuadOut(k * 2) : QuadOut(2 - k * 2); Pos(s, x, p.Y - up * q); });
                        }
                        break;
                    }
                case FxKind.LightBeam: LightBeam(e, w); break;
                case FxKind.Strike: if (!Ink.Strike(e.X, e.Y, e.R, e.Color)) LightBeam(e, w); break;
                case FxKind.SkyDrop: Ink.SkyDrop(e.X, e.Y, e.R, e.Ms / 1000, e.Text); break;
                case FxKind.Blast: Ink.Blast(e.X, e.Y, e.R, e.Text); break;
                case FxKind.Shake: Shake(e.A, e.Ms); break;
                case FxKind.ZoomPunch:
                    if (Settings?.ZoomFx == false) break;
                    if (now - lastZoom < (double)FX["zoomCooldown"]) break;
                    lastZoom = now; Cam?.ZoomPunch(e.A * (double)FX["zoomScale"], e.Ms / 1000); if (e.A >= InkRules.ImpactMinZoom - 1e-9) Ink.Impact(); break;
                case FxKind.ScreenFlash: Cam?.Flash(Coords.Col(e.Color, (float)e.A), e.Ms / 1000); break;
                case FxKind.Slash:
                    {
                        var p = S(e.X, e.Y); var s = Img("slash", e.Scale >= 1.3 ? "fx_hit_slash_thick" : "fx_hit_slash_thin", p.X, p.Y - e.H, e.Color, FXO - 1);
                        double a0 = e.A - 0.5 * e.Power, a1 = e.A + 0.5 * e.Power, ms = e.Ms / 1000, sc = e.Scale;
                        Run(s.gameObject, t =>
                        {
                            var k = CubicOut(Math.Min(1, t / (ms * 0.6)));
                            s.transform.rotation = ActorView.Rot((a0 + (a1 - a0) * k) * 180 / Math.PI);
                            Scale(s, sc * (0.55 + 0.35 * k), sc * (0.55 + 0.35 * k));
                            var fa = Math.Max(0, Math.Min(1, (t - ms * 0.35) / ms)); Alpha(s, 1 - fa);
                            return t < ms * 1.35;
                        });
                        break;
                    }
                case FxKind.Sparks:
                    {
                        var p = S(e.X, e.Y);
                        for (int i = 0; i < e.Count; i++)
                        {
                            var s = Img("spark", p.X, p.Y - e.H, e.Color, FXO); var sc = R(0.25, 0.6); Scale(s, sc, sc);
                            var a = R(0, Math.PI * 2); var d = R(20, 55) * e.Power; var dur = R(0.22, 0.38);
                            double x0 = p.X, y0 = p.Y - e.H, x1 = x0 + Math.Cos(a) * d, y1 = y0 + Math.Sin(a) * d * 0.6 + 10;
                            Tween(s.gameObject, dur, k => { var c = CubicOut(k); Pos(s, x0 + (x1 - x0) * c, y0 + (y1 - y0) * c); Scale(s, sc * (1 - c), sc * (1 - c)); Alpha(s, 1 - c); });
                        }
                        break;
                    }
                case FxKind.Afterimage:
                    {
                        var v = e.Actor != null ? ViewOf?.Invoke(e.Actor) : null; if (v == null || v.Body.sprite == null) break;
                        var go = Pool.Spawn("Fx_Afterimage", null, "afterimage");
                        go.transform.position = v.Body.transform.position; go.transform.rotation = v.Body.transform.rotation; go.transform.localScale = v.Body.transform.lossyScale;
                        var sr = go.GetComponent<SpriteRenderer>(); sr.sprite = v.Body.sprite; sr.flipX = v.Body.flipX; sr.sortingOrder = v.Parts.Group.sortingOrder - 4;
                        if (ActorView.FlashMat) { sr.sharedMaterial = ActorView.FlashMat; var mpb = new MaterialPropertyBlock(); mpb.SetFloat("_Flash", 1); mpb.SetColor("_FlashColor", Coords.Col(e.Color)); sr.SetPropertyBlock(mpb); }
                        sr.color = new Color(1, 1, 1, 0.55f);
                        Tween(go, e.Ms / 1000, k => Alpha(sr, 0.55 * (1 - k)));
                        break;
                    }
                case FxKind.GroundMarker:
                    {
                        var p = S(e.X, e.Y); var s = Img("ring", p.X, p.Y, e.Color, -29000, 0.9);
                        Tween(s.gameObject, 0.32, k => { var q = k * k * k; Scale(s, 0.45 - 0.35 * q, 0.45 - 0.35 * q); Alpha(s, 0.9 * (1 - q)); });
                        break;
                    }
                case FxKind.Dust:
                    {
                        var p = S(e.X, e.Y);
                        for (int i = 0; i < e.Count; i++)
                        {
                            // u0.19.2 잉크: 갈색 먼지 → 옅은 회색 잉크 연기 (흑백 규칙)
                            var s = Img("glow", "fx_hit_dust", p.X, p.Y, InkFx.On ? InkRules.Debris(e.Color) : e.Color, Coords.Order(Iso.DepthOf(e.X, e.Y, 2)), 0.55); Scale(s, 0.4, 0.4);
                            var a = R(0, Math.PI * 2); var r = R(16, 40) * e.R; var dur = R(0.35, 0.55);
                            double x1 = p.X + Math.Cos(a) * r, y1 = p.Y + Math.Sin(a) * r * 0.5 - 8;
                            Tween(s.gameObject, dur, k => { var c = CubicOut(k); Pos(s, p.X + (x1 - p.X) * c, p.Y + (y1 - p.Y) * c); Scale(s, 0.4 + 0.7 * c, 0.4 + 0.7 * c); Alpha(s, 0.55 * (1 - c)); });
                        }
                        break;
                    }
                case FxKind.Spikes:
                    {
                        var p = S(e.X, e.Y);
                        for (int i = 0; i < e.Count; i++)
                        {
                            var s = Img("spike", p.X + R(-16, 16), p.Y + R(-6, 6), 0xffffff, Coords.Order(Iso.DepthOf(e.X, e.Y, 1.5)));
                            var sx = R(0.7, 1.3); var sy = R(0.9, 1.5); s.transform.rotation = ActorView.Rot(R(-15, 15)); Scale(s, sx, 0);
                            Run(s.gameObject, t =>
                            {
                                if (t < 0.09) Scale(s, sx, sy * BackOut(t / 0.09));
                                else if (t >= 0.45) { var k = Math.Min(1, (t - 0.45) / 0.25); Scale(s, sx, sy * (1 - k)); Alpha(s, 1 - k); }
                                else Scale(s, sx, sy);
                                return t < 0.7;
                            });
                        }
                        break;
                    }
                case FxKind.Streak: StreakAt(S(e.X, e.Y).X, S(e.X, e.Y).Y - 30, e.A, e.Color, 1.6, 2, 0.26, true); break;
                case FxKind.Trail: StreakAt(S(e.X, e.Y).X, S(e.X, e.Y).Y - 30, e.A, e.Color, 0.7, 0.5, 0.16, false); break;
                case FxKind.MuzzleFlash:
                    {
                        var p = S(e.X, e.Y); var at = e.Flag;
                        double x = at ? e.X2 + Math.Cos(e.A) * 3 : p.X + Math.Cos(e.A) * 18, y = at ? e.Y2 + Math.Sin(e.A) * 3 : p.Y - 34 + Math.Sin(e.A) * 18;
                        var s = Img("spark", x, y, 0xffd060, FXO - 1); s.transform.rotation = ActorView.Rot(e.A * 180 / Math.PI); Scale(s, 2.2, 1.2);
                        Tween(s.gameObject, 0.09, k => { Alpha(s, 1 - k); Scale(s, 2.2 - 1.6 * k, 1.2); });
                        break;
                    }
                case FxKind.ShellCasing:
                    {
                        var p = S(e.X, e.Y); var side = Math.Cos(e.A) >= 0 ? -1 : 1;
                        double fx0 = e.Flag ? e.X2 : p.X, fy0 = e.Flag ? e.Y2 : p.Y - 34, x1 = p.X + side * (14 + Random.value * 8), yTop = fy0 - 14, yEnd = p.Y - 2 + Random.value * 4;
                        var go = Pool.Spawn("Fx_Shell", null, "shell");   // 색·크기·순서는 프리팹 (탄피 0xd8b050, 3×2px, FXO−2)
                        var sr = go.GetComponent<SpriteRenderer>();
                        Run(go, t =>
                        {
                            var x = fx0 + (x1 - fx0) * QuadOut(Math.Min(1, t / 0.32));
                            double y; if (t < 0.12) y = fy0 + (yTop - fy0) * QuadOut(t / 0.12); else y = yTop + (yEnd - yTop) * Bounce(Math.Min(1, (t - 0.12) / 0.2));
                            go.transform.position = Coords.Screen(x, y) - new Vector3(Coords.U(1.5), 0, 0);
                            if (t > 0.32 + 0.9) Alpha(sr, 1 - Math.Min(1, (t - 1.22) / 0.4));
                            return t < 1.62;
                        });
                        break;
                    }
                case FxKind.StuckArrow:
                    {
                        var p = S(e.X, e.Y); var s = Img("arrow", p.X + (Random.value - 0.5) * 10, p.Y - e.H * (0.35 + Random.value * 0.3), 0xffffff, Coords.Order(Iso.DepthOf(e.X, e.Y, 0.6)));
                        s.transform.rotation = ActorView.Rot(e.A * 180 / Math.PI); Scale(s, 0.8, 0.8);
                        Tween(s.gameObject, 0.3, k => Alpha(s, 1 - k), delay: 0.5);
                        break;
                    }
                case FxKind.Beam:
                    {
                        Vec a = S(e.X, e.Y), b = S(e.X2, e.Y2);
                        var bp = Pool.Spawn("Fx_Beam", null, "beam").GetComponent<BeamParts>(); var go = bp.gameObject;
                        // u0.19.1 잉크: 넓은 번짐 대신 검은 펜 외곽선 + 원소 색 몸통 + 흰 심지 (굵기 60%)
                        var ib = InkRules.BeamInk(e.R);
                        var ls = InkFx.On ? new[] { (ib.Outline, 1f, InkStyle.Ink), (ib.Body, 1f, e.Color), (ib.Core, 1f, 0xffffffu) }
                                          : new[] { (e.R * 2.2, 0.35f, e.Color), (e.R, 1f, e.Color), (Math.Max(1, e.R / 3), 1f, 0xffffffu) };
                        AddBig(go);
                        var lines = new[] { bp.Wide, bp.Body, bp.Core };
                        var lrs = new List<(LineRenderer l, float a)>();
                        int o = 0;
                        foreach (var (wd, al, c) in ls)
                        {
                            var l = lines[o]; l.positionCount = 2;
                            l.SetPosition(0, Coords.Screen(a.X, a.Y - e.H)); l.SetPosition(1, Coords.Screen(b.X, b.Y - e.H));
                            l.widthMultiplier = Coords.U(wd); l.startColor = l.endColor = Coords.Col(c, al); l.sortingOrder = FXO - 2 + o++;
                            lrs.Add((l, al));
                        }
                        Tween(go, e.Ms / 1000, k => { foreach (var (l, al) in lrs) { var c = l.startColor; c.a = (float)(al * (1 - k * k)); l.startColor = l.endColor = c; } });
                        break;
                    }
                case FxKind.Pool:
                    {
                        var p = S(e.X, e.Y); double sx = e.R * ISO_RX * 2 / 128, sy = e.R * ISO_RY * 2 / 64;
                        var s = Img("disc", p.X, p.Y, e.Color, -29500, 0.35); Scale(s, sx, sy); var dur = e.Ms / 1000;
                        if (e.R >= InkRules.BigTiles) AddBig(s.gameObject);
                        Run(s.gameObject, t => { Alpha(s, 0.35 * Math.Min(1, (dur - t) / 0.3)); return t < dur; });
                        break;
                    }
                // ---- ActorView ----
                case FxKind.Flash: ViewOf?.Invoke(e.Actor)?.Flash(e.Ms > 0 ? e.Ms : Feel.FlashMs); break;
                case FxKind.HitReact: ViewOf?.Invoke(e.Actor)?.HitReact(e.A, e.Flag); break;
                case FxKind.FallDown: ViewOf?.Invoke(e.Actor)?.FallDown(e.Ms); break;
                case FxKind.Lunge: ViewOf?.Invoke(e.Actor)?.AttackLunge(e.X, e.Y, e.R, e.Ms); break;
                case FxKind.Windup: ViewOf?.Invoke(e.Actor)?.Windup(e.Ms); break;
                case FxKind.ViewAnim: ViewOf?.Invoke(e.Actor)?.Anim(e.Text, e.Ms); break;
                case FxKind.Corpse: case FxKind.Rubble: Corpses.Add(e); break;
                case FxKind.Sfx: OnSfx?.Invoke(e.Text, e.Vol, e.Pitch, e.Bus, e.Delay); break;
                case FxKind.RigPlay: OnRigPlay?.Invoke(e.Text, e.Ms >= 0 ? e.Ms : (double?)null); break;
                case FxKind.RigFire: OnRigFire?.Invoke(); break;
                case FxKind.RigPlayRc: OnRigPlayRc?.Invoke(e.Text); break;
            }
        }
        /// <summary>시체·잔해 이벤트 — 엔티티 뷰가 몬스터 뷰를 치울 때 꺼내 쓴다</summary>
        public readonly List<FxEvent> Corpses = new List<FxEvent>();

        void DamageNumber(FxEvent e)
        {
            if (Settings?.DamageNumbers == "off") return;
            var p = S(e.X, e.Y); bool crit = e.Flag, reaction = e.Count == 1, big = crit || reaction;
            if (crit && !e.Flag2) OnPlayerCrit?.Invoke();
            // u0.18.1 큰 치명 = pow (0.3초에 한 번)
            if (crit && !e.Flag2 && InkFx.On && now - lastPow > 0.3 && FxSheets.Has("fx_hit_pow"))
            {
                lastPow = now; var pw = Img("spark", "fx_hit_pow", p.X, p.Y - e.H * 0.7, InkRules.ElementColor("fire"), FXO + 1);
                Tween(pw.gameObject, 0.22, k => { var sc = 1.2 + 0.8 * CubicOut(k); Scale(pw, sc, sc); Alpha(pw, 1 - k * k); });
            }
            var F = Feel;
            var color = e.Css != null ? Coords.Css(e.Css) : e.Flag2 ? F.HurtColor : crit ? F.CritColor : F.NumberColor;
            // u0.15.0 잉크: 손글씨 글꼴, 보통 = 검정 · 치명타 = 빨강(크게) · 원소 = 원소 색
            bool ink = InkFx.On; Color? shadow = null;
            if (ink)
            {
                // u0.19.1 일반 = 작은 회색 잉크 · 치명타 = 빨강 크게 · 내가 받은 피해 = 머플러 빨강 · 원소 = 원소 색
                color = e.Css != null ? Coords.Col(InkRules.Saturate(InkRules.Css(e.Css)), 1) : e.Flag2 ? InkStyle.C(InkStyle.Muffler) : crit ? Coords.Col(0xd8202a, 1) : InkStyle.C(InkStyle.Gray1);
                shadow = new Color(1, 1, 1, 0.9f);
            }
            double x0 = p.X + (ink ? 0 : Random.Range(-F.NumberJitter, F.NumberJitter + 1)), y0 = p.Y - e.H - (reaction ? 18 : 6);
            var size = (reaction ? F.ReactionSize : crit ? F.CritSize : F.NumberSize) * (ink ? (crit || e.Flag2 ? 1.5 : 1.0) : 1);
            var t = Pool.Text($"{JsMath.Round(e.A)}{(crit ? "!" : "")}", size, color, InkStyle.WorldText);
            if (ink) WorldText.UseFont(t, WorldConfig.I.InkFont);
            if (e.Key != 0) numbers[e.Key] = t;
            // u0.19.1 같은 대상의 숫자는 위로 쌓는다 (최대 3줄, 넘으면 가장 오래된 것이 빨리 사라짐). 대상 = key/2 (Sim 합산 키), 없으면 쌓지 않음
            int target = e.Key != 0 ? e.Key / 2 : e.Flag2 ? -1 : 0;
            var line = ink && target != 0 ? lines.Push(target, t, now) : null;
            var go = t.gameObject; var baseS = go.transform.localScale.x; double dx = Random.Range(-F.NumberDrift, F.NumberDrift + 1), rise = big ? F.BigRise : F.NumberRise, dur = big ? F.BigDur : F.NumberDur, delay = big ? F.BigDelay : 0;
            double s0 = big ? 0.4 : 0.6, s1 = big ? 1.3 : 1.05, sd = big ? 0.12 : 0.09; var key = e.Key;
            if (ink) dx = 0;
            Run(go, tt =>
            {
                var sk = s0 + (s1 - s0) * BackOut(Math.Min(1, tt / sd)); go.transform.localScale = Vector3.one * (float)(baseS * sk);
                var k = Math.Max(0, Math.Min(1, (tt - delay) / dur)); var c = CubicOut(k);
                double lift = 0, killA = 1;
                if (line != null) { line.Lift += (line.LiftTo - line.Lift) * 0.35; lift = line.Lift; if (line.KilledAt >= 0) killA = Math.Max(0, 1 - (now - line.KilledAt) / 0.15); }
                go.transform.position = Coords.Screen(x0 + dx * c, y0 - rise * c - lift);
                var col = t.color; col.a = (float)((1 - k) * killA); WorldText.Set(t, t.text, col, shadow);
                var alive = tt < delay + dur && killA > 0;
                if (!alive) { if (key != 0 && numbers.TryGetValue(key, out var cur) && cur == t) numbers.Remove(key); lines.Remove(line); }
                return alive;
            });
        }
        void Floating(double tx, double ty, double h, string text, string color, double size)
        {
            var p = S(tx, ty); var t = Pool.Text(text, size, Coords.Css(color), InkStyle.WorldText + 1);
            double y0 = p.Y - h - 10;
            Run(t.gameObject, tt => { var k = Math.Min(1, tt / 1.1); var c = CubicOut(k); t.transform.position = Coords.Screen(p.X, y0 - 40 * c); var col = t.color; col.a = (float)(1 - c); WorldText.Set(t, t.text, col); return k < 1; });
        }
        void Callout(FxEvent e)
        {
            if (e.Flag && InkFx.On) return;   // u0.19.1 조합·반응 이름은 위 배너에만 (style-guide 동시 노출)
            var p = S(e.X, e.Y); var t = Pool.Text(e.Text, 22, Coords.Css(e.Css ?? "#ffffff"), InkStyle.WorldText + 2);
            var baseS = t.transform.localScale.x; double y0 = p.Y - e.H - 28;
            Run(t.gameObject, tt =>
            {
                var s = 0.5 + 0.6 * BackOut(Math.Min(1, tt / 0.12)); t.transform.localScale = Vector3.one * (float)(baseS * s);
                var k = Math.Max(0, Math.Min(1, (tt - 0.38) / 0.45));
                t.transform.position = Coords.Screen(p.X, y0 - 26 * k); var col = t.color; col.a = (float)(1 - k); WorldText.Set(t, t.text, col);
                return tt < 0.83;
            });
        }
        void DeathBurst(FxEvent e)
        {
            var p = S(e.X, e.Y);
            // u0.19.2 잉크: 몬스터 색(갈색·초록) 조각 → 흑·회색 잉크 조각(fxp_shard), 수명 짧게 (플레이 점검 C3)
            bool ink = InkFx.On; var col = ink ? InkRules.Debris(e.Color) : e.Color; var life = ink ? InkRules.DebrisLife : 1.1; var tk = life / 1.1;
            for (int i = 0; i < e.Count; i++)
            {
                double x0 = p.X + R(-8, 8), y0 = p.Y - R(4, Math.Max(5, e.H));
                var s = Img("shard", "fxp_shard", x0, y0, col, Coords.Order(Iso.DepthOf(e.X, e.Y, 2))); var sc = R(0.8, 1.8); Scale(s, sc, sc);
                var ang0 = R(0, 360); var a = R(0, Math.PI * 2); var d = R(18, 50);
                double x1 = x0 + Math.Cos(a) * d, y1 = p.Y + Math.Sin(a) * d * 0.5 + R(-2, 6), up = R(10, 26);
                Run(s.gameObject, t0 =>
                {
                    var t = t0 / tk;   // 잉크: 같은 움직임을 짧은 수명에 맞춰 빠르게
                    var x = x0 + (x1 - x0) * QuadOut(Math.Min(1, t / 0.42));
                    double y; if (t < 0.16) y = y0 - up * QuadOut(t / 0.16); else y = (y0 - up) + (y1 - (y0 - up)) * Bounce(Math.Min(1, (t - 0.16) / 0.26));
                    Pos(s, x, y);
                    var f = Math.Max(0, Math.Min(1, (t - 0.6) / 0.5)); Alpha(s, 1 - f); s.transform.rotation = ActorView.Rot(ang0 + 180 * f);
                    return t < 1.1;
                });
            }
            var dust = Img("disc", p.X, p.Y, 0x000000, Coords.Order(Iso.DepthOf(e.X, e.Y, -5)), 0.35); Scale(dust, 0.1, 0.1);
            Tween(dust.gameObject, 0.5, k => { Scale(dust, 0.1 + 0.45 * k, 0.1 + 0.45 * k); Alpha(dust, 0.35 * (1 - k)); });
        }
        void TelegraphLine(FxEvent e)
        {
            double dx = e.X2 - e.X, dy = e.Y2 - e.Y; var len = JsMath.Hypot(dx, dy); if (len == 0) len = 1;
            double nx = -dy / len * e.R / 2, ny = dx / len * e.R / 2;
            var pts = new[] { S(e.X + nx, e.Y + ny), S(e.X2 + nx, e.Y2 + ny), S(e.X2 - nx, e.Y2 - ny), S(e.X - nx, e.Y - ny) };
            var lp = Pool.Spawn("Fx_WarningLine", null, "telegraphLine").GetComponent<LineFxParts>(); var go = lp.gameObject; go.transform.localPosition = Vector3.zero;
            // 채움: 네 점 다각형 메시 (풀에서 다시 쓰면 메시도 다시 쓴다)
            bool ink = InkFx.On; var tc = ink ? InkRules.Telegraph : e.Color;
            var mf = lp.Fill; var mr = lp.FillRenderer; mr.sortingOrder = ink ? FXO + 200 : -29998;
            var m = mf.sharedMesh; if (m == null) { m = new Mesh(); mf.sharedMesh = m; } m.Clear();
            m.vertices = Array.ConvertAll(pts, q => Coords.Screen(q.X, q.Y)); m.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };
            var col = Coords.Col(tc, ink ? 0.22f : 0.3f); m.colors = new[] { col, col, col, col }; m.uv = new[] { Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero };
            var l = lp.Edge; l.positionCount = 4;
            for (int i = 0; i < 4; i++) l.SetPosition(i, Coords.Screen(pts[i].X, pts[i].Y));
            l.widthMultiplier = Coords.U(ink ? 3 : 2); l.startColor = l.endColor = Coords.Col(tc, ink ? 1f : 0.9f); l.sortingOrder = ink ? FXO + 201 : -29997;
            FxBlend.Apply(mr, l);
            if (e.Key != 0) { if (telegraphs.TryGetValue(e.Key, out var old) && old) Pool.Release(old); telegraphs[e.Key] = go; }
            var dur = e.Ms / 1000;
            Warns.Line(e.Key, e.X, e.Y, e.X2, e.Y2, e.R, dur > 0 ? now + dur : double.PositiveInfinity);
            if (dur > 0) Run(go, t => t < dur);
        }
        void LightBeam(FxEvent e, World w)
        {
            var p = S(e.X, e.Y);
            var beam = Img("beam", p.X, p.Y + 4, e.Color, Coords.Order(Iso.DepthOf(e.X, e.Y, 0.5))); Scale(beam, 1, 0);
            var glow = Img("disc", p.X, p.Y, e.Color, -28000, 0.35); Scale(glow, 0.5, 0.5);
            glow.transform.SetParent(beam.transform, true);
            double ex = e.X, ey = e.Y;
            Run(beam.gameObject, t =>
            {
                Scale(beam, 1, BackOut(Math.Min(1, t / 0.3)));
                if (t > 0.3) Alpha(beam, 0.55 + 0.45 * (0.5 + 0.5 * Math.Cos((t - 0.3) / 0.9 * Math.PI)));
                var g = 0.5 + 0.5 * (1 - Math.Cos(t / 0.9 * Math.PI)) / 2 * 2; glow.transform.localScale = new Vector3((float)(0.5 + 0.2 * (g - 0.5)), (float)(0.5 + 0.2 * (g - 0.5)), 1);
                // 아이템이 사라지면 같이 사라진다 (웹: 반환값 destroy)
                return LootAt == null || LootAt(ex, ey);
            });
        }
        /// <summary>(tx,ty)에 아직 전리품이 있는지 — 빛기둥 수명</summary>
        public Func<double, double, bool> LootAt;
        void StreakAt(double x, double y, double rot, uint color, double sx, double sy, double dur, bool shrinkY)
        {
            var s = Img("streak", x, y, color, FXO - 2, shrinkY ? 1 : 0.7);
            // origin (0, 0.5): 스프라이트 피벗이 가운데라 위치를 반 폭만큼 회전 방향으로 민다
            var ang = rot + Math.PI; var half = 32 * sx;
            Pos(s, x + Math.Cos(ang) * half, y + Math.Sin(ang) * half); s.transform.rotation = ActorView.Rot(ang * 180 / Math.PI); Scale(s, sx, sy);
            var a0 = shrinkY ? 1 : 0.7;
            Tween(s.gameObject, dur, k => { Alpha(s, a0 * (1 - k)); if (shrinkY) Scale(s, sx, sy * (1 - 0.85 * k)); else { var nsx = sx * (1 - 0.71 * k); Scale(s, nsx, sy); var h = 32 * nsx; Pos(s, x + Math.Cos(ang) * h, y + Math.Sin(ang) * h); } });
        }

        public void Shake(double intensity, double ms)
        {
            var levels = (JArray)FX["levels"]; var lvl = (int)Math.Max(0, Math.Min(levels.Count - 1, Settings?.Shake ?? 1));
            var sc = (double)levels[lvl]; if (sc <= 0) return;
            var k = Math.Min((double)FX["maxIntensity"], intensity * (double)FX["baseScale"] * sc) * Feel.ShakeMul;
            if (now - lastShakeAt < (double)FX["cooldown"] && k <= lastShakeK) return;
            lastShakeAt = now; lastShakeK = k;
            Cam?.Shake(k, ms / 1000);
        }

        public void Clear()
        {
            foreach (var p in pieces) Pool.Release(p.Go);
            pieces.Clear();
            foreach (var t in telegraphs.Values) if (t) Pool.Release(t);
            telegraphs.Clear(); Warns.ClearAll(); numbers.Clear(); lines.Clear(); Corpses.Clear(); Big.Clear();
            Ink.Clear();
        }
    }
}
