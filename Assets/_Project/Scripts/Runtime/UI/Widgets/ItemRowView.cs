// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>아이템 줄: (안내 글) + 칩들 + 버튼들</summary>
    public class ItemRowView : ViewBase
    {
        [SerializeField, Optional] TMP_Text note;
        [SerializeField] ChipView chipTemplate;
        [SerializeField] ButtonView buttonTemplate;
        [SerializeField, Optional] ButtonView primaryTemplate;
        [SerializeField, Optional] ButtonView dangerTemplate;
        UiPool<ChipView> chips; ButtonPools btns;
        public void Set(string text, IReadOnlyList<ChipData> cs, IReadOnlyList<BtnData> bs)
        {
            if (!Has(chipTemplate, "chipTemplate") || !Has(buttonTemplate, "buttonTemplate")) return;
            chips ??= new UiPool<ChipView>(chipTemplate); btns ??= new ButtonPools(buttonTemplate, primaryTemplate, dangerTemplate);
            if (note) { UiText.Show(note, !string.IsNullOrEmpty(text)); UiText.Set(note, text); note.transform.SetAsFirstSibling(); }
            chips.ReleaseAll(); btns.Release();
            if (cs != null) foreach (var c in cs) chips.Get().Set(c);
            if (bs != null) foreach (var b in bs) btns.Add(b);
        }
        public override void PreviewSample() => Set("", new[] { new ChipData { Text = "<color=#7d97ff>마법 작업복</color>" } }, new[] { new BtnData("120 골드", null) });
    }
}
