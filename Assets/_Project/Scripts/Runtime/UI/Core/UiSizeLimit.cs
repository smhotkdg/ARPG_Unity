// 내용 크기를 따르되 최대값을 넘지 않는다 (CSS max-width · max-height). ContentSizeFitter·부모 레이아웃이 이 값을 먼저 읽는다(우선순위 2).
// Source를 비우면 같은 오브젝트의 레이아웃 그룹, 채우면 그 RectTransform(예: ScrollRect 내용)의 크기를 기준으로.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    [AddComponentMenu("UI/Game/Ui Size Limit")]
    [ExecuteAlways]
    public class UiSizeLimit : UIBehaviour, ILayoutElement
    {
        [Tooltip("0 = 제한 없음 (캔버스 단위)")] public float MaxWidth, MaxHeight;
        [Tooltip("최소 크기 (0 = 없음)")] public float MinWidth, MinHeight;
        public RectTransform Source;
        RectTransform Src => Source ? Source : (RectTransform)transform;
        float Own(int axis)
        {
            var src = Src;
            if (src == (RectTransform)transform)
            {
                var g = GetComponent<LayoutGroup>();
                if (g) return axis == 0 ? g.preferredWidth : g.preferredHeight;
                return axis == 0 ? src.rect.width : src.rect.height;
            }
            return LayoutUtility.GetPreferredSize(src, axis);
        }
        static float Clamp(float v, float min, float max) { if (max > 0) v = Mathf.Min(v, max); return Mathf.Max(v, min); }
        public float preferredWidth => Clamp(Own(0), MinWidth, MaxWidth);
        public float preferredHeight => Clamp(Own(1), MinHeight, MaxHeight);
        public float minWidth => -1; public float minHeight => -1;
        public float flexibleWidth => -1; public float flexibleHeight => -1;
        public float maxWidth => MaxWidth > 0 ? MaxWidth : -1; public float maxHeight => MaxHeight > 0 ? MaxHeight : -1;
        public int layoutPriority => 2;
        public void CalculateLayoutInputHorizontal() { }
        public void CalculateLayoutInputVertical() { }
        protected override void OnEnable() { base.OnEnable(); SetDirty(); }
#if UNITY_EDITOR
        protected override void OnValidate() => SetDirty();
#endif
        void SetDirty() { if (IsActive()) LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform); }
    }
}
