// 화면 View — 프리팹 Screens/ 루트에 붙는다. 참조 + Set 함수 + 이벤트만 (값은 Presenter).
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>베이스캠프: 제목·기록 · 창고/반입 장비 패널 · 시설 탭 줄 · 시설 패널(문서) · 아래 버튼.
    /// u0.19.2 캠프 장면: 아무것도 열지 않으면 배경·캐릭터·시설 표지(spots)만 보이고, 표지를 누르면 창고(+시설 패널)가 열린다</summary>
    public class TownView : ViewBase
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text stats;
        [SerializeField] TMP_Text gold;
        [SerializeField, Optional] TMP_Text materials;
        [SerializeField] ButtonView bulkButton;
        [SerializeField, Optional] DocView overflow;
        [SerializeField] EquipBoxView equip;
        [SerializeField] ButtonView kitButton;
        [SerializeField, Optional] TMP_Text stashTitle;
        [SerializeField] ItemGridView stash;
        [SerializeField] FacilityTabView tabTemplate;
        [SerializeField] TMP_Text panelTitle;
        [SerializeField, Optional] ButtonView stashHelp;
        [SerializeField, Optional] ButtonView panelHelp;
        [SerializeField] DocView tabBody;
        [SerializeField, Optional] ScrollRect tabScroll;
        [SerializeField] ButtonRowView buttons;
        [SerializeField, Optional] TMP_Text help;
        [SerializeField, Optional] ButtonRowView system;
        [Header("u0.19.2 캠프 장면")]
        [SerializeField, Optional] GameObject campLayer;        // 표지·캐릭터 (장면 모드에서만)
        [SerializeField, Optional] Image backdrop;               // 배경 그림 (ui_town_bg, 없으면 코드 그림)
        [SerializeField, Optional] Image hero;                   // 가운데 캐릭터
        [SerializeField, Optional] FacilityTabView spotTemplate; // 시설 표지 (TABS 순서 = spots 순서)
        [SerializeField, Optional] RectTransform[] spots;
        [SerializeField, Optional] GameObject stashPanel, facilityBar, facilityPanel;
        [SerializeField, Optional] ButtonView closeButton;       // 열린 시설 닫기 → 장면으로
        [SerializeField, Optional] GameObject[] sceneOnly;       // u0.20.0 걷는 마을에서 감출 것 (제목 띠·제목·기록·아래 버튼 줄)
        UiPool<FacilityTabView> tabs, spotViews;
        public event Action<int> TabClicked;
        public event Action CloseClicked;
        public event Action StashHelpClicked, PanelHelpClicked;
        public ButtonView Bulk => bulkButton;
        public ButtonView Kit => kitButton;
        public EquipBoxView Equip => equip;
        public ItemGridView Stash => stash;
        void Awake() { if (closeButton) closeButton.Clicked += () => CloseClicked?.Invoke(); if (stashHelp) stashHelp.Clicked += () => StashHelpClicked?.Invoke(); if (panelHelp) panelHelp.Clicked += () => PanelHelpClicked?.Invoke(); }

        public void SetHeader(string t, string st) { if (Has(title, "title")) UiText.Set(title, t); if (Has(stats, "stats")) UiText.Set(stats, st); }
        public void SetStashInfo(string g, string mats, string stashT) { if (Has(gold, "gold")) UiText.Set(gold, g); if (materials) UiText.Set(materials, mats); if (stashTitle) UiText.Set(stashTitle, stashT); }
        public void SetOverflow(IReadOnlyList<Blk> d) { if (!overflow) return; UiText.Show(overflow, d != null && d.Count > 0); overflow.Set(d); }
        public void SetTabs(IReadOnlyList<(string icon, string label, string badge, bool on)> list)
        {
            if (!Has(tabTemplate, "tabTemplate")) return;
            tabs ??= new UiPool<FacilityTabView>(tabTemplate);
            if (tabs.Live.Count != list.Count)
            {
                tabs.ReleaseAll();
                for (int i = 0; i < list.Count; i++) { var v = tabs.Get(); var k = i; v.ClearClicked(); v.Clicked += () => TabClicked?.Invoke(k); }
            }
            for (int i = 0; i < list.Count; i++) tabs.Live[i].Set(list[i].icon, list[i].label, list[i].badge, list[i].on);
            if (!spotTemplate) return;
            spotViews ??= new UiPool<FacilityTabView>(spotTemplate);
            if (spotViews.Live.Count != list.Count)
            {
                spotViews.ReleaseAll();
                for (int i = 0; i < list.Count; i++)
                {
                    var v = spotViews.Get(); var k = i; v.ClearClicked(); v.Clicked += () => TabClicked?.Invoke(k);
                    var rt = (RectTransform)v.transform;
                    if (spots != null && i < spots.Length && spots[i]) { rt.SetParent(spots[i], false); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero; }
                }
            }
            for (int i = 0; i < list.Count; i++) spotViews.Live[i].Set(list[i].icon, list[i].label, list[i].badge, false);
        }
        /// <summary>장면 모드(camp) ↔ 창고 열림 (+ 시설 패널)</summary>
        /// <param name="walk">u0.20.0 걷는 마을: 배경·표지·제목·아래 버튼을 감추고 월드가 보이게, 시설 탭 줄도 감춘다(걸어가서 연다)</param>
        public void SetCamp(bool camp, bool showFacility, bool walk = false)
        {
            if (backdrop) backdrop.gameObject.SetActive(!walk);
            if (sceneOnly != null) foreach (var o in sceneOnly) if (o) o.SetActive(!walk);
            if (campLayer) campLayer.SetActive(camp && !walk);
            if (stashPanel) stashPanel.SetActive(!camp);
            if (facilityBar) facilityBar.SetActive(!camp && !walk);
            if (facilityPanel) facilityPanel.SetActive(!camp && showFacility);
            if (closeButton) closeButton.gameObject.SetActive(!camp);
        }
        public void SetScene(Sprite back, Sprite heroSprite)
        {
            if (backdrop) { backdrop.sprite = back; backdrop.enabled = back != null; }
            if (hero) { hero.sprite = heroSprite; hero.enabled = heroSprite != null; }
        }
        public void SetHeroFrame(Sprite s) { if (hero && s) hero.sprite = s; }
        public void SetPanel(string t, bool showHelp, IReadOnlyList<Blk> body, bool scrollTop)
        {
            if (Has(panelTitle, "panelTitle")) UiText.Set(panelTitle, t);
            if (panelHelp) UiText.Show(panelHelp, showHelp);
            if (Has(tabBody, "tabBody")) tabBody.Set(body);
            if (scrollTop && tabScroll) tabScroll.verticalNormalizedPosition = 1;
        }
        public void SetButtons(IReadOnlyList<BtnData> b) { if (Has(buttons, "buttons")) buttons.Set(b); }
        public void SetHelp(string s) { if (help) UiText.Set(help, s); }
        public void SetSystem(IReadOnlyList<BtnData> b) { if (system) system.Set(b); }
        public override void PreviewSample() => ApplySample(null);
        public override void ApplySample(UiSample s)
        {
            SetHeader(s ? s.Title : "저주받은 원정대", "원정 12 · 탈출 9 · 사망 3 · 최고 지하 7층");
            SetStashInfo("은행 골드 " + (s ? s.Number : 12500).ToString("N0"), "고철 4 · 정제 부품 2", "창고 10 × 8");
            if (s) s.FillGrid(stash, 10, 8); else if (stash) { stash.SetSize(10, 8, ItemArt.CELL); stash.Clear(); }
            var t = new List<(string, string, string, bool)>(); string[] names = { "석판 보관함", "정비 작업대", "보관함", "개인 수련실", "후원 제단", "시설", "뒷시장", "감정사", "숙영지" };
            int tn = s ? Mathf.Min(names.Length, Mathf.Max(1, s.Count)) : names.Length;
            for (int i = 0; i < tn; i++) t.Add(("◆", names[i], i == 1 ? "2" : "", i == 0));
            SetTabs(t);
            SetPanel(s ? s.Sub : "석판 보관함", true, s ? s.Doc() : new List<Blk> { Blk.T("룬 석판을 모아 두는 곳", "Hint") }, true);
            SetButtons(new[] { new BtnData("도감 (K)", null), new BtnData("출발 — 유적 탐사 ▶", null, null, "go") });
            SetHelp("조작: WASD 이동 · 좌클릭 공격 · Space 구르기");
        }
    }
}
