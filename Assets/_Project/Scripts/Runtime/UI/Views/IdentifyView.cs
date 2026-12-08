// 화면 View — 프리팹 Screens/ 루트에 붙는다. 참조 + Set 함수 + 이벤트만 (값은 Presenter).
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>감정 연출: 카드가 한 장씩 뒤집힌다</summary>
    public class IdentifyView : ViewBase
    {
        [SerializeField] TMP_Text title;
        [SerializeField, Optional] TMP_Text hint;
        [SerializeField] IdCardView cardTemplate;
        [SerializeField] ButtonView button;
        UiPool<IdCardView> cards;
        public ButtonView Button => button;
        public IReadOnlyList<IdCardView> Set(string t, string h, int n)
        {
            if (Has(title, "title")) UiText.Set(title, t);
            if (hint) UiText.Set(hint, h);
            if (!Has(cardTemplate, "cardTemplate")) return Array.Empty<IdCardView>();
            cards ??= new UiPool<IdCardView>(cardTemplate);
            cards.ReleaseAll(); for (int i = 0; i < n; i++) cards.Get();
            return cards.Live;
        }
        public override void PreviewSample() => Set("감정", "카드를 눌러 하나씩 뒤집는다", 3);
        public override void ApplySample(UiSample s) { var c = Set(s.Title, s.Sub, s.Count); for (int i = 0; i < c.Count; i++) if (i % 2 == 0) c[i].SetBack(s.Title); else c[i].SetFront(new ItemCellData { W = 1, H = 2 }, s.Doc(), "Rare"); }
    }
}
