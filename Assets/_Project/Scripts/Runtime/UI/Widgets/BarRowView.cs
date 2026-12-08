// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>이름 · 막대 · 값 한 줄 (감정 등급 확률 · 천장)</summary>
    public class BarRowView : ViewBase
    {
        [SerializeField, Optional] TMP_Text label;
        [SerializeField] BarView bar;
        [SerializeField, Optional] TMP_Text right;
        public void Set(string l, float v, string r)
        {
            if (label) { UiText.Show(label, !string.IsNullOrEmpty(l)); UiText.Set(label, l); }
            if (Has(bar, "bar")) bar.Set(v);
            if (right) { UiText.Show(right, !string.IsNullOrEmpty(r)); UiText.Set(right, r); }
        }
        public override void PreviewSample() => Set("천장 12/30", 0.4f, "");
    }
}
