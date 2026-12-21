// 마우스를 올리면 자식 하나(테두리·밝은 바탕)를 켠다 (CSS :hover). 버튼이 꺼지면(interactable=false) CanvasGroup을 흐리게 (CSS :disabled).
// u0.19.2 종이 버튼: Box가 있으면 올렸을 때 잉크 테가 굵어지고(BorderBoost) 살짝 기울고(Tilt), 누르면 1px 내려가고, 꺼지면 회색 빗금.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    [AddComponentMenu("UI/Game/Ui Hover Look")]
    public class UiHoverLook : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [Tooltip("올렸을 때 켤 오브젝트")] public GameObject Hover;
        [Tooltip("꺼짐 표시를 볼 버튼 (비우면 꺼짐 표시 없음)")] public Selectable Selectable;
        public CanvasGroup Group;
        [Range(0, 1)] public float DisabledAlpha = 0.45f;
        [Tooltip("u0.19.2 종이 버튼 상자 (비우면 테·기울기·빗금 연출 없음)")] public UiBox Box;
        [Tooltip("올렸을 때 테를 더 굵게 (캔버스 단위)")] public float HoverBorder = 1.5f;
        [Tooltip("올렸을 때 기울기 (도)")] public float Tilt = 1.2f;
        [Tooltip("누를 때 내려가는 거리 (캔버스 단위)")] public float PressDown = 1.5f;
        bool over, down; bool? lastOn;
        Vector2 pressedAt; bool moved;

        void OnEnable() { over = false; down = false; if (Hover) Hover.SetActive(false); lastOn = null; Look(); }
        void OnDisable() { Release(); if (Box) Box.transform.localRotation = Quaternion.identity; }
        public void OnPointerEnter(PointerEventData e) { over = true; Apply(); }
        public void OnPointerExit(PointerEventData e) { over = false; Release(); Apply(); }
        public void OnPointerDown(PointerEventData e)
        {
            if (!Box || !On || down) return;
            down = true; var rt = (RectTransform)Box.transform; rt.anchoredPosition += new Vector2(0, -PressDown); pressedAt = rt.anchoredPosition; moved = true;
        }
        public void OnPointerUp(PointerEventData e) => Release();
        void Release()
        {
            down = false;
            if (!moved || !Box) return; moved = false;
            var rt = (RectTransform)Box.transform;
            if (rt.anchoredPosition == pressedAt) rt.anchoredPosition += new Vector2(0, PressDown);   // 그 사이 레이아웃이 다시 놓았으면 그대로 둔다
        }
        bool On => Selectable == null || Selectable.interactable;
        void Apply() { if (Hover) Hover.SetActive(over && On); Look(); }
        void Look()
        {
            if (!Box) return;
            var hot = over && On;
            Box.BorderBoost = hot ? HoverBorder : 0;
            Box.transform.localRotation = hot ? Quaternion.Euler(0, 0, Tilt) : Quaternion.identity;
            Box.SetHatch(!On, 1);
        }
        void LateUpdate()
        {
            if (Selectable == null) return;
            var on = Selectable.interactable;
            if (lastOn == on) return;
            lastOn = on;
            if (Group) Group.alpha = on ? 1 : DisabledAlpha;
            Apply();
        }
    }
}
