// Presenter → View로 넘기는 순수 데이터. 시설 탭·설정·도감·결과처럼 내용이 그때그때 다른 화면은 "블록 목록"(Blk)으로 만들고
// DocView가 위젯 템플릿(글줄·키값 줄·아이템 줄·카드·선택 줄·막대·칸 격자·표 줄)으로 그린다. 모양은 템플릿 프리팹이 정한다.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime.UI
{
    public class BtnData
    {
        public string Label;
        /// <summary>null이면 누를 수 있음. 글자가 있으면 끄고 그 이유를 툴팁으로</summary>
        public string Disabled;
        public bool On;
        /// <summary>"" · "go"(주요) · "danger"(위험)</summary>
        public string Variant = "";
        public string Tip;
        public Action OnClick;
        public BtnData() { }
        public BtnData(string label, Action click, string disabled = null, string variant = "") { Label = label; OnClick = click; Disabled = disabled; Variant = variant; }
    }
    /// <summary>작은 아이템 칩 (아이콘 + 이름) — 올리면 툴팁</summary>
    public class ChipData
    {
        public Texture Icon; public string Text;
        public Action<Vector2> Hover; public Action Leave; public Action Click;
    }
    /// <summary>격자 칸 (석판 칸·전시 칸·도박 선택지·커서 범례 등)</summary>
    public class CellData
    {
        public string Glyph, Name, Count;
        public Texture Icon;
        /// <summary>Normal · Empty · Full · On</summary>
        public string State = "Normal";
        public BtnData Button;
        public Action Click; public Action<Vector2> Hover; public Action Leave;
        public string Tip;
    }

    public class Blk
    {
        /// <summary>text · kv · row · card · opts · bar · cells · table · cols · tabs · buttons</summary>
        public string Kind = "text";
        /// <summary>글줄 모양 이름(Body·Hint·Section·Sub·Title·Gold·Note·Warn·Big·Desc…) 또는 카드·칸·표 줄 상태</summary>
        public string Style;
        public string Text, Text2;
        public float Value;
        public List<Blk> Children;
        public List<ChipData> Chips;
        public List<BtnData> Buttons;
        public List<CellData> Cells;
        public List<string> Cols;
        public Action Click; public Action<Vector2> Hover; public Action Leave;
        public string Tip;
        /// <summary>튜토리얼 대상 선택자 (tutorials.json target)</summary>
        public string Target;

        public static Blk T(string text, string style = "Body") => new Blk { Kind = "text", Text = text, Style = style };
        public static Blk Kv(string k, string v, string style = null) => new Blk { Kind = "kv", Text = k, Text2 = v, Style = style };
        public static Blk Row(List<ChipData> chips, params BtnData[] btns) => new Blk { Kind = "row", Chips = chips ?? new List<ChipData>(), Buttons = new List<BtnData>(btns) };
        public static Blk Btns(params BtnData[] btns) => new Blk { Kind = "buttons", Buttons = new List<BtnData>(btns) };
        public static Blk Card(string state, params Blk[] body) => new Blk { Kind = "card", Style = state, Children = new List<Blk>(body) };
        public static Blk Opts(string label, List<BtnData> opts) => new Blk { Kind = "opts", Text = label, Buttons = opts };
        public static Blk Bar(string label, float v, string right = "") => new Blk { Kind = "bar", Text = label, Value = v, Text2 = right };
        public static Blk Grid(List<CellData> cells, string style = null) => new Blk { Kind = "cells", Cells = cells, Style = style };
        public static Blk Table(string style, params string[] cols) => new Blk { Kind = "table", Style = style, Cols = new List<string>(cols) };
        public static Blk Columns(params Blk[] cards) => new Blk { Kind = "cols", Children = new List<Blk>(cards) };
        public static Blk Tabs(List<BtnData> tabs) => new Blk { Kind = "tabs", Buttons = tabs };
    }

    /// <summary>블록 목록 만들기 도우미</summary>
    public class Doc : List<Blk>
    {
        public Blk T(string text, string style = "Body") { var b = Blk.T(text, style); Add(b); return b; }
        public Blk Kv(string k, string v, string style = null) { var b = Blk.Kv(k, v, style); Add(b); return b; }
        public Blk Row(List<ChipData> chips, params BtnData[] btns) { var b = Blk.Row(chips, btns); Add(b); return b; }
        public Blk Btns(params BtnData[] btns) { var b = Blk.Btns(btns); Add(b); return b; }
        public Blk Opts(string label, List<BtnData> opts) { var b = Blk.Opts(label, opts); Add(b); return b; }
        public Blk Bar(string label, float v, string right = "") { var b = Blk.Bar(label, v, right); Add(b); return b; }
        public Blk Grid(List<CellData> cells, string style = null) { var b = Blk.Grid(cells, style); Add(b); return b; }
        public Blk Table(string style, params string[] cols) { var b = Blk.Table(style, cols); Add(b); return b; }
        public Blk Tabs(List<BtnData> tabs) { var b = Blk.Tabs(tabs); Add(b); return b; }
        public Doc Card(string state = "Normal") { var d = new Doc(); Add(new Blk { Kind = "card", Style = state, Children = d }); return d; }
        public Blk Columns(params Blk[] cards) { var b = Blk.Columns(cards); Add(b); return b; }
    }
}
