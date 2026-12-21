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
        [Tooltip("u0.19.2 이름·부제 뒤 띠 (frame 자식, ignoreLayout, 위쪽 늘이기) — 아이템이면 등급 색으로 물든다")] [SerializeField, Optional] Graphic header;
        [Tooltip("u0.19.2 구역 제목 위 구분선 템플릿 (frame 자식, 꺼 둠, ignoreLayout)")] [SerializeField, Optional] Graphic divider;
        [Tooltip("머리띠 색 = 등급 색을 이 비율로 섞음 (나머지는 머리띠 원래 색)")] [SerializeField, Range(0, 1)] float headerTint = 0.28f;
        UiPool<Graphic> dividers; Color headerBase; bool headerInit;
        public void Show(ItemCellData ic, IReadOnlyList<Blk> d)
        {
            UiText.Show(gameObject, true);
            if (icon) { UiText.Show(icon, ic != null); if (ic != null) icon.Set(ic); }
            if (Has(lines, "lines")) lines.Set(d);
            if (frame) LayoutRebuilder.ForceRebuildLayoutImmediate(frame);
            Decorate(ic);
        }
        /// <summary>머리띠는 이름·부제 줄 아래까지, 구분선은 구역 제목(Sec·CmpTitle) 줄 위 여백에</summary>
        void Decorate(ItemCellData ic)
        {
            if (!frame || !lines) return;
            if (header)
            {
                if (!headerInit) { headerInit = true; headerBase = header.color; }
                float bottom = float.NaN;
                foreach (var (st, rt) in lines.Made) { if (st != "Name" && st != "Sub") break; bottom = Bottom(rt); }
                UiText.Show(header, !float.IsNaN(bottom));
                if (!float.IsNaN(bottom))
                {
                    var hr = header.rectTransform; var top = frame.rect.yMax;
                    hr.anchorMin = new Vector2(0, 1); hr.anchorMax = new Vector2(1, 1); hr.pivot = new Vector2(0.5f, 1);
                    hr.anchoredPosition = Vector2.zero; hr.sizeDelta = new Vector2(0, top - bottom + 6);
                    var c = ic != null ? Color.Lerp(headerBase, ic.Rarity, headerTint) : headerBase; c.a = headerBase.a; header.color = c;
                }
            }
            if (divider)
            {
                dividers ??= new UiPool<Graphic>(divider);
                dividers.ReleaseAll();
                foreach (var (st, rt) in lines.Made)
                {
                    if (st != "Sec" && st != "CmpTitle") continue;
                    var d = dividers.Get(); var dr = d.rectTransform; var tm = rt.GetComponent<TMP_Text>();
                    var y = Bottom(rt) + rt.rect.height - (tm ? tm.margin.y * 0.5f : 0);
                    dr.anchorMin = new Vector2(0, 1); dr.anchorMax = new Vector2(1, 1); dr.pivot = new Vector2(0.5f, 0.5f);
                    dr.anchoredPosition = new Vector2(0, y - frame.rect.yMax); dr.sizeDelta = new Vector2(-28, dr.sizeDelta.y);
                }
            }
        }
        float Bottom(RectTransform rt) => frame.InverseTransformPoint(rt.TransformPoint(new Vector3(0, rt.rect.yMin, 0))).y;
        /// <summary>틀 크기 (웹 px)</summary>
        public Vector2 Size => frame ? frame.rect.size / UiRoot.K : new Vector2(300, 200);
        public void Place(Vector2 panel) => UiRoot.Place(frame, panel);
        public void Hide() => UiText.Show(gameObject, false);
        public override void PreviewSample() => Show(new ItemCellData { W = 1, H = 3, Rarity = new Color(1f, 0.88f, 0.29f) },
            new[] { Blk.T("녹슨 마체테", "Name"), Blk.T("한손 무기 · 레어", "Sub"), Blk.T("피해 5 - 10", "Base"), Blk.T("+12% 공격 속도", "Mod"), Blk.T("끌기: 옮기기 · 우클릭: 메뉴", "Hint") });
        public override void ApplySample(UiSample s) => Show(s.Count > 0 ? new ItemCellData { W = 1, H = Mathf.Clamp(s.Count, 1, 4), Rarity = new Color(1f, 0.6f, 0.16f) } : null, s.Doc());
    }
}
