// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>아이템 칩: 작은 아이콘 + 이름 (올리면 툴팁)</summary>
    public class ChipView : ViewBase
    {
        [SerializeField] RawImage icon;
        [SerializeField] TMP_Text text;
        [SerializeField, Optional] UiPointer pointer;
        ChipData d;
        void Awake()
        {
            if (!pointer) return;
            pointer.Enter += p => d?.Hover?.Invoke(p); pointer.Move += p => d?.Hover?.Invoke(p);
            pointer.Exit += () => d?.Leave?.Invoke(); pointer.Click += e => { if (e.Button == 0) d?.Click?.Invoke(); };
        }
        public void Set(ChipData data)
        {
            d = data;
            if (Has(icon, "icon")) { icon.texture = data.Icon; icon.enabled = data.Icon != null; }
            if (Has(text, "text")) UiText.Set(text, data.Text);
        }
        public override void PreviewSample() => Set(new ChipData { Text = "<color=#ffe14a>낡은 곡괭이</color> ●○" });
    }
}
