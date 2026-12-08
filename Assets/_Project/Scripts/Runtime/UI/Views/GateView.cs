// 화면 View — 프리팹 Screens/ 루트에 붙는다. 참조 + Set 함수 + 이벤트만 (값은 Presenter).
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>출구·포탈 확인창. mode 상태: Extract·Deeper·Zone</summary>
    public class GateView : ViewBase
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text subtitle;
        [SerializeField, Optional] TMP_Text icon;
        [SerializeField, Optional] UiStateSwitch mode;
        [SerializeField] TMP_Text desc;
        [SerializeField, Optional] TMP_Text leftItems;
        [SerializeField] ButtonView goButton;
        [SerializeField] ButtonView stayButton;
        [SerializeField, Optional] ToggleView onlyRare;
        [SerializeField, Optional] BarView armBar;
        [SerializeField, Optional] CanvasGroup armDim;
        public ButtonView Go => goButton;
        public ButtonView Stay => stayButton;
        public ToggleView OnlyRare => onlyRare;
        public void Set(string m, string t, string sub, string glyph, string body, string left, string goLabel)
        {
            if (mode) mode.Set(m == "extract" ? "Extract" : m == "deeper" ? "Deeper" : "Zone");
            if (Has(title, "title")) UiText.Set(title, t);
            if (Has(subtitle, "subtitle")) UiText.Set(subtitle, sub);
            if (icon) UiText.Set(icon, glyph);
            if (Has(desc, "desc")) UiText.Set(desc, body);
            if (leftItems) UiText.Set(leftItems, left);
            goButton?.SetLabel(goLabel);
        }
        public void SetOnlyRare(bool show, string label, bool value) { if (!onlyRare) return; UiText.Show(onlyRare, show); if (show) onlyRare.Set(label, value); }
        public void SetArm(float k) { if (armBar) { UiText.Show(armBar, k < 1); armBar.Set(k); } if (armDim) armDim.alpha = k < 1 ? 0.45f : 1; }
        public override void PreviewSample() { Set("zone", "▼ 지하 1층 다음 구역", "부서진 성소(으)로 내려간다", "▼", "열지 않은 드문 오브젝트: <b>2</b>\n탐험률: <b>64%</b>", "⚠ 바닥에 남은 아이템 <b>3개</b>", "내려간다"); SetArm(1); }
    }
}
