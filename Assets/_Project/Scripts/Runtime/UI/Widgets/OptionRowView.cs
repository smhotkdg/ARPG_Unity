// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>설정 한 줄: 이름(+설명) + 선택 버튼들(켜진 것 = On)</summary>
    public class OptionRowView : ViewBase
    {
        [SerializeField] TMP_Text label;
        [SerializeField] ButtonView buttonTemplate;
        ButtonPools pools;
        public void Set(string text, IReadOnlyList<BtnData> opts)
        {
            if (Has(label, "label")) UiText.Set(label, text);
            if (!Has(buttonTemplate, "buttonTemplate")) return;
            pools ??= new ButtonPools(buttonTemplate, null, null);
            pools.Release(); if (opts != null) foreach (var o in opts) pools.Add(o);
        }
        public override void PreviewSample() => Set("화면 흔들림", new[] { new BtnData("끔", null), new BtnData("약하게", null) { On = true }, new BtnData("보통", null) });
    }
}
