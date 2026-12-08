// 카메라: Pixel Perfect Camera(기준 해상도 960×540 또는 640×360, PPU 64, Upscale Render Texture) + 플레이어 따라가기 + 커서 쪽 앞당기기.
// 웹 cam.startFollow(lerp 0.14/프레임) · updateLookAhead(VIEW.lookAhead) · shake · flash 이식. 줌 펀치는 Pixel Perfect와 함께 쓸 수 없어
// 기준 해상도를 바꾸지 않고 짧게 카메라를 앞으로 미는 대신 기록만 한다 (blocked.md).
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
        public bool LookAheadEnabled = true;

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
            SetZoom(0);
            if (flash == null) flash = WorldConfig.I.Prefabs.Spawn("ScreenFlash", transform, "ScreenFlash").GetComponent<SpriteRenderer>();   // 흰 판 40×40, 순서 32700 (프리팹)
            flash.enabled = false;
        }
        /// <summary>0 = 보통(960×540), 1 = 크게(640×360)</summary>
        public void SetZoom(int i)
        {
            var r = ZOOMS[Mathf.Clamp(i, 0, ZOOMS.Length - 1)];
            Ppc.refResolutionX = r.x; Ppc.refResolutionY = r.y;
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
                var amp = shakeK * Ppc.refResolutionX / Coords.PPU;
                if (Feel.ShakeDecay > 0 && shakeDur > 0) amp *= Mathf.Lerp(1, Mathf.Clamp01(shakeLeft / shakeDur), Feel.ShakeDecay);
                p += new Vector3(Random.Range(-amp, amp), Random.Range(-amp, amp) * Ppc.refResolutionY / Ppc.refResolutionX, 0);
            }
            p.z = -10;
            transform.position = p;
            if (flashLeft > 0)
            {
                flashLeft -= dt; flash.enabled = flashLeft > 0;
                var c = flashColor; c.a *= Mathf.Clamp01(flashLeft / flashDur); flash.color = c;
            }
        }
        public void Snap() { hasFollow = false; look = Vector2.zero; }
        public void Shake(double k, double sec) { shakeK = (float)k; shakeLeft = shakeDur = (float)sec; }
        public void ZoomPunch(double amount, double sec) { ZoomPunches++; }
        public void Flash(Color c, double sec) { flashColor = c; flashLeft = flashDur = Mathf.Max(Feel.ScreenFlashMin, (float)sec); flash.enabled = true; }

        /// <summary>화면 픽셀 → 웹 화면 px(월드)</summary>
        public Game.Core.Vec ScreenToWorldPx(Vector2 screen)
        {
            var w = Cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10));
            return Coords.ToScreen(w);
        }
    }
}
