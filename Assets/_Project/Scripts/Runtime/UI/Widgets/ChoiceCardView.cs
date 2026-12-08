// 게임 전용 위젯 View — 모양은 프리팹, 값은 Presenter.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>레벨업 선택 카드 (3지선다·슬롯 교체). 상태 kind: Main·Owned·NewSkill·Passive·Variant·Slot</summary>
    public class ChoiceCardView : ViewBase
    {
        [SerializeField] Image iconBg;
        [SerializeField] TMP_Text icon;
        [SerializeField, Optional] TMP_Text cat;
        [SerializeField] TMP_Text title;
        [SerializeField, Optional] TMP_Text cardName;
        [SerializeField, Optional] TMP_Text tagLine;
        [SerializeField, Optional] TMP_Text desc;
        [SerializeField, Optional] TMP_Text cost;
        [SerializeField, Optional] TMP_Text key;
        [SerializeField, Optional] GameObject synergy;
        [SerializeField, Optional] UiStateSwitch kind;
        [SerializeField] UiPointer pointer;
        public UiPointer Pointer => pointer;
        static void T(TMP_Text t, string s) { if (!t) return; UiText.Show(t, !string.IsNullOrEmpty(s)); UiText.Set(t, s); }
        public void Set(ChoiceCardData d)
        {
            if (iconBg) iconBg.color = d.IconColor;
            T(icon, d.Glyph); T(cat, d.Cat); T(title, d.Title); T(cardName, d.CardName); T(tagLine, d.Tag); T(desc, d.Desc); T(cost, d.Cost); T(key, d.Key);
            if (synergy) UiText.Show(synergy, d.Synergy);
            if (kind) kind.Set(d.Kind ?? "Owned");
        }
        public override void PreviewSample() => Set(new ChoiceCardData { Glyph = "❂", IconColor = new Color(0.4f, 0.3f, 0.2f), Cat = "새 스킬", Title = "회오리", Tag = "액티브 · 근접", Desc = "주변의 적을 휘감아 120% 피해. 아주 긴 설명이 들어가도 카드 밖으로 넘치지 않아야 한다.", Cost = "기력 20 · 재사용 6s", Key = "[1]", Kind = "NewSkill", Synergy = true });
    }
}
