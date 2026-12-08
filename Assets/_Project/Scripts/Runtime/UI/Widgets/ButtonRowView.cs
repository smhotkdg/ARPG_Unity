// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>버튼 줄 (보통·주요·위험 버튼 템플릿) — 탭 줄로도 쓴다(켜진 버튼 = On)</summary>
    public class ButtonRowView : ViewBase
    {
        [SerializeField] ButtonView buttonTemplate;
        [SerializeField, Optional] ButtonView primaryTemplate;
        [SerializeField, Optional] ButtonView dangerTemplate;
        ButtonPools pools;
        public void Set(IReadOnlyList<BtnData> list)
        {
            if (!Has(buttonTemplate, "buttonTemplate")) return;
            pools ??= new ButtonPools(buttonTemplate, primaryTemplate, dangerTemplate);
            pools.Release(); if (list != null) foreach (var b in list) pools.Add(b);
        }
        public override void PreviewSample() => Set(new[] { new BtnData("확인", null, null, "go"), new BtnData("취소", null) });
    }
}
