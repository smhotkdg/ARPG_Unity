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
        public readonly ActorParts Parts;
        public readonly SpriteRenderer Body;
        readonly SpriteRenderer shadow;
        readonly SpriteRenderer hpBg, hpFill, stgBg, stgFill;
        readonly SortingGroup group;
        public readonly List<SpriteRenderer> Extras = new List<SpriteRenderer>();
        readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        public readonly double BaseScale;
        float shadowBase = 1;
        /// <summary>u0.16.2 그림자 가로 배율 (카툰 몸 폭 ÷ 도트 몸 폭, 1 = 기본)</summary>
        public void ShadowWidth(double k) { if (shadow) shadow.transform.localScale = new Vector3((float)(shadowBase * Math.Max(0.5, Math.Min(2.5, k))), shadowBase, 1); }
        public double Height;
        /// <summary>u0.16.1 몸 그림 반폭 (px, 고정 높이와 같은 기준 프레임) — 맨손 쉬는 자리</summary>
        public double HalfWidth;
        readonly bool flying;
        readonly float bob = UnityEngine.Random.value * Mathf.PI * 2;
        Color? baseTint, statusTint;
        double flashLeft, hitLeft;
        /// <summary>u0.19.2 방금 맞았다 (카툰 몬스터 피격 그림)</summary>
        public bool ShowHit => hitLeft > 0;
        /// <summary>리그가 더하는 몸 밀림(px, 화면)</summary>
        public Vector2 RigOffset;
        public double Lift;
        /// <summary>u0.14.0 카툰 튀기 (px, 위로 +)</summary>
        public double Bob;
        Vector2 lunge;
        // 몸 트윈 상태
        double scaleX = 1, scaleY = 1, angle;   // 배율은 BaseScale 곱하기 전, 각도는 Phaser 도(시계 +)
        readonly List<Tw> tweens = new List<Tw>();
        public bool Tweening => tweens.Count > 0;
        SpriteRenderer shieldImg, guardImg;

        class Tw { public double T, Dur, Delay; public bool Yoyo; public Func<double, double> Ease; public Action<double> Set; public Action Done; }

        [ResetOnPlay] static Material flashMat;
        /// <summary>흰색 번쩍임 재질 (WorldConfig.FlashMaterial, 없으면 셰이더로 만든다)</summary>
        public static Material FlashMat
        {
            get
            {
                if (flashMat == null) flashMat = WorldConfig.I.FlashMaterial;
                if (flashMat == null) { var sh = Resources.Load<Shader>("Shaders/SpriteFlash"); if (sh != null) flashMat = new Material(sh); }
                return flashMat;
            }
        }
        [ResetOnPlay] static Sprite white;
        /// <summary>1×1 흰 점 (피벗 왼쪽 가운데) — WorldConfig.WhitePixel</summary>
        public static Sprite White { get { if (white == null) white = WorldConfig.I.WhitePixel; if (white == null) { var t = new Texture2D(1, 1) { filterMode = FilterMode.Point }; t.SetPixel(0, 0, Color.white); t.Apply(); white = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0, 0.5f), 1); } return white; } }

        /// <summary>프리팹(ActorParts)에 값 넣기. 프리팹 몸에 그림이 있으면 그 그림, 없으면 sprite(코드 그림)</summary>
        public ActorView(ActorParts parts, Sprite sprite, double scale = 1, bool hpBar = false, string labelText = null, string labelColor = null, Color? tint = null, bool flying = false, bool bigShadow = false)
        {
            Parts = parts; Root = parts.gameObject;
            group = parts.Group;
            BaseScale = scale; this.flying = flying;
            shadow = parts.Shadow;
            if (shadow.sprite == null) shadow.sprite = ArtLib.Code("shadow");
            shadow.transform.localScale = Vector3.one * (float)(scale * (bigShadow ? 2 : 1));
            shadowBase = (float)(scale * (bigShadow ? 2 : 1));
            Body = parts.Body;
            var authored = parts.AuthoredBody;
            if (authored != null) sprite = authored;
            Body.sprite = sprite;
            if (FlashMat != null) Body.sharedMaterial = FlashMat;
            Height = MeasureHeightPx(sprite, scale);
            HalfWidth = sprite != null ? sprite.bounds.extents.x * scale * Coords.PPU : 16;
            baseTint = tint;
            parts.ShowHpBar(hpBar);
            if (hpBar)
            {
                hpBg = parts.HpBg; hpFill = parts.HpFill; stgBg = parts.StgBg; stgFill = parts.StgFill;
                parts.SetHpVisible(false, false);
            }
            parts.SetHeight(Height);
            parts.ShowLabel(labelText, Coords.Css(labelColor ?? "#ffffff"));
            parts.ShowShield(false);
            RestoreTint();
        }

        /// <summary>u0.16.1 몸 그림 윗변 높이(웹 px, 발 기준) = 보이는 윗변(가장 위 불투명 줄, 스프라이트 로컬 유닛) × 배율 × PPU.
        /// 텍스처 px(rect)는 쓰지 않는다 — 카툰 그림은 PPU가 도트의 몇 배라 px 값이 몇 배로 커진다</summary>
        public static double MeasureHeightPx(Sprite sprite, double scale) => sprite != null ? SpriteTop.Units(sprite) * scale * Coords.PPU : 60;
        /// <summary>u0.16.1 고정 높이 다시 재기 (스타일 전환·그림 교체 때만). reference = 기준 프레임(몬스터 se 대기 · 플레이어 s 대기), 없으면 지금 몸 그림</summary>
        public void RefreshHeight(Sprite reference = null)
        {
            var sp = reference != null ? reference : Body.sprite;
            if (sp == null) return;
            Height = MeasureHeightPx(sp, BaseScale);
            HalfWidth = sp.bounds.extents.x * BaseScale * Coords.PPU;
            Parts.SetHeight(Height, lastVy);
        }
        /// <summary>몸의 세로 이동(px, 아래 +): 돌진·띄우기·튀기·비행 흔들림. 체력바·이름표·방패가 따라간다 (잉크 떨림·찌그러짐은 제외)</summary>
        public double BodyOffsetY => lastVy;
        double lastVy;

        static void SetW(SpriteRenderer sr, double w) { var s = sr.transform.localScale; s.x = Coords.U(w); sr.transform.localScale = s; }

        public void SetPosition(double tx, double ty, double nowMs, double depthBias = 1)
        {
            Root.transform.position = Coords.Tile(tx, ty);
            group.sortingOrder = Coords.Order(Iso.DepthOf(tx, ty, depthBias));
            var bobY = flying ? -18 + Math.Sin(nowMs / 120 + bob) * 5 : 0;
            // u0.15.0 잉크: 맞는 동안 손그림 선 떨림 (0.05초마다 1~2px)
            double jx = 0, jy = 0;
            if (flashLeft > 0 && ArtLib.IsCartoon) { var f = (int)(nowMs / 50) * 7919 + (int)(bob * 1000); jx = (((f * 13) & 0x7fffffff) % 5 - 2) * 0.7; jy = (((f * 29) & 0x7fffffff) % 5 - 2) * 0.5; }
            Body.transform.localPosition = Coords.Screen(lunge.x + RigOffset.x + jx, lunge.y + bobY - Lift - Bob + RigOffset.y + jy);
            // u0.16.1 체력바·이름표: 고정 높이 + 몸 세로 이동만 (잉크 떨림 jx·jy, 찌그러짐 배율은 따라가지 않는다)
            var vy = lunge.y + bobY - Lift - Bob;
            if (vy != lastVy || !heightPlaced) { lastVy = vy; heightPlaced = true; Parts.SetHeight(Height, vy); }
        }
        bool heightPlaced;
        public Vector3 BodyLocalPx => new Vector3(Body.transform.localPosition.x * Coords.PPU, -Body.transform.localPosition.y * Coords.PPU, 0);
        public void SetFacing(double dx) { if (Math.Abs(dx) > 0.01) Body.flipX = dx < 0; }
        public void SetHp(double ratio)
        {
            if (hpFill == null || hpBg == null) return;
            var show = ratio < 0.999 && ratio > 0;
            hpBg.enabled = hpFill.enabled = show;
            SetW(hpFill, 38 * Math.Max(0, ratio));
        }
        public void SetStagger(double ratio, bool active, double nowMs)
        {
            if (stgBg == null || stgFill == null) return;
            var show = ratio > 0.01 || active;
            stgBg.enabled = stgFill.enabled = show;
            SetW(stgFill, 38 * Math.Min(1, ratio));
            var c = Coords.Col(active ? 0xfff6a0u : 0xffd030u); c.a = active ? (float)(0.6 + 0.4 * Math.Sin(nowMs / 60)) : 1; stgFill.color = c;
        }
        public void SetLabel(string t) { if (Parts.Label != null) WorldText.Set(Parts.Label, t); }

        // ---------------- 색 ----------------
        void SetFlash(SpriteRenderer sr, float f)
        {
            if (FlashMat == null) return;
            sr.GetPropertyBlock(mpb); mpb.SetFloat("_Flash", f); sr.SetPropertyBlock(mpb);
        }
        public void TintFill(SpriteRenderer sr, bool on) { if (sr.sharedMaterial != FlashMat && FlashMat != null) sr.sharedMaterial = FlashMat; SetFlash(sr, on ? 1 : 0); }
        /// <summary>번쩍일 때 (u0.14.0 플레이어 카툰 찌그러짐)</summary>
        public Action OnFlash;
        public void Flash(double ms = 110)
        {
            OnFlash?.Invoke();
            SetFlash(Body, 1); foreach (var e in Extras) TintFill(e, true);
            flashLeft = ms / 1000; hitLeft = Tune.Feel.MonsterHitFrameSec;
        }
        public void SetStatusTint(uint? t)
        {
            Color? c = t.HasValue ? Coords.Col(t.Value) : (Color?)null;
            if (statusTint == c) return;
            statusTint = c;
            if (flashLeft <= 0) RestoreTint();
        }
        /// <summary>u0.20.0 기본 색 바꾸기 (깨지는 물건: 평소 회색, 커서를 대면 원래 색)</summary>
        public void SetBaseTint(Color? t)
        {
            if (baseTint == t) return;
            baseTint = t;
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
            // u0.14.0 카툰: 공격 직전에 늘어난다 (도트는 웹처럼 움츠림)
            var k0 = ArtLib.IsCartoon ? Tune.Feel.MonsterWindupStretch : -0.12;
            Add(ms * 0.8, SineInOut, k => { scaleY = from * (1 + k0 * k); if (ArtLib.IsCartoon) scaleX = 1 - k0 * 0.5 * k; }, yoyo: true, done: () => { scaleY = from; scaleX = 1; });
        }
        public void FallDown(double ms)
        {
            var sx = Body.flipX ? -1 : 1;
            KillBody();
            Add(110, QuadIn, k => { angle = 78 * sx * k; scaleY = 1 - 0.15 * k; });
            Add(160, BackOut, k => { angle = 78 * sx * (1 - k); scaleY = 0.85 + 0.15 * k; }, delayMs: Math.Max(120, ms - 160), done: () => { angle = 0; scaleY = 1; });
        }
        /// <summary>u0.14.0 카툰 사망: 살짝 부풀었다가 작아지며 사라진다</summary>
        public void Poof(double sec)
        {
            KillBody();
            Add(sec * 1000, QuadIn, k => { var g = k < 0.2 ? 1 + k * 1.2 : 1.24 * (1 - (k - 0.2) / 0.8); scaleX = scaleY = Math.Max(0.01, g); }, done: () => { scaleX = scaleY = 0.01; });
            Add(sec * 1000, Lin, k => SetAlpha(1 - k * k));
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
            TickFlash(dt);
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
        /// <summary>흰색 번쩍임 시간만 흘린다 — 죽은 뒤(시체·사라지는 중)에도 불러야 흰색이 풀린다</summary>
        public void TickFlash(double dt) { if (hitLeft > 0) hitLeft -= dt; if (flashLeft > 0) { flashLeft -= dt; if (flashLeft <= 0) RestoreTint(); } }
        /// <summary>u0.19.2 카툰 사망 그림: 쓰러짐(d0) → 누움(d1) → 끝 40%에서 흐려진다</summary>
        public void DieFrames(Sprite d0, Sprite d1, double frameSec, double totalSec)
        {
            KillBody(); hitLeft = 0;
            if (d0 != null) Body.sprite = d0;
            if (d1 != null) Add(frameSec * 1000, Lin, k => { }, done: () => Body.sprite = d1);
            Add(totalSec * 400, Lin, k => SetAlpha(1 - k), delayMs: totalSec * 600);
        }
        public static Quaternion Rot(double phaserDeg) => Quaternion.Euler(0, 0, (float)-phaserDeg);

        /// <summary>방패 미라: 방패가 향한 방향(타일 각도, 라디안)</summary>
        public void SetShieldDir(double tileAngle, bool down)
        {
            if (shieldImg == null)
            {
                guardImg = Parts.Guard; shieldImg = Parts.Shield; if (shieldImg == null || guardImg == null) return;
                if (guardImg.sprite == null) guardImg.sprite = ArtLib.Code("guard_arc");
                if (shieldImg.sprite == null) shieldImg.sprite = ArtLib.Code("mummy_shield");
                Parts.ShowShield(true);
            }
            double dx = Math.Cos(tileAngle), dy = Math.Sin(tileAngle);
            double sx = (dx - dy) * 16, sy = (dx + dy) * 8; var l = JsMath.Hypot(sx, sy); if (l == 0) l = 1;
            var by = lastVy;   // u0.16.1 몸 세로 이동만 (떨림 제외)
            shieldImg.transform.localPosition = Coords.Screen(sx / l * 13, sy / l * 7 - Height * 0.45 + by);
            shieldImg.flipX = sx < 0; shieldImg.color = new Color(1, 1, 1, down ? 0.45f : 1);
            shieldImg.sortingOrder = sy < 0 ? -5 : 5;
            guardImg.transform.localRotation = Rot(Math.Atan2(sy, sx) * 180 / Math.PI);
            guardImg.color = new Color(1, 1, 1, down ? 0.08f : 0.3f);
        }

        public void Destroy() { if (Root) UnityEngine.Object.Destroy(Root); }
    }
}
