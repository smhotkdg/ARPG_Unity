// 게임 전용 위젯 View — 모양은 프리팹, 값은 Presenter.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>스킬 칸 (좌클릭·스킬 1~4·구르기·우클릭): 바탕색(스킬 색 데이터) · 문양 · 이름 · 키 · 강화 수 · 충전 · 재사용 부채꼴 · 자원 막대.
    /// 상태: avail = Normal·NoMana·Locked·Active·Empty / pulse = None·Ready·Cast·Fail / res = None·Oil·Mana·Charge</summary>
    public class SkillSlotView : ViewBase
    {
        [SerializeField] Image background;
        [SerializeField] TMP_Text glyph;
        [SerializeField, Optional] Image iconImage;   // u0.19.2 스킬 아이콘 그림 (있으면 문양 글자 대신)
        [SerializeField, Optional] TMP_Text title;
        [SerializeField] TMP_Text key;
        [SerializeField, Optional] TMP_Text rank;
        [SerializeField, Optional] TMP_Text charges;
        [SerializeField, Optional] TMP_Text resText;
        [SerializeField, Optional] Image cooldown;
        [SerializeField, Optional] BarView resBar;
        [SerializeField, Optional] GameObject lockIcon;
        [SerializeField, Optional] UiStateSwitch avail;
        [SerializeField, Optional] UiStateSwitch pulse;
        [SerializeField, Optional] UiStateSwitch resKind;
        [SerializeField, Optional] UiPointer pointer;
        Color baseColor; bool baseSet;
        static void T(TMP_Text t, string s) { if (!t) return; UiText.Show(t, !string.IsNullOrEmpty(s)); UiText.Set(t, s); }

        /// <summary>바탕색: null이면 프리팹 색</summary>
        public void SetLook(string glyphText, string name, string keyText, Color? bg, Sprite icon = null)
        {
            if (!baseSet && background) { baseColor = background.color; baseSet = true; }
            T(glyph, glyphText); T(title, name); T(key, keyText);
            if (iconImage) { iconImage.sprite = icon; iconImage.enabled = icon != null; if (icon != null && glyph) UiText.Show(glyph, false); }
            if (background) background.color = bg ?? baseColor;
        }
        public void SetRank(string s) => T(rank, s);
        public void SetCharges(string s) => T(charges, s);
        public void SetLocked(bool on) { if (lockIcon) UiText.Show(lockIcon, on); }
        public void SetCooldown(float frac) => Cooldown.Set(cooldown, frac);
        public void SetAvail(string s) { if (avail) avail.Set(s); }
        public void SetPulse(string s) { if (pulse) pulse.Set(s); }
        public void SetResource(string kind, float frac, string text)
        {
            if (resKind) resKind.Set(kind ?? "None");
            if (resBar) { UiText.Show(resBar, kind != null && kind != "None"); resBar.Set(frac); }
            T(resText, text);
        }
        public void SetTip(string t) { if (pointer) pointer.Tip = t; }
        public override void PreviewSample() { SetLook("⚔", "가르기", "1", new Color(0.55f, 0.25f, 0.2f)); SetRank("2"); SetCooldown(0.35f); }
    }
}
