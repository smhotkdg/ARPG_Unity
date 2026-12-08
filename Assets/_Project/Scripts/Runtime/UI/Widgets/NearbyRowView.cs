// 게임 전용 위젯 View — 모양은 프리팹, 값은 Presenter.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>'주변' 목록 한 줄: 아이콘(또는 문양) · 이름 · 크기</summary>
    public class NearbyRowView : ViewBase
    {
        [SerializeField, Optional] RawImage icon;
        [SerializeField, Optional] TMP_Text glyph;
        [SerializeField] TMP_Text title;
        [SerializeField, Optional] TMP_Text size;
        [SerializeField] UiPointer pointer;
        public UiPointer Pointer => pointer;
        public void Set(Texture tex, string g, string name, string sz)
        {
            if (icon) { UiText.Show(icon, tex != null); icon.texture = tex; }
            if (glyph) { UiText.Show(glyph, tex == null); UiText.Set(glyph, g ?? "·"); }
            if (Has(title, "title")) UiText.Set(title, name);
            if (size) UiText.Set(size, sz);
        }
        public override void PreviewSample() => Set(null, "◆", "<color=#ffe14a>아주 긴 이름의 레어 장비 — 깨지는지 확인</color> ●●○", "2×3");
    }
}
