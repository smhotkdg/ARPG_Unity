// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>표 한 줄 (칸 글자 배열) — 상태 Normal·Head·Eq</summary>
    public class TableRowView : ViewBase
    {
        [SerializeField] TMP_Text[] cells = Array.Empty<TMP_Text>();
        [SerializeField, Optional] UiStateSwitch state;
        public void Set(IReadOnlyList<string> cols, string st)
        {
            for (int i = 0; i < cells.Length; i++) if (cells[i]) UiText.Set(cells[i], cols != null && i < cols.Count ? cols[i] : "");
            if (state) state.Set(string.IsNullOrEmpty(st) ? "Normal" : st);
        }
        public override void PreviewSample() => Set(new[] { "피해%", "120", "+20", "·", "<b>140</b>" }, "Normal");
    }
}
