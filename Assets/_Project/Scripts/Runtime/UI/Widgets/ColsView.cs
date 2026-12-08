// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>카드를 가로로 나란히 (결과 화면: 가져온 것 · 잃은 것)</summary>
    public class ColsView : ViewBase
    {
        [SerializeField] CardView cardTemplate;
        UiPool<CardView> pool;
        public void Set(IReadOnlyList<Blk> cards)
        {
            if (!Has(cardTemplate, "cardTemplate")) return;
            pool ??= new UiPool<CardView>(cardTemplate);
            pool.Sync(cards, (v, c, _) => v.Set(c));
        }
    }
}
