// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>글자 하나 + 상태 + 투명도 (버프 표시·알림·줍기 줄 등 반복 글자)</summary>
    public class LabelView : ViewBase
    {
        [SerializeField] TMP_Text text;
        [SerializeField, Optional] UiStateSwitch state;
        [SerializeField, Optional] CanvasGroup group;
        public RectTransform Rect => (RectTransform)transform;
        public void Set(string s) { if (Has(text, "text")) UiText.Set(text, s); }
        public void SetState(string s) { if (state) state.Set(s); }
        public void SetAlpha(float a) { if (group) group.alpha = a; }
        /// <summary>데이터에서 온 글자색 (희귀도 등)</summary>
        public void SetColor(Color c) { if (text) text.color = InkStyle.ForUi(c); }   // u0.19.2 테마 바탕 위 색
        public override void PreviewSample() => Set("예시 글자");
    }
}
