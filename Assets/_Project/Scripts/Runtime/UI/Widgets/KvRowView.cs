// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>키 · 값 한 줄 (결과·능력치·확률표)</summary>
    public class KvRowView : ViewBase
    {
        [SerializeField] TMP_Text key;
        [SerializeField] TMP_Text value;
        [SerializeField, Optional] UiStateSwitch state;
        public void Set(string k, string v, string st = null)
        {
            if (Has(key, "key")) UiText.Set(key, k);
            if (Has(value, "value")) UiText.Set(value, v);
            if (state) state.Set(st ?? "Normal");
        }
        public override void PreviewSample() => Set("처치 수 · 레벨", "<b>128 · Lv 14</b>");
    }
}
