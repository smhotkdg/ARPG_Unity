// 화면 View — 프리팹 Screens/ 루트에 붙는다. 참조 + Set 함수 + 이벤트만 (값은 Presenter).
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>판 중 가방: 주변(바닥 아이템) 목록 · 장비창 · 가방 · 안전 주머니 · 능력치</summary>
    public class InventoryView : ViewBase
    {
        [SerializeField] ButtonView closeButton;
        [SerializeField] RectTransform nearbyColumn;
        [SerializeField] NearbyRowView nearbyTemplate;
        [SerializeField, Optional] TMP_Text nearbyEmpty;
        [SerializeField, Optional] ToggleView skipEquip;
        [SerializeField, Optional] ButtonView pickAllButton;
        [SerializeField] EquipBoxView equip;
        [SerializeField] ItemGridView bag;
        [SerializeField] ItemGridView safe;
        [SerializeField, Optional] DocView stats;
        UiPool<NearbyRowView> rows;
        public ButtonView Close => closeButton;
        public RectTransform NearbyColumn => nearbyColumn;
        public ToggleView SkipEquip => skipEquip;
        public ButtonView PickAll => pickAllButton;
        public EquipBoxView Equip => equip;
        public ItemGridView Bag => bag;
        public ItemGridView Safe => safe;
        public void SetStats(IReadOnlyList<Blk> d) { if (stats) stats.Set(d); }
        public void ClearNearby(bool empty) { if (nearbyTemplate) { rows ??= new UiPool<NearbyRowView>(nearbyTemplate); rows.ReleaseAll(); } if (nearbyEmpty) UiText.Show(nearbyEmpty, empty); }
        public NearbyRowView AddNearby() { if (!Has(nearbyTemplate, "nearbyTemplate")) return null; rows ??= new UiPool<NearbyRowView>(nearbyTemplate); return rows.Get(); }
        public override void PreviewSample() => ApplySample(null);
        public override void ApplySample(UiSample s)
        {
            int n = s ? s.Count : 8;
            if (s) { s.FillGrid(bag, 10, 6); SetStats(s.Doc()); } else if (bag) { bag.SetSize(10, 6, ItemArt.CELL); bag.Clear(); }
            if (safe) { safe.SetSize(2, 2, ItemArt.CELL); safe.Clear(); }
            ClearNearby(n == 0);
            for (int i = 0; i < Mathf.Min(n, 6); i++) { var r = AddNearby(); if (r) r.Set(null, "◆", s ? s.Title : "바닥의 아이템 " + (i + 1), "1×2"); }
        }
    }
}
