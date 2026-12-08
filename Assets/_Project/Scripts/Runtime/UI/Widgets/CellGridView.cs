// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>칸 격자 (Grid Layout Group) — 석판 보관함·전시·도박 선택지·도감 석판</summary>
    public class CellGridView : ViewBase
    {
        [SerializeField] CellView cellTemplate;
        UiPool<CellView> pool;
        public void Set(IReadOnlyList<CellData> cells)
        {
            if (!Has(cellTemplate, "cellTemplate")) return;
            pool ??= new UiPool<CellView>(cellTemplate);
            pool.Sync(cells, (v, c, _) => v.Set(c));
        }
        public override void PreviewSample() => Set(new[] { new CellData { Glyph = "ᚠ", Name = "엘", Count = "×3" }, new CellData { Glyph = "ᚢ", Name = "엘드", Count = "×0", State = "Empty" } });
    }
}
