// 게임 전용 위젯 View — 모양은 프리팹, 값은 Presenter.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>장비 칸 하나 (슬롯 ID는 Inspector에서). 상태: Empty·Filled·Disabled</summary>
    public class EquipSlotView : ViewBase
    {
        [SerializeField] string slot;
        [SerializeField] ItemCellView cell;
        [SerializeField, Optional] TMP_Text label;
        [SerializeField, Optional] UiStateSwitch state;
        [SerializeField, Optional] UiPointer pointer;
        public string Slot => slot;
        public ItemCellView Cell => cell;
        public UiPointer Pointer => pointer;
        public void SetEmpty(string text, bool disabled)
        {
            if (cell) UiText.Show(cell, false);
            if (label) { UiText.Show(label, true); UiText.Set(label, text); }
            if (state) state.Set(disabled ? "Disabled" : "Empty");
        }
        public ItemCellView SetItem(ItemCellData d)
        {
            if (label) UiText.Show(label, false);
            if (state) state.Set("Filled");
            if (!Has(cell, "cell")) return null;
            UiText.Show(cell, true); cell.Set(d); return cell;
        }
    }
}
