// 카메라: Pixel Perfect Camera(기준 해상도 960×540 또는 640×360, PPU 64, Upscale Render Texture) + 플레이어 따라가기 + 커서 쪽 앞당기기.
// 웹 cam.startFollow(lerp 0.14/프레임) · updateLookAhead(VIEW.lookAhead) · shake · flash 이식.
// 줌 펀치(u0.13.0): Upscale Render Texture는 기준 해상도 크기로 그린 뒤 화면에 늘리므로, 기준 해상도를 잠깐 (1 + 세기)만큼 줄여
// 최종 화면을 확대한다 (짝수 픽셀로 반올림). Pixel Perfect가 꺼져 있으면 orthographicSize를 줄인다. FeelSettings.ZoomPunch로 끈다.
// u0.14.0 카툰(ArtLib.IsCartoon)은 Pixel Perfect를 쓰지 않는다: 자유 배율(FeelSettings.FreeZoom) — orthographicSize = 270 웹 px / 배율, 부드럽게 따라간다.
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Game.Runtime
{
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        /// <summary>화면 크기 단계 = FeelSettings.ZoomLevels</summary>
        public static Vector2Int[] ZOOMS => Tune.Feel.ZoomLevels;
        static FeelSettings Feel => Tune.Feel;
        public Camera Cam;
        public PixelPerfectCamera Ppc;
        Vector3 follow; bool hasFollow;
        Vector2 look;
        float shakeK, shakeLeft, shakeDur;
        [SerializeField, Tooltip("화면 번쩍임 (카메라 앞 흰 판). 비면 ScreenFlash 프리팹을 붙인다")] SpriteRenderer flash;
        float flashLeft, flashDur; Color flashColor;
        public int ZoomPunches;
        int zoomIdx; float punchAmt, punchLeft, punchDur, punchBaseOrtho;
        public bool LookAheadEnabled = true;

        float freeOrtho;
        /// <summary>자유 배율 모드 (Pixel Perfect 꺼짐)</summary>
        public bool FreeZoomMode => Ppc == null || !Ppc.isActiveAndEnabled;
        /// <summary>u0.19.2 휠 줌 배율 (FeelSettings.WheelZoomMin~Max)</summary>
        public float Wheel { get; private set; } = 1;
        /// <summary>휠 한 칸(+ = 가까이). 바뀐 배율을 돌려준다</summary>
        public float SetWheel(float v) { Wheel = Mathf.Clamp(v, Feel.WheelZoomMin, Feel.WheelZoomMax); return Wheel; }
        float FreeTarget { get { var z = Feel.FreeZoom; var k = (z != null && z.Length > 0 ? z[Mathf.Clamp(zoomIdx, 0, z.Length - 1)] : 1) * Wheel; return 540f / 2 / Coords.PPU / Mathf.Max(0.1f, k) * WideFit(Cam != null ? Cam.aspect : 16f / 9); } }
        /// <summary>u0.19.0 16:9보다 좁은 화면(4:3 등)은 세로를 늘려 가로 시야를 16:9와 같게. 넓은 화면은 가로로 더 보인다 (띠 없음)</summary>
        public static float WideFit(float aspect) => aspect >= 16f / 9 - 0.001f ? 1 : (16f / 9) / Mathf.Max(0.5f, aspect);
        /// <summary>u0.19.0 화면 전체를 쓴다: Pixel Perfect를 껐을 때 남는 잘린 화면 칸(rect)을 되돌리고, 바탕은 종이</summary>
        void FullFrame()
        {
            if (!FreeZoomMode) return;
            var full = new Rect(0, 0, 1, 1); if (Cam.rect != full) Cam.rect = full;
            var bg = ArtLib.IsCartoon ? InkStyle.C(InkStyle.OutsidePaper) : Color.black; if (Cam.backgroundColor != bg) Cam.backgroundColor = bg;
        }

        void Awake() { Setup(); }
        public void Setup()
        {
            if (Cam != null) return;
            Cam = GetComponent<Camera>();
            Cam.orthographic = true; Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = Color.black;
            Ppc = GetComponent<PixelPerfectCamera>();
            if (Ppc == null) Ppc = gameObject.AddComponent<PixelPerfectCamera>();
            Ppc.assetsPPU = 64;
            Ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            if (ArtLib.IsCartoon) Ppc.enabled = false;   // u0.14.0 카툰은 자유 배율
            FullFrame();
            ArtLib.StyleChanged += OnStyle;
            SetZoom(0);
            if (flash == null) flash = WorldConfig.I.Prefabs.Spawn("ScreenFlash", transform, "ScreenFlash").GetComponent<SpriteRenderer>();   // 흰 판 40×40, 순서 32700 (프리팹)
            flash.enabled = false;
        }
        void OnDestroy() { ArtLib.StyleChanged -= OnStyle; }
        void OnStyle() { if (this == null || Cam == null) { ArtLib.StyleChanged -= OnStyle; return; } if (ArtLib.IsCartoon && Ppc != null) Ppc.enabled = false; FullFrame(); freeOrtho = 0; ApplyRes(0); }   // 지워진 카메라(Awake 없이 지운 것)는 구독을 푼다
        /// <summary>0 = 보통(960×540), 1 = 크게(640×360)</summary>
        public void SetZoom(int i)
        {
            zoomIdx = Mathf.Clamp(i, 0, ZOOMS.Length - 1);
            ApplyRes(0);
        }
        /// <summary>기준 해상도 = 단계 해상도 / (1 + 확대). 짝수로 맞춰 가운데가 반 픽셀 밀리지 않게</summary>
        void ApplyRes(float zoom)
        {
            if (FreeZoomMode)
            {
                // 자유 배율: 단계 배율로 부드럽게 따라가는 기준 크기 × 줌 펀치
                if (freeOrtho <= 0) freeOrtho = FreeTarget;
                punchBaseOrtho = 0;
                Cam.orthographicSize = freeOrtho / (1 + Mathf.Max(0, zoom));
                return;
            }
            var r = ZOOMS[zoomIdx];
            int Even(float v) => Mathf.Max(2, Mathf.RoundToInt(v / 2) * 2);
            var x = zoom > 0 ? Even(r.x / (1 + zoom)) : r.x; var y = zoom > 0 ? Even(r.y / (1 + zoom)) : r.y;
            if (Ppc.refResolutionX != x) Ppc.refResolutionX = x;
            if (Ppc.refResolutionY != y) Ppc.refResolutionY = y;
        }

        /// <summary>따라갈 점 (월드). dt = 실시간</summary>
        public void Follow(Vector3 target, float dt, bool lookBlocked)
        {
            if (!hasFollow) { follow = target; hasFollow = true; }
            var k = 1 - Mathf.Pow(1 - Feel.FollowLerp, dt * 60);
            follow = Vector3.Lerp(follow, target, k);
            // 커서 쪽 앞당기기 (웹 px → 유닛)
            Vector2 n = Vector2.zero;
            if (LookAheadEnabled && !lookBlocked && Mouse.current != null)
            {
                var m = Mouse.current.position.ReadValue();
                n = new Vector2(Mathf.Clamp((m.x - Screen.width / 2f) / (Screen.width / 2f), -1, 1), Mathf.Clamp((m.y - Screen.height / 2f) / (Screen.height / 2f), -1, 1));
            }
            var tx = n.x * Feel.LookAhead.x; var ty = n.y * Feel.LookAhead.y;
            var lk = Mathf.Min(1, dt * Feel.LookAheadSpeed);
            look += (new Vector2(tx, ty) - look) * lk;
            var p = follow + new Vector3(look.x / Coords.PPU, look.y / Coords.PPU, 0);
            if (shakeLeft > 0)
            {
                shakeLeft -= dt;
                // Phaser shake: 화면 크기 × 세기 만큼 무작위로 흔든다
                var refX = FreeZoomMode ? Cam.orthographicSize * 2 * Cam.aspect * Coords.PPU : Ppc.refResolutionX; var refY = FreeZoomMode ? Cam.orthographicSize * 2 * Coords.PPU : Ppc.refResolutionY;
                var amp = shakeK * refX / Coords.PPU;
                if (Feel.ShakeDecay > 0 && shakeDur > 0) amp *= Mathf.Lerp(1, Mathf.Clamp01(shakeLeft / shakeDur), Feel.ShakeDecay);
                p += new Vector3(Random.Range(-amp, amp), Random.Range(-amp, amp) * refY / refX, 0);
            }
            p.z = -10;
            transform.position = p;
            if (FreeZoomMode)
            {
                FullFrame();
                var tgt = FreeTarget; if (freeOrtho <= 0) freeOrtho = tgt;
                freeOrtho += (tgt - freeOrtho) * Mathf.Min(1, dt * Feel.FreeZoomLerp);
                if (punchLeft <= 0) ApplyRes(0);
            }
            if (punchLeft > 0)
            {
                // 웹 zoomTo(1 + 세기) 갔다가 돌아오기: 반은 들어가고 반은 나온다
                punchLeft = Mathf.Max(0, punchLeft - dt);
                var u = 1 - punchLeft / punchDur;
                ApplyRes(punchAmt * Mathf.Sin(Mathf.PI * u));
            }
            if (flashLeft > 0)
            {
                flashLeft -= dt; flash.enabled = flashLeft > 0;
                var c = flashColor; c.a *= Mathf.Clamp01(flashLeft / flashDur); flash.color = c;
            }
        }
        public void Snap() { hasFollow = false; look = Vector2.zero; }
        public void Shake(double k, double sec) { shakeK = (float)k; shakeLeft = shakeDur = (float)sec; }
        public void ZoomPunch(double amount, double sec)
        {
            ZoomPunches++;
            if (!Feel.ZoomPunch || amount <= 0 || sec <= 0) return;
            punchAmt = (float)amount * Feel.ZoomPunchMul; punchLeft = punchDur = Mathf.Max(0.02f, (float)sec);
        }
        public void Flash(Color c, double sec) { flashColor = c; flashLeft = flashDur = Mathf.Max(Feel.ScreenFlashMin, (float)sec); FxBlend.Apply(flash); flash.enabled = true; }

        /// <summary>화면 픽셀 → 웹 화면 px(월드)</summary>
        public Game.Core.Vec ScreenToWorldPx(Vector2 screen)
        {
            var w = Cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10));
            return Coords.ToScreen(w);
        }
    }
}
