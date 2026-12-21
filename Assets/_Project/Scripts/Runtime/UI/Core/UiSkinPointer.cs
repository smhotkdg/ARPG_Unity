// u0.19.2 UiSkin 버튼 상태(올림·누름)를 포인터에서 읽는다. 버튼에만 붙인다 (판넬에 붙이면 클릭이 부모로 올라가지 않는다).
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Runtime.UI
{
    [AddComponentMenu("UI/Game/Ui Skin Pointer"), RequireComponent(typeof(UiSkin))]
    public class UiSkinPointer : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] UiSkin skin;
        bool h, p;
        void Set() { if (skin) skin.SetPointer(h, p); }
        void OnDisable() { h = p = false; Set(); }
        public void OnPointerEnter(PointerEventData e) { h = true; Set(); }
        public void OnPointerExit(PointerEventData e) { h = false; p = false; Set(); }
        public void OnPointerDown(PointerEventData e) { p = true; Set(); }
        public void OnPointerUp(PointerEventData e) { p = false; Set(); }
    }
}
