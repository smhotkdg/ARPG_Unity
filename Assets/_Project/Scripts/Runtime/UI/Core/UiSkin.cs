// u0.19.2 그림 판넬·버튼: Art/Cartoon/ui/<Key>.png 9칸 그림을 자식 Image(Art)에 깔고 UiBox 색 상자를 감춘다.
// 그림이 없으면 아무것도 하지 않는다 (UiBox 모양 그대로). 값(그림 키·테 px·배율)은 프리팹에 있다.
// - 버튼: HoverKey·PressedKey·DisabledKey가 있으면 상태별 그림 (Selectable이 있으면 꺼짐을 거기서 읽는다)
// - 상태 색(UiStateLook·켜짐)은 UiBox 색이 처음 색에서 바뀐 만큼 그림에 곱한다 (탭 버튼 "켜짐"이 사라지지 않게)
// 레이캐스트는 UiBox가 그대로 받는다 (색을 투명으로 바꿔도 받는다).
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    [AddComponentMenu("UI/Game/Ui Skin"), DisallowMultipleComponent]
    public class UiSkin : MonoBehaviour
    {
        [Tooltip("그림을 그릴 자식 Image (늘이기, ignoreLayout, 맨 앞 형제)")] [SerializeField] Image art;
        [Tooltip("감출 색 상자 (같은 오브젝트의 UiBox)")] [SerializeField, Optional] UiBox box;
        [Tooltip("Art/Cartoon/ui 그림 키 (예: ui_panel_outer)")] public string Key = "ui_panel_outer";
        [Tooltip("9칸 테 — 그림 px (왼, 아래, 오른, 위)")] public Vector4 Border = new Vector4(40, 40, 40, 40);
        [Tooltip("테 두께 배율 (Image.pixelsPerUnitMultiplier, 클수록 테가 얇다)")] public float Thin = 2;
        [Tooltip("상자 색(색 버튼·켜짐 상태)을 그림에 곱한다. 판넬은 끈다")] public bool TintFromBox = true;
        [Header("버튼")]
        [SerializeField, Optional] Selectable selectable;
        public string HoverKey, PressedKey, DisabledKey;

        bool on, hover, pressed;
        Sprite normal, hoverS, pressedS, disabledS;

        void Awake() => Apply();

        public void Apply()
        {
            if (!art) return;
            normal = Load(Key); on = normal != null;
            art.gameObject.SetActive(on);
            if (!on) return;
            hoverS = Load(HoverKey); pressedS = Load(PressedKey); disabledS = Load(DisabledKey);
            art.sprite = normal; art.type = Image.Type.Sliced; art.pixelsPerUnitMultiplier = Thin; art.raycastTarget = false;
            if (box) { Tint(box.color); Hide(); }
        }
        void Hide() { box.color = Color.clear; box.BorderColor = Color.clear; box.Shadow = 0; box.Wobble = 0; box.SetVerticesDirty(); }
        Sprite Load(string key) => string.IsNullOrEmpty(key) ? null : ArtLib.CartoonSliced(ArtLib.UiKey(key), Border, 100);   // 테마별 그림 (다크 = ui_dark_*)

        void LateUpdate()
        {
            if (!on) return;
            if (box)
            {
                // 상태 색: 상자 색이 바뀌면(UiStateLook) 처음 색 대비로 그림에 곱한다
                var c = box.color;
                if (c.a > 0.01f) { Tint(c); box.color = Color.clear; }
                if (box.BorderColor.a > 0.01f) box.BorderColor = Color.clear;
            }
            var off = selectable && !selectable.IsInteractable();
            var want = off && disabledS ? disabledS : !off && pressed && pressedS ? pressedS : !off && hover && hoverS ? hoverS : normal;
            if (art.sprite != want) art.sprite = want;
        }
        static float Div(float a, float b) => b > 0.01f ? Mathf.Clamp01(a / b) : a;
        /// <summary>상자 색 → 그림 색: 종이색이면 흰색(그림 그대로), 색 버튼·켜짐은 종이 대비 비율로 곱한다</summary>
        void Tint(Color c)
        {
            if (c.a <= 0.01f || !TintFromBox) return;
            // 기준 = 테마의 기본 상자 색 (다크는 PanelDark[1] — 종이색으로 나누면 그림이 거의 검게 칠해졌다)
            var p = InkStyle.C(InkStyle.UiDark ? InkStyle.PanelDark[1] : InkStyle.Paper);
            art.color = new Color(Div(c.r, p.r), Div(c.g, p.g), Div(c.b, p.b), 1);
        }

        void OnDisable() { hover = pressed = false; }
        /// <summary>UiSkinPointer(버튼에만 붙음)가 부른다 — 판넬은 포인터 이벤트를 가로채지 않게 따로 둔다</summary>
        public void SetPointer(bool h, bool p) { hover = h; pressed = p; }
    }
}
