// 게임 전용 위젯 View — 모양은 프리팹, 값은 Presenter.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>우클릭 메뉴 한 줄. 상태: Normal·Danger·Off</summary>
    public class MenuItemView : ViewBase
    {
        [SerializeField] TMP_Text label;
        [SerializeField, Optional] UiStateSwitch state;
        [SerializeField] UiPointer pointer;
        public UiPointer Pointer => pointer;
        public void Set(string text, string st, string tip)
        {
            if (Has(label, "label")) UiText.Set(label, text);
            if (state) state.Set(st);
            if (pointer) pointer.Tip = tip;
        }
    }
}
