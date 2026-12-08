// 게임 전용 위젯 View — 모양은 프리팹, 값은 Presenter.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>베이스캠프 시설 탭 버튼: 문양 · 이름 · 알림 배지. 상태 On·Off</summary>
    public class FacilityTabView : ViewBase
    {
        [SerializeField] Button button;
        [SerializeField, Optional] TMP_Text icon;
        [SerializeField] TMP_Text label;
        [SerializeField, Optional] GameObject badge;
        [SerializeField, Optional] TMP_Text badgeText;
        [SerializeField, Optional] UiStateSwitch state;
        public event Action Clicked;
        public void ClearClicked() => Clicked = null;
        void Awake() { if (button) button.onClick.AddListener(() => Clicked?.Invoke()); }
        public void Set(string glyph, string name, string badgeCount, bool on)
        {
            if (icon) UiText.Set(icon, glyph);
            if (Has(label, "label")) UiText.Set(label, name);
            if (badge) UiText.Show(badge, !string.IsNullOrEmpty(badgeCount));
            if (badgeText) UiText.Set(badgeText, badgeCount);
            if (state) state.Set(on ? "On" : "Off");
        }
        public override void PreviewSample() => Set("⚒", "정비 작업대", "2", true);
    }
}
