// u0.16.2 카툰 몸통 위 덧그림: 표정(얼굴 가리개 + face_*) · 빨간 머플러 꼬리. 연출 전용 (Sim·봇 무관).
//   위치는 몸 기준점(CartoonBody.Anchor, 리그 px) → 몸(Body) 자식 로컬 좌표. 몸이 좌우 반전되면 x를 뒤집고 그림도 flipX.
//   표정: s·se 그대로, e는 가로 FaceSideSquash, ne·n 숨김. 얼굴 기준점이 없는 프레임도 숨김. 표정 그림이 없으면 꺼진다.
//   머플러: scarfTip에서 2~3마디 LineRenderer(월드 좌표), 이동 반대로 늘어지고 대시·넉백에 크게 휘날린다 (용수철).
using System;
using Game.Core;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    public class CartoonOverlay
    {
        readonly SpriteRenderer face, mask; readonly LineRenderer scarf; readonly ActorView v;
        public FaceRules Rules;
        public string CurrentFace { get; private set; }
        static HandRigFeel F => Tune.Rig;

        public CartoonOverlay(ActorView view, SpriteRenderer face, SpriteRenderer mask, LineRenderer scarf)
        {
            v = view; this.face = face; this.mask = mask; this.scarf = scarf;
            if (face) { face.sortingOrder = CartoonGrip.FaceOrder; face.enabled = false; }
            if (mask) { mask.sortingOrder = CartoonGrip.FaceMaskOrder; mask.enabled = false; mask.sprite = MaskSprite; }
            if (scarf) { scarf.sortingOrder = CartoonGrip.ScarfOrder; scarf.enabled = false; scarf.useWorldSpace = true; }
            Rules = FaceRules.Load(DataDir);
        }
        static string DataDir => System.IO.Path.Combine(Application.dataPath, "_Project", "Data");

        [ResetOnPlay] static Sprite maskSprite;
        /// <summary>흰 타원 (가장자리 부드럽게) — 원래 얼굴 가리개</summary>
        static Sprite MaskSprite
        {
            get
            {
                if (maskSprite) return maskSprite;
                const int N = 64; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "face_mask", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    double dx = (x + 0.5) / N * 2 - 1, dy = (y + 0.5) / N * 2 - 1, d = Math.Sqrt(dx * dx + dy * dy);
                    var a = d < 0.82 ? 1 : d > 1 ? 0 : 1 - (d - 0.82) / 0.18;
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
                t.SetPixels32(px); t.Apply();
                return maskSprite = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N, 0, SpriteMeshType.FullRect);
            }
        }

        // 표정 그림: PPU 64 (1 그림 px = 1 리그 px). 내용(불투명) 상자는 face_neutral 기준 — 표정마다 같은 칸이라 같은 자리
        [ResetOnPlay] static readonly Dictionary<string, Sprite> faces = new Dictionary<string, Sprite>();
        static Rect? content; static bool contentDone;
        [ResetOnPlay] public static void Clear() { faces.Clear(); content = null; contentDone = false; }
        static Sprite FaceSprite(string name)
        {
            if (UnityCache.CacheGet(faces, name, out var s)) return s;
            s = ArtLib.IsCartoon ? ArtLib.CartoonSpritePpu("face_" + name, Coords.PPU) : null;
            faces[name] = s; return s;
        }
        /// <summary>표정 기능 켜짐 = 카툰 + 설정 + 몸통 세트 + face_neutral 그림</summary>
        public static bool FacesAvailable => ArtLib.IsCartoon && F.FacesEnabled && CartoonBody.Current != null && FaceSprite("neutral") != null;
        static Rect Content
        {
            get
            {
                if (contentDone) return content ?? new Rect(-48, -24, 96, 48);
                contentDone = true;
                var s = FaceSprite("neutral");
                if (s == null) return new Rect(-48, -24, 96, 48);
                try
                {
                    var t = s.texture; var px = t.GetPixels32(); int x0 = t.width, y0 = t.height, x1 = -1, y1 = -1;
                    for (int y = 0; y < t.height; y++) for (int x = 0; x < t.width; x++) if (px[y * t.width + x].a > 40) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
                    // 리그 px, 가운데 기준, y 아래 + (텍스처 y는 아래에서 위)
                    if (x1 >= 0) content = new Rect(x0 - t.width / 2f, t.height / 2f - (y1 + 1), x1 - x0 + 1, y1 - y0 + 1);
                }
                catch { content = null; }
                return content ?? new Rect(-48, -24, 96, 48);
            }
        }

        static Vector3 Local(double x, double y, bool flip) => Coords.Screen(flip ? -x : x, y);

        /// <summary>매 프레임. key = 지금 몸통 프레임 키, dir = 그리는 방향(s·se·e·ne·n), flip = 몸 좌우 반전</summary>
        public void Update(double dt, string key, string dir, bool flip, FaceRules.State st, double now, bool hidden, Vector2 moveScreenPx, bool gust)
        {
            var a = CartoonBody.Anchor(key);
            // ---- 표정 ----
            var fr0 = a?.Face;
            if (a != null && fr0 == null && dir != "ne" && dir != "n")
            {
                // 이 프레임에서 얼굴을 못 찾았으면 같은 방향 대기 0번 얼굴을 윗변 차이만큼 옮겨 빌린다
                var rest = CartoonBody.Anchor(CartoonBody.RestKey(dir));
                if (rest?.Face != null) { var r0 = rest.Face.Value; fr0 = new Rect(r0.x, r0.y + (float)(a.Top - rest.Top), r0.width, r0.height); }
            }
            var showFace = !hidden && FacesAvailable && fr0 != null && dir != "ne" && dir != "n";
            CurrentFace = Rules.Pick(st, now);
            if (face) face.enabled = showFace;
            if (mask) mask.enabled = showFace;
            if (showFace)
            {
                var fr = fr0.Value; var c = Content;
                var spr = FaceSprite(CurrentFace) ?? FaceSprite("neutral");
                face.sprite = spr; face.flipX = flip;
                double sq = dir == "e" ? F.FaceSideSquash : 1;
                double k = fr.width / Math.Max(1, c.width);
                double cx = fr.x + fr.width / 2, cy = fr.y + fr.height / 2;
                // 내용 가운데가 얼굴 상자 가운데에 오게 (스프라이트 피벗 = 칸 가운데)
                double ox = (c.x + c.width / 2) * k * sq, oy = (c.y + c.height / 2) * k;
                face.transform.localPosition = Local(cx - ox, cy - oy, flip);
                face.transform.localScale = new Vector3((float)(k * sq), (float)k, 1);
                mask.transform.localPosition = Local(cx, cy, flip);
                mask.transform.localScale = new Vector3((float)(fr.width * 1.06 / Coords.PPU), (float)(fr.height * 1.04 / Coords.PPU), 1);
            }
            // ---- 머플러 꼬리 ----
            UpdateScarf(dt, a, flip, hidden, moveScreenPx, gust);
        }

        // 머플러 점 (월드 좌표) + 속도
        readonly List<Vector3> pts = new List<Vector3>(); readonly List<Vector3> vel = new List<Vector3>(); bool scarfInit;
        public static bool ScarfOn => ArtLib.IsCartoon && F.Scarf != ScarfMode.Off && CartoonBody.Current != null && (F.Scarf == ScarfMode.On || CartoonBody.Current.Scarf);
        void UpdateScarf(double dt, CartoonBody.Anchors a, bool flip, bool hidden, Vector2 movePx, bool gust)
        {
            if (!scarf) return;
            var on = !hidden && ScarfOn && a?.ScarfTip != null;
            scarf.enabled = on;
            if (!on) { scarfInit = false; return; }
            var body = v.Body.transform;
            var tip = a.ScarfTip.Value;
            var root = body.TransformPoint(Local(tip.x, tip.y, flip));
            int n = Mathf.Clamp(F.ScarfSegments, 2, 4);
            var S = (float)v.BaseScale; var seg = F.ScarfSegmentPx * S / Coords.PPU;
            // 기본 방향: 몸 바깥쪽(기준점이 발보다 어느 쪽에 있나) + 아래로 조금
            var outward = new Vector3((flip ? -1 : 1) * Mathf.Sign(tip.x == 0 ? -1 : tip.x), -0.3f, 0).normalized;
            var mv = new Vector3(movePx.x, -movePx.y, 0);   // 화면 px(y 아래 +) → 월드(y 위 +)
            var speed = mv.magnitude;
            var wind = speed > 1e-3f ? -mv / speed * Mathf.Clamp01(speed / 3f) * F.ScarfDrag * (gust ? F.ScarfDashGust : 1) : Vector3.zero;
            var dir = (outward + wind).normalized;
            if (!scarfInit || pts.Count != n + 1)
            {
                pts.Clear(); vel.Clear();
                for (int i = 0; i <= n; i++) { pts.Add(root + dir * seg * i); vel.Add(Vector3.zero); }
                scarfInit = true;
            }
            pts[0] = root;
            var fdt = (float)Math.Min(dt, 0.05);
            for (int i = 1; i <= n; i++)
            {
                // 마디마다 끝으로 갈수록 아래로 처진다 + 살랑임
                var wob = Mathf.Sin((float)(Time.time * 9 + i * 1.3f)) * 0.18f * (gust ? 2 : 1);
                var d = (dir + new Vector3(0, -0.12f * i, 0) + new Vector3(-dir.y, dir.x, 0) * wob).normalized;
                var target = pts[i - 1] + d * seg;
                vel[i] += (target - pts[i]) * F.ScarfSpring * fdt;
                vel[i] *= Mathf.Exp(-F.ScarfDamping * fdt);
                pts[i] += vel[i] * fdt;
                // 길이 고정
                var off = pts[i] - pts[i - 1]; var len = off.magnitude;
                if (len > 1e-5f) pts[i] = pts[i - 1] + off / len * seg;
            }
            scarf.positionCount = n + 1;
            for (int i = 0; i <= n; i++) scarf.SetPosition(i, pts[i]);
            scarf.startWidth = F.ScarfWidthPx * S / Coords.PPU; scarf.endWidth = F.ScarfTipWidthPx * S / Coords.PPU;
            scarf.startColor = scarf.endColor = F.ScarfColor;
        }
        public IReadOnlyList<Vector3> ScarfPoints => pts;
    }
}
