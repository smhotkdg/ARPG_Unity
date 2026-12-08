// 게임 전용 위젯 View — 모양은 프리팹, 값은 Presenter.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>크기 있는 격자 (가방·안전 주머니·창고): 칸 크기 × 열·행, 아이템 칸 템플릿, 놓을 자리 표시(Ok·Bad)</summary>
    public class ItemGridView : ViewBase
    {
        [SerializeField] RectTransform area;
        [SerializeField] ItemCellView cellTemplate;
        [SerializeField, Optional] LayoutElement layout;
        [SerializeField, Optional] RectTransform highlight;
        [SerializeField, Optional] UiStateSwitch highlightState;
        [NonSerialized] public object Grid;
        UiPool<ItemCellView> pool;
        float cell = ItemArt.CELL;
        public IReadOnlyList<ItemCellView> Cells => pool?.Live ?? (IReadOnlyList<ItemCellView>)Array.Empty<ItemCellView>();

        public void SetSize(int cols, int rows, float cellPx)
        {
            cell = cellPx;
            if (!Has(area, "area")) return;
            var s = new Vector2(cols * cell * UiRoot.K, rows * cell * UiRoot.K);
            area.sizeDelta = s;
            if (layout) { layout.preferredWidth = layout.minWidth = s.x; layout.preferredHeight = layout.minHeight = s.y; }
        }
        public void Clear() { if (cellTemplate) { pool ??= new UiPool<ItemCellView>(cellTemplate); pool.ReleaseAll(); } HideHighlight(); }
        public ItemCellView Add(ItemCellData d, int x, int y)
        {
            if (!Has(cellTemplate, "cellTemplate")) return null;
            pool ??= new UiPool<ItemCellView>(cellTemplate);
            var v = pool.Get(); v.Set(d);
            v.Rect.anchoredPosition = new Vector2(x * cell * UiRoot.K, -y * cell * UiRoot.K);
            if (highlight) highlight.SetAsLastSibling();
            return v;
        }
        /// <summary>화면 좌표 → 칸 단위 (왼쪽 위 0, 소수)</summary>
        public Vector2 CellAt(Vector2 screen)
        {
            if (!area) return Vector2.zero;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, null, out var l);
            var r = area.rect;
            return new Vector2((l.x - r.xMin) / (cell * UiRoot.K), (r.yMax - l.y) / (cell * UiRoot.K));
        }
        public void ShowHighlight(int x, int y, int w, int h, bool ok)
        {
            if (!highlight) return;
            UiText.Show(highlight, true); highlight.SetAsLastSibling();
            highlight.anchoredPosition = new Vector2(x * cell * UiRoot.K, -y * cell * UiRoot.K);
            highlight.sizeDelta = new Vector2(w * cell * UiRoot.K, h * cell * UiRoot.K);
            if (highlightState) highlightState.Set(ok ? "Ok" : "Bad");
        }
        public void HideHighlight() { if (highlight) UiText.Show(highlight, false); }
    }
}
