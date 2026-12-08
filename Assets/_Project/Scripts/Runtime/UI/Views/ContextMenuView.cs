// 화면 View — 프리팹 Screens/ 루트에 붙는다. 참조 + Set 함수 + 이벤트만 (값은 Presenter).
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>우클릭 메뉴: 제목 + 줄들</summary>
    public class ContextMenuView : ViewBase
    {
        [SerializeField] RectTransform frame;
        [SerializeField] TMP_Text title;
        [SerializeField] MenuItemView itemTemplate;
        UiPool<MenuItemView> items;
        public RectTransform Frame => frame;
        public IReadOnlyList<MenuItemView> Set(string t, IReadOnlyList<(string label, string state, string tip)> list)
        {
            if (Has(title, "title")) UiText.Set(title, t);
            if (!Has(itemTemplate, "itemTemplate")) return Array.Empty<MenuItemView>();
            items ??= new UiPool<MenuItemView>(itemTemplate);
            items.Sync(list, (v, d, _) => { v.Pointer.ClearHandlers(); v.Set(d.label, d.state, d.tip); });
            return items.Live;
        }
        public void Place(Vector2 panel) => UiRoot.Place(frame, panel);
        public override void PreviewSample() => Set("녹슨 마체테", new[] { ("반입 장비로", "", ""), ("판매  12 골드", "", ""), ("분해", "Disabled", "잠긴 아이템"), ("버리기", "Danger", "") });
        public override void ApplySample(UiSample s)
        {
            var l = new List<(string, string, string)>(); int i = 0;
            foreach (var t in s.Texts()) l.Add((t, i++ == s.Count ? "Danger" : "", ""));
            Set(s.Title, l);
        }
    }
}
