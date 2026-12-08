// 마우스를 올리면 자식 하나(테두리·밝은 바탕)를 켠다 (CSS :hover). 버튼이 꺼지면(interactable=false) CanvasGroup을 흐리게 (CSS :disabled).
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    [AddComponentMenu("UI/Game/Ui Hover Look")]
    public class UiHoverLook : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("올렸을 때 켤 오브젝트")] public GameObject Hover;
        [Tooltip("꺼짐 표시를 볼 버튼 (비우면 꺼짐 표시 없음)")] public Selectable Selectable;
        public CanvasGroup Group;
        [Range(0, 1)] public float DisabledAlpha = 0.45f;
        bool over; bool? lastOn;

        void OnEnable() { over = false; if (Hover) Hover.SetActive(false); lastOn = null; }
        public void OnPointerEnter(PointerEventData e) { over = true; Apply(); }
        public void OnPointerExit(PointerEventData e) { over = false; Apply(); }
        void Apply() { if (Hover) Hover.SetActive(over && (Selectable == null || Selectable.interactable)); }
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
