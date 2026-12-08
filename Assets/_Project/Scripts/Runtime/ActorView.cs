// view/ActorView.ts 이식: 그림자·몸체·체력바·무력화 게이지·라벨·방패, 피격 번쩍임·찌그러짐·돌진·준비 자세·넘어짐.
// 좌우 반전은 SpriteRenderer.flipX 하나만 쓴다 (배율은 늘 양수 — 웹 v0.19.1 규칙).
// Phaser 각도(시계 방향 +)는 Unity z 회전(반시계 +)과 부호가 반대 → Rot()에서 한 번만 뒤집는다.
using System;
using System.Collections.Generic;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Runtime
{
    public class ActorView
    {
        public readonly GameObject Root;
        public readonly SpriteRenderer Body;
        readonly SpriteRenderer shadow;
        readonly SpriteRenderer hpBg, hpFill, stgBg, stgFill;
        readonly TMPro.TextMeshPro label;
        readonly SortingGroup group;
        public readonly List<SpriteRenderer> Extras = new List<SpriteRenderer>();
        readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        public readonly double BaseScale;
        public double Height;
        readonly bool flying;
        readonly float bob = UnityEngine.Random.value * Mathf.PI * 2;
        Color? baseTint, statusTint;
        double flashLeft;
        /// <summary>리그가 더하는 몸 밀림(px, 화면)</summary>
        public Vector2 RigOffset;
        public double Lift;
        Vector2 lunge;
        // 몸 트윈 상태
        double scaleX = 1, scaleY = 1, angle;   // 배율은 BaseScale 곱하기 전, 각도는 Phaser 도(시계 +)
        readonly List<Tw> tweens = new List<Tw>();
        public bool Tweening => tweens.Count > 0;
        SpriteRenderer shieldImg, guardImg;

        class Tw { public double T, Dur, Delay; public bool Yoyo; public Func<double, double> Ease; public Action<double> Set; public Action Done; }

        public static Material FlashMat;
        static Sprite white;
        public static Sprite White { get { if (white == null) { var t = new Texture2D(1, 1) { filterMode = FilterMode.Point }; t.SetPixel(0, 0, Color.white); t.Apply(); white = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0, 0.5f), 1); } return white; } }

        public ActorView(Transform parent, string name, Sprite sprite, double scale = 1, bool hpBar = false, string labelText = null, string labelColor = null, Color? tint = null, bool flying = false, bool bigShadow = false)
        {
            if (FlashMat == null) { var sh = Resources.Load<Shader>("Shaders/SpriteFlash"); if (sh != null) FlashMat = new Material(sh); }
            Root = new GameObject(name); Root.transform.SetParent(parent, false);
            group = Root.AddComponent<SortingGroup>();
            BaseScale = scale; this.flying = flying;
            shadow = Child("shadow", ArtLib.Code("shadow"), -20);
            shadow.transform.localScale = Vector3.one * (float)(scale * (bigShadow ? 2 : 1));
            Body = Child("body", sprite, 0);
            if (FlashMat != null) Body.sharedMaterial = FlashMat;
            Height = sprite != null ? (sprite.rect.height - sprite.pivot.y) * scale : 60;
            baseTint = tint;
            if (hpBar)
            {
                var y = -Height - 8;
                hpBg = Rect(0, y, 40, 5, new Color(0, 0, 0, 0.7f), 50, center: true);
                hpFill = Rect(-19, y, 38, 3, Coords.Col(0xd22d2d), 51);
                hpBg.enabled = hpFill.enabled = false;
                stgBg = Rect(0, y + 5, 40, 3, new Color(0, 0, 0, 0.7f), 50, center: true);
                stgFill = Rect(-19, y + 5, 38, 2, Coords.Col(0xffd030), 51);
                stgBg.enabled = stgFill.enabled = false;
            }
            if (labelText != null)
            {
                label = WorldText.Make(Root.transform, labelText, 13, Coords.Css(labelColor ?? "#ffffff"), 60);
                label.transform.localPosition = Coords.Screen(0, -Height - 22);
            }
            RestoreTint();
        }

        SpriteRenderer Child(string n, Sprite s, int order)
        {
            var go = new GameObject(n); go.transform.SetParent(Root.transform, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.sortingOrder = order;
            return sr;
        }
        /// <summary>웹 rectangle: (x,y)=왼쪽 가운데(center면 가운데), w×h px</summary>
        SpriteRenderer Rect(double x, double y, double w, double h, Color c, int order, bool center = false)
        {
            var sr = Child("rect", White, order); sr.color = c;
            sr.transform.localPosition = Coords.Screen(center ? x - w / 2 : x, y);
            sr.transform.localScale = new Vector3(Coords.U(w), Coords.U(h), 1);
            return sr;
        }
        static void SetW(SpriteRenderer sr, double w) { var s = sr.transform.localScale; s.x = Coords.U(w); sr.transform.localScale = s; }

        public void SetPosition(double tx, double ty, double nowMs, double depthBias = 1)
        {
            Root.transform.position = Coords.Tile(tx, ty);
            group.sortingOrder = Coords.Order(Iso.DepthOf(tx, ty, depthBias));
            var bobY = flying ? -18 + Math.Sin(nowMs / 120 + bob) * 5 : 0;
            Body.transform.localPosition = Coords.Screen(lunge.x + RigOffset.x, lunge.y + bobY - Lift + RigOffset.y);
        }
        public Vector3 BodyLocalPx => new Vector3(Body.transform.localPosition.x * Coords.PPU, -Body.transform.localPosition.y * Coords.PPU, 0);
        public void SetFacing(double dx) { if (Math.Abs(dx) > 0.01) Body.flipX = dx < 0; }
        public void SetHp(double ratio)
        {
            if (hpFill == null) return;
            var show = ratio < 0.999 && ratio > 0;
            hpBg.enabled = hpFill.enabled = show;
            SetW(hpFill, 38 * Math.Max(0, ratio));
        }
        public void SetStagger(double ratio, bool active, double nowMs)
        {
            if (stgBg == null) return;
            var show = ratio > 0.01 || active;
            stgBg.enabled = stgFill.enabled = show;
            SetW(stgFill, 38 * Math.Min(1, ratio));
            var c = Coords.Col(active ? 0xfff6a0u : 0xffd030u); c.a = active ? (float)(0.6 + 0.4 * Math.Sin(nowMs / 60)) : 1; stgFill.color = c;
        }
        public void SetLabel(string t) { if (label != null) label.text = t; }

        // ---------------- 색 ----------------
        void SetFlash(SpriteRenderer sr, float f)
        {
            if (FlashMat == null) return;
            sr.GetPropertyBlock(mpb); mpb.SetFloat("_Flash", f); sr.SetPropertyBlock(mpb);
        }
        public void TintFill(SpriteRenderer sr, bool on) { if (sr.sharedMaterial != FlashMat && FlashMat != null) sr.sharedMaterial = FlashMat; SetFlash(sr, on ? 1 : 0); }
        public void Flash(double ms = 110)
        {
            SetFlash(Body, 1); foreach (var e in Extras) TintFill(e, true);
            flashLeft = ms / 1000;
        }
        public void SetStatusTint(uint? t)
        {
            Color? c = t.HasValue ? Coords.Col(t.Value) : (Color?)null;
            if (statusTint == c) return;
            statusTint = c;
            if (flashLeft <= 0) RestoreTint();
        }
        void RestoreTint()
        {
            SetFlash(Body, 0); foreach (var e in Extras) SetFlash(e, 0);
            var t = statusTint ?? baseTint ?? Color.white;
            var a = Body.color.a;
            Body.color = new Color(t.r, t.g, t.b, a);
            foreach (var e in Extras) e.color = new Color(t.r, t.g, t.b, e.color.a);
        }
        /// <summary>리그가 직접 칠하는 색 (사망 어두워짐) — 상태 색과 별개</summary>
        public void SetBodyRgb(Color c) { var a = Body.color.a; Body.color = new Color(c.r, c.g, c.b, a); }
        public void SetAlpha(double a)
        {
            var c = Body.color; c.a = (float)a; Body.color = c;
            foreach (var e in Extras) { var k = e.color; k.a = (float)a; e.color = k; }
            var s = shadow.color; s.a = (float)a; shadow.color = s;
        }

        // ---------------- 트윈 ----------------
        static double QuadOut(double t) => 1 - (1 - t) * (1 - t);
        static double QuadIn(double t) => t * t;
        static double SineInOut(double t) => -(Math.Cos(Math.PI * t) - 1) / 2;
        static double BackOut(double t) { const double c1 = 1.70158, c3 = c1 + 1; return 1 + c3 * Math.Pow(t - 1, 3) + c1 * Math.Pow(t - 1, 2); }
        static double Lin(double t) => t;
        void Add(double ms, Func<double, double> ease, Action<double> set, bool yoyo = false, double delayMs = 0, Action done = null) => tweens.Add(new Tw { Dur = ms / 1000, Delay = delayMs / 1000, Ease = ease, Set = set, Yoyo = yoyo, Done = done });
        void KillBody() { tweens.Clear(); scaleX = scaleY = 1; angle = 0; }

        public void HitReact(double dirX, bool strong)
        {
            KillBody();
            double sx = strong ? 1.28 : 1.16, sy = strong ? 0.78 : 0.86, ang = (dirX >= 0 ? 1 : -1) * (strong ? 16 : 9);
            Add(strong ? 70 : 50, QuadOut, k => { scaleX = 1 + (sx - 1) * k; scaleY = 1 + (sy - 1) * k; angle = ang * k; }, yoyo: true, done: () => { scaleX = scaleY = 1; angle = 0; });
        }
        public void AttackLunge(double dirX, double dirY, double dist = 10, double ms = 90)
        {
            if (ms <= 0) ms = 90; if (dist <= 0) dist = 10;
            var a = dirX >= 0 ? 12 : -12;
            Add(ms, QuadOut, k => { lunge = new Vector2((float)(dirX * dist * k), (float)(dirY * dist * 0.5 * k)); angle = a * k; }, yoyo: true, done: () => { lunge = Vector2.zero; angle = 0; });
        }
        public void Windup(double ms)
        {
            var from = scaleY;
            Add(ms * 0.8, SineInOut, k => scaleY = from * (1 - 0.12 * k), yoyo: true, done: () => scaleY = from);
        }
        public void FallDown(double ms)
        {
            var sx = Body.flipX ? -1 : 1;
            KillBody();
            Add(110, QuadIn, k => { angle = 78 * sx * k; scaleY = 1 - 0.15 * k; });
            Add(160, BackOut, k => { angle = 78 * sx * (1 - k); scaleY = 0.85 + 0.15 * k; }, delayMs: Math.Max(120, ms - 160), done: () => { angle = 0; scaleY = 1; });
        }
        /// <summary>spin(회전 한 바퀴)·knockup(띄우기)</summary>
        public void Anim(string name, double ms)
        {
            if (name == "spin") { var d = Body.flipX ? -1 : 1; Add(ms, Lin, k => angle = 360 * k * d, done: () => angle = 0); }
            else if (name == "wobble") Add(ms, Lin, k => angle = 5 * Math.Sin(k * Math.PI * 6), done: () => angle = 0);   // web Breakables 위험 단서 (±5°, 70ms 왕복 3번)
            else if (name == "knockup") Add(ms / 2, QuadOut, k => Lift = 40 * k, yoyo: true, done: () => Lift = 0);
        }

        /// <summary>트윈 진행 + 번쩍임 시간. rigScale: 리그가 정한 몸 배율·각도(트윈 중이 아니면 이 값을 쓴다)</summary>
        public void Tick(double dt, double? rigSx = null, double? rigSy = null, double? rigAngle = null)
        {
            if (flashLeft > 0) { flashLeft -= dt; if (flashLeft <= 0) RestoreTint(); }
            for (int i = tweens.Count - 1; i >= 0; i--)
            {
                var t = tweens[i];
                if (t.Delay > 0) { t.Delay -= dt; continue; }
                t.T += dt;
                var total = t.Dur * (t.Yoyo ? 2 : 1);
                var x = t.Dur <= 0 ? 1 : Math.Min(1, t.T / t.Dur);
                var k = t.Yoyo && t.T > t.Dur ? t.Ease(Math.Max(0, 1 - (t.T - t.Dur) / t.Dur)) : t.Ease(x);
                t.Set(k);
                if (t.T >= total) { tweens.RemoveAt(i); t.Done?.Invoke(); }
            }
            double sx = scaleX, sy = scaleY, an = angle;
            if (tweens.Count == 0 && rigSx.HasValue) { sx = rigSx.Value; sy = rigSy.Value; an = rigAngle.Value; }
            Body.transform.localScale = new Vector3((float)(BaseScale * sx), (float)(BaseScale * sy), 1);
            Body.transform.localRotation = Rot(an);
        }
        public static Quaternion Rot(double phaserDeg) => Quaternion.Euler(0, 0, (float)-phaserDeg);

        /// <summary>방패 미라: 방패가 향한 방향(타일 각도, 라디안)</summary>
        public void SetShieldDir(double tileAngle, bool down)
        {
            if (shieldImg == null) { guardImg = Child("guard", ArtLib.Code("guard_arc"), -10); shieldImg = Child("shield", ArtLib.Code("mummy_shield"), 5); }
            double dx = Math.Cos(tileAngle), dy = Math.Sin(tileAngle);
            double sx = (dx - dy) * 16, sy = (dx + dy) * 8; var l = JsMath.Hypot(sx, sy); if (l == 0) l = 1;
            var by = -Body.transform.localPosition.y * Coords.PPU;
            shieldImg.transform.localPosition = Coords.Screen(sx / l * 13, sy / l * 7 - Height * 0.45 + by);
            shieldImg.flipX = sx < 0; shieldImg.color = new Color(1, 1, 1, down ? 0.45f : 1);
            shieldImg.sortingOrder = sy < 0 ? -5 : 5;
            guardImg.transform.localRotation = Rot(Math.Atan2(sy, sx) * 180 / Math.PI);
            guardImg.color = new Color(1, 1, 1, down ? 0.08f : 0.3f);
        }

        public void Destroy() { if (Root) UnityEngine.Object.Destroy(Root); }
    }
}
