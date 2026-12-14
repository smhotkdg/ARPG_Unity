// u0.15.0 잉크 이펙트 (Cartoon 스타일에서만): 바닥 잉크 얼룩 · 임팩트 프레임(흑백 반전) · 파티클 예산 · 연쇄 연출(번개·사슬·튕김·퍼짐) · 단계(cascadeTiers).
// 값은 fx.json "ink"(InkRules), 사용자 설정은 FxPrefs. 연출·소리 지연(hopDelay)만 있고 판정·Sim은 건드리지 않는다.
// 무작위는 연출 전용이라 UnityEngine.Random.
using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Runtime
{
    public class InkFx
    {
        readonly FxPool pool; readonly Transform root; readonly FxView fx;
        class Piece { public GameObject Go; public double T; public Func<double, bool> Step; }
        readonly List<Piece> pieces = new List<Piece>();
        readonly List<(double at, Action fn)> later = new List<(double, Action)>();
        readonly LinkedList<SpriteRenderer> splats = new LinkedList<SpriteRenderer>();
        ParticleSystem particles; ParticleSystem.Particle[] buf;
        SpriteRenderer darkLayer; double darkK, darkHold;
        double now, lastImpact = -9, overloadUntil, lastScribble = -9;
        public Settings Settings;
        /// <summary>연쇄 연출이 실제로 그려질 때 (HUD 연쇄 카운터): 깊이</summary>
        public Action<int> OnHop;
        /// <summary>조합 발견·발동 (HUD 배너): 이름, 처음인가, 색</summary>
        public Action<string, bool, string> OnCombo;
        /// <summary>통계 (디버그·성능 표): 예산을 넘어 지운 파티클, 지운 얼룩</summary>
        public int TrimmedParticles, TrimmedSplats, Impacts;

        public InkFx(FxView fx, FxPool pool, Transform root) { this.fx = fx; this.pool = pool; this.root = root; }
        public static bool On => ArtLib.IsCartoon;
        string Quality => FxPrefs.Quality(Settings);
        public int SplatCount => splats.Count;
        public int ParticleCount => particles ? particles.particleCount : 0;

        // ---------------- 매 프레임 ----------------
        public void Update(double dt)
        {
            now += dt;
            FxSheets.Low = InkRules.Quality(Quality) == "low";
            for (int i = later.Count - 1; i >= 0; i--) if (later[i].at <= now) { var f = later[i].fn; later.RemoveAt(i); try { f(); } catch (Exception e) { Debug.LogException(e); } }
            for (int i = pieces.Count - 1; i >= 0; i--)
            {
                var p = pieces[i]; p.T += dt;
                var alive = p.Go && p.Step(p.T);
                fx.Budget(p.Go, ref alive);
                if (!alive) { pool.Release(p.Go); pieces.RemoveAt(i); }
            }
            // 오래된 얼룩 지우기 (사라지는 중인 것은 Step이 지운다)
            while (splats.Count > 0 && !splats.First.Value) splats.RemoveFirst();
            UpdateDark(dt);
            FxBlend.Overload = now < overloadUntil;
        }
        void Run(GameObject go, Func<double, bool> step) => pieces.Add(new Piece { Go = go, Step = step });
        void After(double sec, Action fn) { if (sec <= 0) fn(); else later.Add((now + sec, fn)); }

        public void Clear()
        {
            foreach (var p in pieces) pool.Release(p.Go);
            pieces.Clear(); later.Clear(); splats.Clear();
            if (particles) particles.Clear();
            if (darkLayer) { pool.Release(darkLayer.gameObject); darkLayer = null; }
            darkK = 0; overloadUntil = 0; FxBlend.Overload = false;
        }

        // ---------------- 바닥 잉크 얼룩 ----------------
        /// <summary>바닥 얼룩 하나 (얼룩 상한을 넘으면 가장 오래된 것부터 지운다)</summary>
        public void Splat(double tx, double ty, uint color, double size)
        {
            if (!On || size <= 0) return;
            var p = Iso.TileToScreen(tx, ty);
            var sk = "ink_splat_" + Random.Range(0, 4);
            var sr = pool.Sprite(sk);
            // u0.18.1 잉크 얼룩 데칼 = splat_l · splat_s · drip (시트가 있으면)
            var ss = FxSheets.Fit(size >= 0.7 ? "fx_hit_splat_l" : Random.value < 0.25f ? "fx_hit_drip" : "fx_hit_splat_s", sk);
            if (ss != null) sr.sprite = ss;
            sr.transform.position = Coords.Screen(p.X + Random.Range(-4f, 4f), p.Y + Random.Range(-2f, 2f));
            sr.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0, 360f));
            var s = (float)size * Random.Range(0.8f, 1.2f); sr.transform.localScale = new Vector3(s, s * 0.55f, 1);
            sr.sortingOrder = Coords.FLOOR_ORDER + 3;
            var c = Coords.Col(color, 0.85f); sr.color = c;
            splats.AddLast(sr);
            var over = InkRules.Overflow(splats.Count, InkRules.SplatMax(Quality));
            for (int i = 0; i < over; i++) { var old = splats.First.Value; splats.RemoveFirst(); TrimmedSplats++; if (old) { var o = pieces.FindIndex(q => q.Go == old.gameObject); if (o >= 0) pieces.RemoveAt(o); pool.Release(old.gameObject); } }
            var fade = InkRules.SplatFade; var grow = 0.08;
            Run(sr.gameObject, t =>
            {
                var k = Math.Min(1, t / grow); var sc = s * (0.6 + 0.4 * k); sr.transform.localScale = new Vector3((float)sc, (float)(sc * 0.55), 1);
                var f = Math.Max(0, (t - fade * 0.6) / (fade * 0.4)); var col = c; col.a = (float)(0.85 * (1 - Math.Min(1, f))); sr.color = col;
                if (t >= fade) { splats.Remove(sr); return false; }
                return true;
            });
        }

        // ---------------- 임팩트 프레임 ----------------
        /// <summary>강한 타격: 1~2프레임 흑백 반전 (설정·품질·간격 확인)</summary>
        public bool Impact(bool force = false)
        {
            if (!On || fx.Cam == null || fx.Cam.Cam == null) return false;
            if (!force && (!FxPrefs.ImpactFrame(Settings) || !InkRules.ImpactAllowed(Quality) || now - lastImpact < InkRules.ImpactCooldown)) return false;
            if (!WorldConfig.I.Prefabs.HasKind("Fx_Invert")) return false;
            lastImpact = now; Impacts++;
            var go = pool.Spawn("Fx_Invert"); var sr = go.GetComponent<SpriteRenderer>();
            Cover(sr, 32700);
            int frames = Math.Max(1, InkRules.ImpactFrames), seen = 0;
            Run(go, t => { Cover(sr, 32700); return ++seen <= frames; });
            return true;
        }
        /// <summary>스프라이트 하나로 카메라 화면을 덮는다 (흰 점 그림 기준)</summary>
        void Cover(SpriteRenderer sr, int order)
        {
            var cam = fx.Cam.Cam; var h = cam.orthographicSize * 2.2f; var w = h * cam.aspect * 1.1f;
            var cp = cam.transform.position; sr.transform.position = new Vector3(cp.x, cp.y, 0);
            if (sr.sprite == null) sr.sprite = WorldConfig.I.WhitePixel;
            var b = sr.sprite ? sr.sprite.bounds.size : Vector3.one; if (b.x <= 0) b = Vector3.one;
            var pv = sr.sprite ? (sr.sprite.pivot / sr.sprite.pixelsPerUnit) : Vector2.zero;
            sr.transform.localScale = new Vector3(w / b.x, h / b.y, 1);
            // 피벗이 가운데가 아니면 화면 가운데로 옮긴다
            var off = new Vector3((pv.x - b.x / 2) * w / b.x, (pv.y - b.y / 2) * h / b.y, 0);
            sr.transform.position += off;
            sr.sortingOrder = order;
        }

        // ---------------- 파티클 (예산) ----------------
        ParticleSystem Particles()
        {
            if (particles) return particles;
            if (!WorldConfig.I.Prefabs.HasKind("Fx_InkParticles")) return null;
            particles = WorldConfig.I.Prefabs.Spawn("Fx_InkParticles", root, "InkParticles").GetComponent<ParticleSystem>();
            var tsa = particles.textureSheetAnimation; tsa.enabled = true; tsa.mode = ParticleSystemAnimationMode.Sprites;
            if (tsa.spriteCount == 0) tsa.AddSprite(ArtLib.Code("ink_dot")); else tsa.SetSprite(0, ArtLib.Code("ink_dot"));
            var main = particles.main; main.maxParticles = 4000;
            return particles;
        }
        /// <summary>잉크 방울·불씨 n개 (예산을 넘으면 오래되고 작은 것부터 지운다)</summary>
        public void Burst(double sx, double sy, uint color, int n, double speed = 1, double size = 1, double up = 0)
        {
            if (!On || n <= 0) return;
            var ps = Particles(); if (!ps) return;
            var budget = InkRules.Budget(Quality);
            var q = InkRules.Quality(Quality); if (q == "low") n = Math.Max(1, n / 3); else if (q == "med") n = Math.Max(1, n * 2 / 3);
            Trim(ps, budget, n);
            var ep = new ParticleSystem.EmitParams();
            var c = (Color32)Coords.Col(color, 1);
            for (int i = 0; i < n; i++)
            {
                var a = Random.Range(0, Mathf.PI * 2); var v = Coords.U(Random.Range(40f, 120f) * (float)speed);
                ep.position = Coords.Screen(sx, sy);
                ep.velocity = new Vector3(Mathf.Cos(a) * v, Mathf.Sin(a) * v * 0.6f + Coords.U((float)up), 0);
                ep.startSize = Coords.U(Random.Range(3f, 7f) * (float)size);
                ep.startLifetime = Random.Range(0.25f, 0.5f);
                ep.startColor = i % 5 == 4 ? new Color32(24, 24, 24, 255) : c;
                ps.Emit(ep, 1);
            }
        }
        void Trim(ParticleSystem ps, int budget, int incoming)
        {
            int count = ps.particleCount, over = count + incoming - budget;
            if (over <= 0) return;
            if (buf == null || buf.Length < ps.main.maxParticles) buf = new ParticleSystem.Particle[ps.main.maxParticles];
            int got = ps.GetParticles(buf);
            // 남은 수명 × 크기가 작은 것부터 (오래되고 작은 것)
            var idx = new List<int>(got); for (int i = 0; i < got; i++) idx.Add(i);
            idx.Sort((x, y) => (buf[x].remainingLifetime * buf[x].startSize).CompareTo(buf[y].remainingLifetime * buf[y].startSize));
            for (int i = 0; i < over && i < idx.Count; i++) { buf[idx[i]].remainingLifetime = -1; TrimmedParticles++; }
            ps.SetParticles(buf, got);
        }

        // ---------------- 연쇄 연출 ----------------
        /// <summary>연쇄 한 번 (Sim CascadeHop 이벤트 또는 데모). order = 같은 프레임 안 순서 → hopDelay × order 만큼 늦게 그린다</summary>
        public void Hop(double ax, double ay, double bx, double by, double h, int depth, string element, string kind, int order)
        {
            var delay = InkRules.HopDelay * Math.Max(0, order);
            After(delay, () => HopNow(ax, ay, bx, by, h, depth, element, kind));
        }
        void HopNow(double ax, double ay, double bx, double by, double h, int depth, string element, string kind)
        {
            var tier = InkRules.Tier(depth); var color = InkRules.ElementColor(element);
            Vec a = Iso.TileToScreen(ax, ay), b = Iso.TileToScreen(bx, by);
            double ay0 = a.Y - h, by0 = b.Y - h;
            switch (kind)
            {
                case "chain": case "tether": case "pull": Chain(a.X, ay0, b.X, by0, color, tier, kind == "pull" ? 0.32 : 0.45); break;
                case "bounce": case "split": Bolt(a.X, ay0, b.X, by0, color, tier, 0, 0.16); break;
                case "spread": case "detonate":
                    Burst(b.X, by0, color, (int)(14 * tier.Splat), 1.4, 1.1, -20);
                    Ring(b.X, b.Y, color, tier, kind == "detonate" ? 1.4 : 1); break;
                default: Bolt(a.X, ay0, b.X, by0, color, tier, 10, 0.22); break;   // lightning·chain 기본·echo
            }
            if (On && kind != "spread") { Burst(b.X, by0, color, (int)(6 * tier.Splat), 1, 1); Splat(bx, by, color, InkRules.SplatSize(false) * tier.Splat); }
            if (tier.Shake > 0) fx.Shake(tier.Shake, 120);
            if (tier.EdgeScribble && now - lastScribble > 0.2) { lastScribble = now; EdgeScribble(tier); }
            if (tier.Glow) { overloadUntil = now + 1.2; darkHold = 1.2; }
            if (tier.Darken > 0) darkK = Math.Max(darkK, tier.Darken);
            if (tier.Glow && depth == tier.Min) { Impact(); fx.OnSfx?.Invoke("overload", 0.9, 1, "sfx", 0); }
            OnHop?.Invoke(depth);
        }

        /// <summary>번개: 검은 외곽선 + 원소 색 심지, 0.05초마다 지그재그를 다시 만든다. jitter 0 = 곧은 튕김 궤적</summary>
        void Bolt(double x0, double y0, double x1, double y1, uint color, CascadeTier tier, double jitter, double life)
        {
            if (jitter > 0 && SheetBolt(x0, y0, x1, y1, color, tier, life)) return;
            if (!WorldConfig.I.Prefabs.HasKind("Fx_Lightning")) return;
            var lp = pool.Spawn("Fx_Lightning", null, "lightning").GetComponent<LightningParts>(); if (!lp) return;
            var go = lp.gameObject; go.transform.localPosition = Vector3.zero;
            int n = jitter > 0 ? 9 : 2; var pts = new Vector3[n];
            double reshape = 0;
            void Shape()
            {
                double dx = x1 - x0, dy = y1 - y0, len = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)), nx = -dy / len, ny = dx / len;
                for (int i = 0; i < n; i++)
                {
                    var t = i / (double)(n - 1); var j = (i == 0 || i == n - 1) ? 0 : (Random.value * 2 - 1) * jitter * (1 + tier.Index * 0.3);
                    pts[i] = Coords.Screen(x0 + dx * t + nx * j, y0 + dy * t + ny * j);
                }
                foreach (var l in new[] { lp.Outline, lp.Core }) if (l) { l.positionCount = n; l.SetPositions(pts); }
            }
            Shape();
            var white = Color.white; var core = Coords.Col(Brighten(color, tier.Bright), 1);
            var il = InkRules.BoltInk(tier.Width);   // u0.19.1 외곽선 4px + 심지 2px
            if (lp.Outline) { lp.Outline.widthMultiplier = Coords.U(il.Outline); lp.Outline.startColor = lp.Outline.endColor = new Color(0.08f, 0.08f, 0.08f, 1); lp.Outline.sortingOrder = FxView.FXO + 2; }
            if (lp.Core) { lp.Core.widthMultiplier = Coords.U(il.Core); lp.Core.startColor = lp.Core.endColor = core; lp.Core.sortingOrder = FxView.FXO + 3; FxBlend.Apply(lp.Core); }
            Run(go, t =>
            {
                if (jitter > 0 && t - reshape >= 0.05) { reshape = t; Shape(); }
                var k = Math.Min(1, t / life); var a = (float)(1 - k * k);
                if (lp.Outline) { var c = lp.Outline.startColor; c.a = a; lp.Outline.startColor = lp.Outline.endColor = c; }
                if (lp.Core) { var c = core; c.a = a; lp.Core.startColor = lp.Core.endColor = c; }
                return t < life;
            });
        }

        /// <summary>사슬: 고리 그림을 이어 붙여 흔들리게. 끝에서 조여드는 느낌으로 사라진다</summary>
        void Chain(double x0, double y0, double x1, double y1, uint color, CascadeTier tier, double life)
        {
            if (SheetChain(x0, y0, x1, y1, color, tier, life, life < 0.4)) return;
            var sr = pool.Sprite("chain_link"); if (!sr) return;
            double dx = x1 - x0, dy = y1 - y0, len = Math.Sqrt(dx * dx + dy * dy);
            var ang = Math.Atan2(dy, dx) * 180 / Math.PI;
            sr.drawMode = SpriteDrawMode.Tiled;
            var linkH = sr.sprite ? sr.sprite.bounds.size.y : 0.15f;
            sr.size = new Vector2(Coords.U((float)len), linkH * (float)tier.Width);
            sr.transform.position = Coords.Screen((x0 + x1) / 2, (y0 + y1) / 2);
            sr.color = Coords.Col(Brighten(color, 0.9), 1); sr.sortingOrder = FxView.FXO + 2;
            var ph = Random.value * 6;
            Run(sr.gameObject, t =>
            {
                sr.transform.rotation = ActorView.Rot(ang + Math.Sin(t * 30 + ph) * 3);
                var k = Math.Min(1, t / life); var c = sr.color; c.a = (float)(1 - k * k * k); sr.color = c;
                return t < life;
            });
        }

        void Ring(double sx, double sy, uint color, CascadeTier tier, double size)
        {
            var s = pool.Sprite("ring"); s.transform.position = Coords.Screen(sx, sy); s.sortingOrder = FxView.FXO;
            var c = Coords.Col(color, 1); s.color = c; var sc = size * tier.Width;
            Run(s.gameObject, t => { var k = Math.Min(1, t / 0.3); var e = 1 - Math.Pow(1 - k, 3); s.transform.localScale = new Vector3((float)(sc * (0.3 + 0.9 * e)), (float)(sc * (0.3 + 0.9 * e) * 0.55), 1); var cc = c; cc.a = (float)(1 - k); s.color = cc; return k < 1; });
        }

        /// <summary>6단계 이상: 화면 가장자리에 검은 낙서 몇 개</summary>
        void EdgeScribble(CascadeTier tier)
        {
            if (fx.Cam == null || fx.Cam.Cam == null) return;
            var cam = fx.Cam.Cam; var h = cam.orthographicSize; var w = h * cam.aspect; var cp = cam.transform.position;
            int n = tier.Glow ? 4 : 2;
            for (int i = 0; i < n; i++)
            {
                var sr = pool.Spawn("Fx_Sprite", null, "edgeScribble").GetComponent<SpriteRenderer>();
                sr.sprite = ArtLib.InkDecor("scribble", Random.Range(0, 2));
                var side = Random.Range(0, 4); float x = cp.x, y = cp.y;
                if (side == 0) { x -= w * 0.92f; y += Random.Range(-h, h) * 0.8f; } else if (side == 1) { x += w * 0.92f; y += Random.Range(-h, h) * 0.8f; }
                else if (side == 2) { y -= h * 0.9f; x += Random.Range(-w, w) * 0.8f; } else { y += h * 0.9f; x += Random.Range(-w, w) * 0.8f; }
                sr.transform.position = new Vector3(x, y, 0); sr.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0, 360f));
                var s = Random.Range(1.2f, 2.2f); sr.transform.localScale = new Vector3(s, s, 1);
                sr.color = new Color(0.1f, 0.1f, 0.1f, 0.8f); sr.sortingOrder = 32600;
                Run(sr.gameObject, t => { var c = sr.color; c.a = (float)(0.8 * (1 - Math.Min(1, t / 0.5))); sr.color = c; return t < 0.5; });
            }
        }

        /// <summary>폭주: 종이(바닥)가 어두워진다 — 바닥 바로 위 검은 판의 투명도</summary>
        void UpdateDark(double dt)
        {
            if (darkHold > 0) darkHold -= dt; else darkK = Math.Max(0, darkK - dt * 0.6);
            if (darkK <= 0.001) { if (darkLayer) { pool.Release(darkLayer.gameObject); darkLayer = null; } return; }
            if (!darkLayer)
            {
                if (fx.Cam == null || fx.Cam.Cam == null) return;
                darkLayer = pool.Spawn("Fx_Sprite", null, "paperDark").GetComponent<SpriteRenderer>();
                darkLayer.sprite = WorldConfig.I.WhitePixel;
            }
            Cover(darkLayer, Coords.FLOOR_ORDER + 6);
            darkLayer.color = new Color(0.05f, 0.04f, 0.06f, (float)darkK);
        }

        // ---------------- u0.18.1 이펙트 시트 연출 (그림이 없으면 false → 기존 코드 연출) ----------------
        /// <summary>이어 붙이는 조각 하나: 왼쪽 가운데 피벗 그림을 a→b로 반복(Tiled). 굵기 thickPx(화면 px)</summary>
        SpriteRenderer Strip(Sprite seg, double x0, double y0, double x1, double y1, double thickPx, uint color, int order)
        {
            var sr = pool.Spawn("Fx_Sprite", null, "fxStrip").GetComponent<SpriteRenderer>(); if (!sr) return null;
            sr.sprite = seg; sr.drawMode = SpriteDrawMode.Tiled; sr.tileMode = SpriteTileMode.Continuous;
            double dx = x1 - x0, dy = y1 - y0, len = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
            var h = seg.bounds.size.y; var k = Coords.U((float)thickPx) / Math.Max(1e-4f, h);
            sr.transform.position = Coords.Screen(x0, y0);
            sr.transform.rotation = ActorView.Rot(Math.Atan2(dy, dx) * 180 / Math.PI);
            sr.transform.localScale = new Vector3(k, k, 1);
            sr.size = new Vector2(Coords.U((float)len) / k, h);
            sr.color = Coords.Col(color, 1); sr.sortingOrder = order;
            return sr;
        }
        /// <summary>그림 하나를 잠깐 띄운다 (폭 px, 수명, 회전 도)</summary>
        SpriteRenderer Flash(Sprite sp, double sx, double sy, double px, uint color, int order, double life, double rotDeg = 0, double alpha = 1)
        {
            var sr = pool.Spawn("Fx_Sprite", null, "fxSheet").GetComponent<SpriteRenderer>(); if (!sr) return null;
            sr.sprite = sp; sr.transform.position = Coords.Screen(sx, sy); sr.transform.rotation = Quaternion.Euler(0, 0, (float)rotDeg);
            px = fx.CapPx(px);   // u0.19.1 화면 35% 상한 (폭주 제외)
            var w = sp.rect.width * Coords.PPU / sp.pixelsPerUnit; var s = (float)(px / Math.Max(1, w)); sr.transform.localScale = new Vector3(s, s, 1);
            var c = Coords.Col(color, (float)alpha); sr.color = c; sr.sortingOrder = order;
            Run(sr.gameObject, t => { var cc = c; cc.a = (float)(alpha * (1 - Math.Min(1, t / life))); sr.color = cc; return t < life; });
            if (px >= InkRules.BigPx && order > Coords.FLOOR_ORDER + 50) fx.AddBig(sr.gameObject);   // 바닥 그을음은 예산에서 뺀다
            return sr;
        }
        /// <summary>체인 번개: chain_seg_0/1을 길이에 맞춰 반복, chainSwap초마다 0↔1. 갈래 fork, 튀는 점 crackle</summary>
        bool SheetBolt(double x0, double y0, double x1, double y1, uint color, CascadeTier tier, double life)
        {
            var segs = FxSheets.Frames("fx_lightning_chain_seg"); if (segs.Length == 0) return false;
            var core = Brighten(color, tier.Bright);
            var sr = Strip(segs[0], x0, y0, x1, y1, 22 * tier.Width, core, FxView.FXO + 3); if (!sr) return false;
            double swap = 0; int idx = 0; var swapEvery = InkRules.ChainSwap;
            Run(sr.gameObject, t =>
            {
                if (t - swap >= swapEvery) { swap = t; idx = (idx + 1) % segs.Length; sr.sprite = segs[idx]; sr.flipY = Random.value < 0.5f; }
                var k = Math.Min(1, t / life); var c = sr.color; c.a = (float)(1 - k * k); sr.color = c;
                return t < life;
            });
            var dx = x1 - x0; var dy = y1 - y0;
            var fork = FxSheets.Get("fx_lightning_fork");
            if (fork != null && tier.Index >= 1) Flash(fork, x0 + dx * 0.55, y0 + dy * 0.55, 26 * tier.Width, core, FxView.FXO + 2, life * 0.8, Random.Range(0, 360f), 0.85);
            var cr = FxSheets.Get("fx_lightning_crackle");
            if (cr != null) Flash(cr, x1, y1, 30 * tier.Width, core, FxView.FXO + 4, life, Random.Range(0, 360f));
            return true;
        }
        /// <summary>사슬: chain_seg 반복(팽팽하면 chain_tense), 묶인 쪽에 shackle</summary>
        bool SheetChain(double x0, double y0, double x1, double y1, uint color, CascadeTier tier, double life, bool tense)
        {
            var seg = FxSheets.Get(tense ? "fx_blood_void_chain_tense" : "fx_blood_void_chain_seg") ?? FxSheets.Get("fx_blood_void_chain_seg");
            if (seg == null) return false;
            var col = Brighten(color, 0.9);
            var sr = Strip(seg, x0, y0, x1, y1, 14 * tier.Width, col, FxView.FXO + 2); if (!sr) return false;
            double dx = x1 - x0, dy = y1 - y0; var ang = Math.Atan2(dy, dx) * 180 / Math.PI; var ph = Random.value * 6;
            Run(sr.gameObject, t =>
            {
                sr.transform.rotation = ActorView.Rot(ang + Math.Sin(t * 30 + ph) * (tense ? 1 : 3));
                var k = Math.Min(1, t / life); var c = sr.color; c.a = (float)(1 - k * k * k); sr.color = c;
                return t < life;
            });
            var sh = FxSheets.Get("fx_blood_void_shackle");
            if (sh != null) Flash(sh, x1, y1, 22 * tier.Width, col, FxView.FXO + 3, life);
            return true;
        }
        /// <summary>낙뢰: sky_0~3 무작위로 깜빡이며 내리꽂고, 땅에 strike_crack, 남는 자국 scorch(데칼). 그림이 없으면 false</summary>
        public bool Strike(double tx, double ty, double r, uint color)
        {
            var sky = FxSheets.Frames("fx_lightning_sky"); if (sky.Length == 0) return false;
            var p = Iso.TileToScreen(tx, ty); var order = Coords.OrderAt(tx, ty, 3);
            var core = Brighten(InkRules.ElementColor("lightning"), 1.1);
            var b = pool.Spawn("Fx_Sprite", null, "strike").GetComponent<SpriteRenderer>(); if (!b) return false;
            var hPx = 200 + 40 * Math.Min(2, r);
            b.sprite = sky[Random.Range(0, sky.Length)]; b.transform.position = Coords.Screen(p.X, p.Y); b.transform.rotation = Quaternion.identity;
            var s0 = (float)(hPx / (b.sprite.rect.height * Coords.PPU / b.sprite.pixelsPerUnit)); b.transform.localScale = new Vector3(s0, s0, 1);
            var bc = Coords.Col(core, 1); b.color = bc; b.sortingOrder = order; fx.AddBig(b.gameObject);
            double flick = 0; const double life = 0.32;
            Run(b.gameObject, t =>
            {
                if (t - flick >= InkRules.ChainSwap && t < life * 0.6) { flick = t; b.sprite = sky[Random.Range(0, sky.Length)]; b.flipX = Random.value < 0.5f; }
                var k = Math.Max(0, (t - life * 0.5) / (life * 0.5)); var c = bc; c.a = (float)(1 - Math.Min(1, k)); b.color = c;
                return t < life;
            });
            var crack = FxSheets.Get("fx_lightning_strike_crack");
            if (crack != null) { var cs = Flash(crack, p.X, p.Y, 70 * Math.Max(0.8, r * 0.7), core, order + 1, 0.4); if (cs) cs.transform.localScale = new Vector3(cs.transform.localScale.x, cs.transform.localScale.y * 0.8f, 1); }
            var sc = FxSheets.Get("fx_lightning_scorch");
            if (sc != null)
            {
                var d = Flash(sc, p.X, p.Y, Iso.TILE_W * Math.Max(0.8, r) * 1.2, 0x2a2a2a, Coords.FLOOR_ORDER + 4, InkRules.SplatFade * 0.6, 0, 0.75);
                if (d) d.transform.localScale = new Vector3(d.transform.localScale.x, d.transform.localScale.y * 0.55f, 1);
            }
            Burst(p.X, p.Y - 10, core, 8, 1.3, 1);
            return true;
        }

        /// <summary>그림 여러 칸을 한 번 재생 (animFps, 끝 칸에서 사라짐)</summary>
        SpriteRenderer Anim(Sprite[] frames, double sx, double sy, double px, uint color, int order, double hold = 0.1)
        {
            if (frames.Length == 0) return null;
            var sr = Flash(frames[0], sx, sy, px, color, order, 999); if (!sr) return null;
            var life = frames.Length / InkRules.SheetFps + hold; var c = sr.color;
            pieces[pieces.Count - 1].Step = t =>
            {
                sr.sprite = frames[Math.Min(frames.Length - 1, (int)(t * InkRules.SheetFps))];
                var k = Math.Max(0, (t - (life - hold)) / Math.Max(0.01, hold)); var cc = c; cc.a = (float)(1 - Math.Min(1, k)); sr.color = cc;
                return t < life;
            };
            return sr;
        }
        /// <summary>폭발: blast_0~3 (그림이 없으면 아무것도 — 기존 고리·불꽃은 그대로)</summary>
        public void Blast(double tx, double ty, double r, string element)
        {
            if (!FxSheets.On) return;
            var a = FxSheets.Frames("fx_fire_blast"); if (a.Length == 0) return;
            var p = Iso.TileToScreen(tx, ty);
            var px = Iso.TILE_W * Math.Max(0.8, r) * 1.1;
            Anim(a, p.X, p.Y - 10, px, InkRules.ElementColor(element == "fire" ? "fire" : element), Coords.OrderAt(tx, ty, 2));
            // 터진 뒤 연기 (회색) · 불티
            var sm = FxSheets.Get("fx_hit_smoke_l"); var em = FxSheets.Get("fx_fire_embers");
            if (sm != null) After(a.Length / InkRules.SheetFps * 0.6, () => Flash(sm, p.X, p.Y - 24, px * 0.8, 0x9a9a9a, Coords.OrderAt(tx, ty, 1), 0.7, 0, 0.8));
            if (em != null && element == "fire") Flash(em, p.X, p.Y - 30, px * 0.7, InkRules.ElementColor("fire"), Coords.OrderAt(tx, ty, 3), 0.5);
        }
        /// <summary>하늘에서 떨어지는 것: 유성 → 운석 구덩이, 혜성 → 얼음 폭발, 우박 → 우박 덩이, 두꺼비 비 → 착지한 두꺼비 (불기둥은 SkillObjectView pillar)</summary>
        public void SkyDrop(double tx, double ty, double r, double delay, string kind)
        {
            if (!FxSheets.On) return;
            string fall, land; uint col; double size = Iso.TILE_W * Math.Max(0.6, r);
            switch (kind)
            {
                case "meteor_shower": fall = "fx_fire_meteor"; land = "fx_fire_crater"; col = InkRules.ElementColor("fire"); break;
                case "frost_comet": fall = "fx_frost_water_comet"; land = "fx_frost_water_crystal_burst"; col = InkRules.ElementColor("cold"); break;
                case "hailstorm": fall = "fx_frost_water_hailstone"; land = "fx_frost_water_hail_cluster"; col = InkRules.ElementColor("cold"); break;
                case "toad_rain": fall = "fx_plague_toad_fall"; land = "fx_plague_toad"; col = InkRules.ElementColor("poison"); break;
                default: return;
            }
            var fs = FxSheets.Get(fall); var ls = FxSheets.Get(land); if (fs == null) return;
            var p = Iso.TileToScreen(tx, ty); var order = Coords.OrderAt(tx, ty, 3);
            var dur = Math.Min(0.45, Math.Max(0.12, delay)); var start = Math.Max(0, delay - dur);
            var fallPx = size * (kind == "hailstorm" ? 0.35 : kind == "toad_rain" ? 0.55 : 0.8);
            var fromX = p.X - 120; var fromY = p.Y - 260; if (kind == "toad_rain" || kind == "hailstorm") { fromX = p.X; }
            After(start, () =>
            {
                var sr = Flash(fs, fromX, fromY, fallPx, col, order, 999); if (!sr) return;
                pieces[pieces.Count - 1].Step = t =>
                {
                    var k = Math.Min(1, t / dur); var e = k * k;
                    sr.transform.position = Coords.Screen(fromX + (p.X - fromX) * e, fromY + (p.Y - fromY) * e);
                    return t < dur;
                };
            });
            if (ls != null) After(delay, () => { var l = Flash(ls, p.X, p.Y, size * (kind == "toad_rain" ? 0.55 : 1.1), col, kind == "meteor_shower" ? Coords.FLOOR_ORDER + 5 : order, kind == "meteor_shower" ? 2.5 : 0.8); });
        }

        /// <summary>조합 배너 (HUD) + 소리</summary>
        public void Combo(string name, bool first, string css) { OnCombo?.Invoke(name, first, css); }

        static uint Brighten(uint rgb, double k)
        {
            if (k <= 1) return rgb;
            uint C(uint v) => (uint)Math.Min(255, v + (255 - v) * (k - 1) * 0.8);
            return C(rgb >> 16 & 255) << 16 | C(rgb >> 8 & 255) << 8 | C(rgb & 255);
        }
    }
}
