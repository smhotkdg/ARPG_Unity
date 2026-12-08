// 게임 전용 위젯 View — 모양은 프리팹, 값은 Presenter.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>장비창: 장비 칸 10개 (배치는 프리팹)</summary>
    public class EquipBoxView : ViewBase
    {
        [SerializeField] EquipSlotView[] slots = Array.Empty<EquipSlotView>();
        public IReadOnlyList<EquipSlotView> Slots => slots;
        public EquipSlotView Get(string id) { foreach (var s in slots) if (s && s.Slot == id) return s; return null; }
    }
}
