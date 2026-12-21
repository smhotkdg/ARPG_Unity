// 공용 위젯 View — 프리팹 Widgets/ 에 붙는다. 모양은 프리팹이, 값은 Presenter가 정한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>블록 목록(Blk)을 위젯 템플릿으로 그리는 문서. 글줄 모양은 이름별 템플릿(Body·Hint·Section…), 없으면 첫 번째</summary>
    public class DocView : ViewBase
    {
        [Serializable] public class TextStyle { public string Name; public TMP_Text Template; }
        [SerializeField] List<TextStyle> textStyles = new List<TextStyle>();
        [SerializeField, Optional] KvRowView kvTemplate;
        [SerializeField, Optional] ItemRowView rowTemplate;
        [SerializeField, Optional] CardView cardTemplate;
        [SerializeField, Optional] OptionRowView optionTemplate;
        [SerializeField, Optional] BarRowView barTemplate;
        [SerializeField, Optional] CellGridView cellsTemplate;
        [Serializable] public class GridStyle { public string Name; public CellGridView Template; }
        [SerializeField] List<GridStyle> gridStyles = new List<GridStyle>();
        [SerializeField, Optional] TableRowView tableTemplate;
        [SerializeField, Optional] ColsView colsTemplate;
        [SerializeField, Optional] ButtonRowView tabsTemplate;
        [SerializeField, Optional] ButtonRowView buttonsTemplate;
        [SerializeField, Optional] ButtonRowView columnTemplate;

        Dictionary<string, UiPool<TMP_Text>> texts;
        Dictionary<string, UiPool<CellGridView>> grids;
        UiPool<KvRowView> kv; UiPool<ItemRowView> rows; UiPool<CardView> cards; UiPool<OptionRowView> opts; UiPool<BarRowView> bars;
        UiPool<CellGridView> cells; UiPool<TableRowView> tables; UiPool<ColsView> cols; UiPool<ButtonRowView> tabs, btns, column;
        readonly Dictionary<TMP_Text, Blk> textData = new Dictionary<TMP_Text, Blk>();

        void Init()
        {
            if (texts != null) return;
            texts = new Dictionary<string, UiPool<TMP_Text>>();
            foreach (var s in textStyles) if (s.Template && !texts.ContainsKey(s.Name)) texts[s.Name] = new UiPool<TMP_Text>(s.Template);
            grids = new Dictionary<string, UiPool<CellGridView>>();
            foreach (var g in gridStyles) if (g.Template && !grids.ContainsKey(g.Name)) grids[g.Name] = new UiPool<CellGridView>(g.Template);
            UiPool<T> P<T>(T t) where T : Component => t ? new UiPool<T>(t) : null;
            kv = P(kvTemplate); rows = P(rowTemplate); cards = P(cardTemplate); opts = P(optionTemplate); bars = P(barTemplate);
            cells = P(cellsTemplate); tables = P(tableTemplate); cols = P(colsTemplate); tabs = P(tabsTemplate); btns = P(buttonsTemplate); column = P(columnTemplate);
        }
        UiPool<TMP_Text> TextPool(string style)
        {
            if (style != null && texts.TryGetValue(style, out var p)) return p;
            foreach (var kv0 in texts) return kv0.Value;
            return null;
        }
        public void Clear()
        {
            Init();
            foreach (var p in texts.Values) p.ReleaseAll();
            foreach (var p in grids.Values) p.ReleaseAll();
            kv?.ReleaseAll(); rows?.ReleaseAll(); cards?.ReleaseAll(); opts?.ReleaseAll(); bars?.ReleaseAll(); cells?.ReleaseAll(); tables?.ReleaseAll(); cols?.ReleaseAll(); tabs?.ReleaseAll(); btns?.ReleaseAll(); column?.ReleaseAll();
            textData.Clear(); made.Clear();
        }
        public void Set(IReadOnlyList<Blk> blocks)
        {
            Clear();
            if (blocks == null) return;
            foreach (var b in blocks) Add(b);
        }
        readonly List<(string style, RectTransform rt)> made = new List<(string, RectTransform)>();
        /// <summary>u0.19.2 마지막 Set으로 만든 글줄 (모양 이름, 위치) — 툴팁 머리띠·구분선 자리 찾기</summary>
        public IReadOnlyList<(string style, RectTransform rt)> Made => made;
        void Add(Blk b)
        {
            var c = Make(b);
            if (!c) return;
            made.Add((b.Style, (RectTransform)c.transform));
            var tt = c.GetComponent<TutorialTarget>();
            if (tt) tt.Key = b.Target;
        }
        Component Make(Blk b)
        {
            switch (b.Kind)
            {
                case "kv": if (kv == null) return null; { var x = kv.Get(); x.Set(b.Text, b.Text2, b.Style); return x; }
                case "row": if (rows == null) return null; { var x = rows.Get(); x.Set(b.Text, b.Chips, b.Buttons); return x; }
                case "card": if (cards == null) return null; { var x = cards.Get(); x.Set(b); return x; }
                case "opts": if (opts == null) return null; { var x = opts.Get(); x.Set(b.Text, b.Buttons); return x; }
                case "bar": if (bars == null) return null; { var x = bars.Get(); x.Set(b.Text, b.Value, b.Text2); return x; }
                case "cells": { var gp = b.Style != null && grids.TryGetValue(b.Style, out var g0) ? g0 : cells; if (gp == null) return null; var x = gp.Get(); x.Set(b.Cells); return x; }
                case "table": if (tables == null) return null; { var x = tables.Get(); x.Set(b.Cols, b.Style); return x; }
                case "cols": if (cols == null) return null; { var x = cols.Get(); x.Set(b.Children); return x; }
                case "tabs": if (tabs == null) return null; { var x = tabs.Get(); x.Set(b.Buttons); return x; }
                case "buttons": { var bp = b.Style == "Column" && column != null ? column : btns; if (bp == null) return null; var x = bp.Get(); x.Set(b.Buttons); return x; }
                default:
                    var p = TextPool(b.Style); if (p == null) { Has(null, "textStyles"); return null; }
                    var t = p.Get(); UiText.Set(t, b.Text);
                    if (b.Click != null || b.Hover != null || b.Tip != null)
                    {
                        var ptr = t.GetComponent<UiPointer>();
                        if (ptr) { ptr.ClearHandlers(); ptr.Tip = b.Tip; var bb = b; ptr.Click += e => { if (e.Button == 0) bb.Click?.Invoke(); }; ptr.Enter += q => bb.Hover?.Invoke(q); ptr.Exit += () => bb.Leave?.Invoke(); }
                    }
                    else { var ptr = t.GetComponent<UiPointer>(); if (ptr) { ptr.ClearHandlers(); ptr.Tip = null; } }
                    return t;
            }
        }
        public override void PreviewSample()
        {
            var d = new Doc();
            d.T("은행 골드 <b>12,500</b> · 심연 파편 <b><color=#c8a0ff>8</color></b>", "Gold");
            d.T("평판 <b>2</b>단계 — 평판이 오르면 재고 품질 상승", "Sub");
            d.T("재고 <color=#9a917e><size=11>(탈출할 때마다 갱신)</size></color>", "Section");
            d.Kv("최고 도달 층", "<b>지하 4층</b>");
            Set(d);
        }
    }
}
