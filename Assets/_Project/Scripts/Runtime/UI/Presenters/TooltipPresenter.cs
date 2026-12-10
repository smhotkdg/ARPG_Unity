// 화면에 하나 뜨는 툴팁 (아이템 툴팁 + UiPointer.Tip 글자 툴팁). 위치는 커서 옆, 화면 밖으로 나가지 않게 (web Tooltip.place: 오른쪽, 넘치면 왼쪽, 세로 가운데).
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.UI
{
    public class TooltipPresenter
    {
        public const string ID = "tooltip";
        [field: Game.Core.ResetOnPlay] public static TooltipPresenter Instance { get; private set; }
        readonly UiRoot root; TooltipView v; bool shown;

        public TooltipPresenter(UiRoot root)
        {
            this.root = root; Instance = this;
            UiPointer.ShowTip = (t, p) => { if (!string.IsNullOrEmpty(t)) Show(new Doc { Blk.T(t, "Plain") }, null, p); };
            UiPointer.MoveTip = Move; UiPointer.HideTip = Hide;
        }
        public void Show(IReadOnlyList<Blk> lines, ItemCellData icon, Vector2 screen)
        {
            v = root.Show<TooltipView>(ID); if (!v) return;
            v.Show(icon, lines); shown = true; Move(screen);
        }
        public void Move(Vector2 screen)
        {
            if (!shown || !v) return;
            var p = root.ScreenToPanel(screen); var size = v.Size; var panel = root.PanelSize;
            var x = p.x + 18; var y = p.y - size.y / 2;
            if (x + size.x > panel.x - 10) x = p.x - size.x - 18;
            y = Mathf.Max(8, Mathf.Min(panel.y - 8 - size.y, y));
            v.Place(new Vector2(x, y));
        }
        public void Hide() { if (!shown) return; shown = false; if (v) v.Hide(); }
    }
}
