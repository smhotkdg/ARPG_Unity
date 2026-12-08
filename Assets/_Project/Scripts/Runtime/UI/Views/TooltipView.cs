// 화면 View — 프리팹 Screens/ 루트에 붙는다. 참조 + Set 함수 + 이벤트만 (값은 Presenter).
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>툴팁 하나 (아이템: 큰 아이콘 + 줄들 / 글자만)</summary>
    public class TooltipView : ViewBase
    {
        [SerializeField] RectTransform frame;
        [SerializeField, Optional] ItemCellView icon;
        [SerializeField] DocView lines;
        public void Show(ItemCellData ic, IReadOnlyList<Blk> d)
        {
            UiText.Show(gameObject, true);
            if (icon) { UiText.Show(icon, ic != null); if (ic != null) icon.Set(ic); }
            if (Has(lines, "lines")) lines.Set(d);
            if (frame) LayoutRebuilder.ForceRebuildLayoutImmediate(frame);
        }
        /// <summary>틀 크기 (웹 px)</summary>
        public Vector2 Size => frame ? frame.rect.size / UiRoot.K : new Vector2(300, 200);
        public void Place(Vector2 panel) => UiRoot.Place(frame, panel);
        public void Hide() => UiText.Show(gameObject, false);
        public override void PreviewSample() => Show(new ItemCellData { W = 1, H = 3, Rarity = new Color(1f, 0.88f, 0.29f) },
            new[] { Blk.T("녹슨 마체테", "Name"), Blk.T("한손 무기 · 레어", "Sub"), Blk.T("피해 5 - 10", "Base"), Blk.T("+12% 공격 속도", "Mod"), Blk.T("끌기: 옮기기 · 우클릭: 메뉴", "Hint") });
        public override void ApplySample(UiSample s) => Show(s.Count > 0 ? new ItemCellData { W = 1, H = Mathf.Clamp(s.Count, 1, 4), Rarity = new Color(1f, 0.6f, 0.16f) } : null, s.Doc());
    }
}
