// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>격자 칸: 문양 · 이름 · 개수 · (아이콘) · (버튼) — 상태 Normal·Empty·Full·On</summary>
    public class CellView : ViewBase
    {
        [SerializeField, Optional] TMP_Text glyph;
        [SerializeField, Optional] TMP_Text title;
        [SerializeField, Optional] TMP_Text count;
        [SerializeField, Optional] RawImage icon;
        [SerializeField, Optional] ButtonView button;
        [SerializeField, Optional] UiStateSwitch state;
        [SerializeField, Optional] UiPointer pointer;
        CellData d;
        void Awake()
        {
            if (!pointer) return;
            pointer.Click += e => { if (e.Button == 0) d?.Click?.Invoke(); };
            pointer.Enter += p => d?.Hover?.Invoke(p); pointer.Move += p => d?.Hover?.Invoke(p); pointer.Exit += () => d?.Leave?.Invoke();
        }
        static void T(TMP_Text t, string s) { if (!t) return; UiText.Show(t, !string.IsNullOrEmpty(s)); UiText.Set(t, s); }
        public void Set(CellData c)
        {
            d = c;
            T(glyph, c.Glyph); T(title, c.Name); T(count, c.Count);
            if (icon) { icon.texture = c.Icon; UiText.Show(icon, c.Icon != null); }
            if (button) { UiText.Show(button, c.Button != null); if (c.Button != null) button.Set(c.Button); }
            if (state) state.Set(c.State ?? "Normal");
            if (pointer) pointer.Tip = c.Tip;
        }
        public override void PreviewSample() => Set(new CellData { Glyph = "ᚠ", Name = "엘", Count = "×3", Button = new BtnData("합성 → 엘드", null) });
    }
}
