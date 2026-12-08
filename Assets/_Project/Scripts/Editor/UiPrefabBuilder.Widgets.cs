// UI 프리팹 생성기 — 공용 위젯 (Widgets/). 값은 옛 USS(웹 px) × K.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    public static partial class UiPrefabBuilder
    {
        struct TS
        {
            public string N; public float Px; public Color C; public FontStyles F; public TextAlignmentOptions Al; public float Mt, Ml, Alpha;
            public TS(string n, float px, Color c, FontStyles f = FontStyles.Normal, TextAlignmentOptions al = TextAlignmentOptions.TopLeft, float mt = 0, float ml = 0, float alpha = 1)
            { N = n; Px = px; C = c; F = f; Al = al; Mt = mt; Ml = ml; Alpha = alpha; }
        }
        static TS[] DOC_STYLES => new[]
        {
            new TS("Body", 14, TEXT), new TS("Hint", 12, MUTED), new TS("Section", 14, GOLD, mt: 8), new TS("Sub", 12, SUBT), new TS("Title", 15, YEL, FontStyles.Bold),
            new TS("Gold", 14, TEXT), new TS("Note", 12, SUBT, mt: 4), new TS("Warn", 13, H("#ffb070")), new TS("Desc", 13, TEXT), new TS("Item", 12, TEXT),
            new TS("Plain", 14, TEXT), new TS("Mods", 12, YEL), new TS("Link", 12, SUBT), new TS("Log", 12, H("#ffd84a")), new TS("Mod", 11, H("#8fb4ff")),
        };
        static readonly TextAlignmentOptions CEN = TextAlignmentOptions.Top;
        static TS[] TIP_STYLES => new[]
        {
            new TS("Base", 12, TEXT), new TS("Name", 15, TEXT, FontStyles.Bold, CEN), new TS("Sub", 12, MUTED, al: CEN), new TS("Main", 12, YEL),
            new TS("MainDesc", 11, SUBT, ml: 10), new TS("ProcDesc", 11, SUBT, ml: 10), new TS("Quality", 12, SUBT), new TS("Dim", 12, H("#7a7268")),
            new TS("Mod", 12, H("#8fb4ff")), new TS("Unique", 12, H("#ff9a2a")), new TS("Rune", 12, H("#ff8c1a")), new TS("Rw", 12, GOLD), new TS("RwMax", 12, H("#fff0a0")),
            new TS("ModOff", 12, H("#8fb4ff"), alpha: 0.6f), new TS("Unid", 12, H("#ffcf6a")), new TS("Corrupt", 12, H("#ff5a5a")), new TS("Supply", 12, SUBT),
            new TS("Flavor", 12, H("#c8a868"), FontStyles.Italic, mt: 4), new TS("Sec", 12, GOLD, mt: 4), new TS("RwName", 12, GOLD, al: CEN), new TS("Perfect", 12, H("#fff0a0"), al: CEN),
            new TS("Res", 12, H("#c080ff")), new TS("ResOn", 12, H("#e0c0ff"), FontStyles.Bold), new TS("Links", 11, MUTED, mt: 4), new TS("CmpTitle", 12, GOLD, mt: 6),
            new TS("Cmp", 12, TEXT), new TS("Swap", 12, TEXT), new TS("Hint", 11, MUTED, mt: 6), new TS("Plain", 13, TEXT), new TS("Fam", 12, SUBT),
        };

        static void BuildWidgets()
        {
            Button(); Toggle(); Bar(); Label(); Chip(); ListRow(); ItemRow(); OptionRow(); BarRow(); TableRow(); ButtonRow(); Cell(); CellGrid();
            DocBasic(); Card(); Cols(); Doc(); DocTooltip();
            SocketHole(); ItemCell(); ItemGrid(); EquipSlot(); EquipBox(); NearbyRow(); MenuRow(); ChoiceCard(); MapIcons(); FacilityTab(); IdCard();
            Slot(); Orb(); Panel();
        }

        // ---------- 버튼 ----------
        static void Button()
        {
            var r = New("Button");
            var box = Box(r, H("#2a2018"), H("#6a5636"), 1, 0, true);
            var cg = Group(r);
            Hz(r, 0, Pad(6, 14), TextAnchor.MiddleCenter);
            var on = Ov(r, "On", H("#4a3410"), GOLD, 1);
            var hov = Ov(r, "Hover", H("#3a2c1e"), GOLD, 1);
            var lab = T(r, "Label", 14, H("#f0dca0"), TextAlignmentOptions.Center, wrap: false);
            var b = r.AddComponent<UnityEngine.UI.Button>(); b.transition = Selectable.Transition.None; b.targetGraphic = box; b.navigation = new Navigation { mode = Navigation.Mode.None };
            var hv = r.AddComponent<UiHoverLook>(); hv.Hover = hov; hv.Selectable = b; hv.Group = cg;
            var ptr = r.AddComponent<UiPointer>();
            var st = States(r, "Off", ("On", O(on)), ("Off", NONE));
            var v = r.AddComponent<ButtonView>();
            Bind(v, ("button", b), ("label", lab), ("state", st), ("pointer", ptr));
            SaveW(r, "Button");
            Variant("Button", "Button_Primary", g => { var x = g.GetComponent<UiBox>(); x.color = H("#4a3410"); x.BorderColor = GOLD; Tx(g, "Label").color = H("#ffe8a0"); });
            Variant("Button", "Button_Danger", g => { var x = g.GetComponent<UiBox>(); x.color = H("#4a1610"); x.BorderColor = H("#c05040"); Tx(g, "Label").color = H("#ffc0b0"); });
            Variant("Button", "Button_Small", g => { g.GetComponent<HorizontalLayoutGroup>().padding = Pad(4, 10); Tx(g, "Label").fontSize = P(12); });
            Variant("Button", "IconButton", g => { g.GetComponent<HorizontalLayoutGroup>().padding = Pad(2, 8); var t = Tx(g, "Label"); t.text = "✕"; LE(g, 24, 22); });
        }
        static void Small(GameObject btn) { btn.GetComponent<HorizontalLayoutGroup>().padding = Pad(4, 10); Tx(btn, "Label").fontSize = P(12); }

        static void Toggle()
        {
            var r = New("Toggle"); Hz(r, 6, null, TextAnchor.MiddleLeft);
            var bx = New("Box", r); LE(bx, 16, 16); var bxb = Box(bx, H("#2a2018"), H("#6a5636"), 1, 0, true);
            var ck = New("Check", bx); Stretch(ck, 3, 3, 3, 3); var ckb = Box(ck, GOLD);
            var lab = T(r, "Label", 12, SUBT, TextAlignmentOptions.MidlineLeft, wrap: false, ray: true);
            var tg = r.AddComponent<UnityEngine.UI.Toggle>(); tg.transition = Selectable.Transition.None; tg.targetGraphic = bxb; tg.graphic = ckb; tg.isOn = false;
            tg.navigation = new Navigation { mode = Navigation.Mode.None };
            var v = r.AddComponent<ToggleView>(); Bind(v, ("toggle", tg), ("label", lab));
            SaveW(r, "Toggle");
        }

        static void Bar()
        {
            var r = New("Bar"); Box(r, H("#15110d"), H("#4a3d2a"), 1); LE(r, h: 10);
            var f = New("Fill", r); Stretch(f); R(f).offsetMin = new Vector2(Bw(1), Bw(1)); R(f).offsetMax = new Vector2(-Bw(1), -Bw(1));
            var fi = Img(f, "white", H("#c8a440")); fi.type = Image.Type.Filled; fi.fillMethod = Image.FillMethod.Horizontal; fi.fillOrigin = (int)Image.OriginHorizontal.Left; fi.fillAmount = 0.5f;
            var t = T(r, "Value", 9, TEXT, TextAlignmentOptions.Center, wrap: false, sh: true); Stretch(t.gameObject, 0, -6, 0, -6);
            var v = r.AddComponent<BarView>(); Bind(v, ("fill", fi), ("text", t));
            SaveW(r, "Bar");
        }

        static void Label()
        {
            var r = New("Label"); Group(r, 1, false); Hz(r, 0, null, TextAnchor.MiddleCenter);
            var t = T(r, "Value", 14, TEXT, TextAlignmentOptions.Center, wrap: false);
            var v = r.AddComponent<LabelView>(); Bind(v, ("text", t), ("group", r.GetComponent<CanvasGroup>()));
            SaveW(r, "Label");
            Variant("Label", "Badge", g =>
            {
                Box(g, H("#c03020"), default, 0, 6); g.GetComponent<HorizontalLayoutGroup>().padding = Pad(0, 4);
                var x = Tx(g, "Value"); x.fontSize = P(10); x.color = WHITE;
            });
        }

        static void Chip()
        {
            var r = New("Chip"); Box(r, CLEAR, default, 0, 0, true); Hz(r, 4, Pad(1, 4), TextAnchor.MiddleLeft);
            var hov = Ov(r, "Hover", A(212, 175, 55, 0.12f));
            var ic = New("Icon", r); LE(ic, 20, 20); var ri = ic.AddComponent<RawImage>(); ri.raycastTarget = false;
            var t = T(r, "Value", 12, TEXT, TextAlignmentOptions.MidlineLeft, wrap: false);
            var hv = r.AddComponent<UiHoverLook>(); hv.Hover = hov;
            var ptr = r.AddComponent<UiPointer>();
            var v = r.AddComponent<ChipView>(); Bind(v, ("icon", ri), ("text", t), ("pointer", ptr));
            SaveW(r, "Chip");
        }

        static void ListRow()
        {
            var r = New("ListRow"); Edges(r, CLEAR, A(90, 74, 50, 0.5f), 0, 0, 1, 0); Hz(r, 8, Pad(3, 0), TextAnchor.MiddleLeft);
            var k = T(r, "Key", 14, MUTED, TextAlignmentOptions.MidlineLeft); Flex(k);
            var val = T(r, "Value", 14, TEXT, TextAlignmentOptions.MidlineRight, wrap: false);
            var looks = new Dictionary<string, (Color k, Color v)>
            {
                ["Normal"] = (MUTED, TEXT), ["Kbd"] = (TEXT, H("#f0dca0")), ["Locked"] = (H("#6a6050"), H("#6a6050")),
                ["Jp"] = (H("#ffd84a"), H("#ffd84a")), ["Bad"] = (H("#ff7060"), H("#ff7060")), ["Odds"] = (MUTED, TEXT),
            };
            var st = looks.Select(kv => (kv.Key, O(Look(r, kv.Key + "K", new Graphic[] { k }, kv.Value.k), Look(r, kv.Key + "V", new Graphic[] { val }, kv.Value.v)))).ToArray();
            var sw = States(r, "Normal", st);
            var v = r.AddComponent<KvRowView>(); Bind(v, ("key", k), ("value", val), ("state", sw));
            SaveW(r, "ListRow");
        }

        static void Templates(GameObject parent, out ButtonView n, out ButtonView p, out ButtonView d, bool small)
        {
            var a = I(small ? "Button_Small" : "Button", parent, "Button");
            var b = I("Button_Primary", parent, "ButtonPrimary"); var c = I("Button_Danger", parent, "ButtonDanger");
            if (small) { Small(b); Small(c); }
            foreach (var x in new[] { a, b, c }) x.SetActive(false);
            n = a.GetComponent<ButtonView>(); p = b.GetComponent<ButtonView>(); d = c.GetComponent<ButtonView>();
        }

        static void ItemRow()
        {
            var r = New("ItemRow"); Hz(r, 6, Pad(2, 0), TextAnchor.MiddleLeft);
            var note = T(r, "Note", 12, SUBT, TextAlignmentOptions.MidlineLeft); Flex(note);
            var chip = I("Chip", r, "Chip"); chip.SetActive(false);
            Templates(r, out var n, out var p, out var d, true);
            var v = r.AddComponent<ItemRowView>();
            Bind(v, ("note", note), ("chipTemplate", chip.GetComponent<ChipView>()), ("buttonTemplate", n), ("primaryTemplate", p), ("dangerTemplate", d));
            SaveW(r, "ItemRow");
        }

        static void OptionRow()
        {
            var r = New("OptionRow"); Hz(r, 6, Pad(3, 0), TextAnchor.MiddleLeft);
            var lab = T(r, "Label", 14, SUBT, TextAlignmentOptions.MidlineLeft); LE(lab.gameObject, 260);
            var opts = New("Options", r); Hz(opts, 4, null, TextAnchor.MiddleLeft); LE(opts, fw: 1);
            var b = I("Button_Small", opts, "Option"); b.SetActive(false);
            var v = r.AddComponent<OptionRowView>(); Bind(v, ("label", lab), ("buttonTemplate", b.GetComponent<ButtonView>()));
            SaveW(r, "OptionRow");
        }

        static void BarRow()
        {
            var r = New("BarRow"); V(r, 2, Pad(4, 0, 0, 0));
            var lab = T(r, "Label", 12, SUBT);
            var row = New("Row", r); Hz(row, 6, null, TextAnchor.MiddleLeft);
            var bar = I("Bar", row, "Bar"); LE(bar, h: 6, fw: 1); var bb = bar.GetComponent<UiBox>(); bb.color = A(0, 0, 0, 0.5f); bb.BorderColor = CLEAR;
            F(bar, "Fill").GetComponent<Image>().color = GOLD; F(bar, "Value").gameObject.SetActive(false);
            var right = T(row, "Right", 12, SUBT, TextAlignmentOptions.MidlineRight, wrap: false);
            var v = r.AddComponent<BarRowView>(); Bind(v, ("label", lab), ("bar", bar.GetComponent<BarView>()), ("right", right));
            SaveW(r, "BarRow");
        }

        static void TableRow()
        {
            var r = New("TableRow"); Hz(r, 4, Pad(2, 4), TextAnchor.MiddleLeft);
            var eq = Ov(r, "Eq", A(143, 216, 255, 0.06f));
            var cells = new List<TMP_Text>();
            for (int i = 0; i < 5; i++) { var c = T(r, "Cell" + i, 12, TEXT, i == 0 ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline, wrap: false); LE(c.gameObject, i == 0 ? 160 : 110); cells.Add(c); }
            var g = cells.Cast<Graphic>().ToArray();
            var sw = States(r, "Normal", ("Normal", O(Look(r, "Normal", g, TEXT))), ("Head", O(Look(r, "Head", g, MUTED))), ("Eq", O(Look(r, "Eq", g, TEXT), eq)));
            var v = r.AddComponent<TableRowView>(); Bind(v, ("cells", cells.Cast<Object>().ToArray()), ("state", sw));
            SaveW(r, "TableRow");
        }

        static void ButtonRow()
        {
            var r = New("ButtonRow"); Hz(r, 8, null, TextAnchor.MiddleCenter);
            Templates(r, out var n, out var p, out var d, false);
            var v = r.AddComponent<ButtonRowView>(); Bind(v, ("buttonTemplate", n), ("primaryTemplate", p), ("dangerTemplate", d));
            SaveW(r, "ButtonRow");
            var c = New("ButtonColumn"); V(c, 8, null, TextAnchor.UpperCenter, false);
            Templates(c, out n, out p, out d, false);
            foreach (var x in new Component[] { n, p, d }) LE(x.gameObject, 320);
            v = c.AddComponent<ButtonRowView>(); Bind(v, ("buttonTemplate", n), ("primaryTemplate", p), ("dangerTemplate", d));
            SaveW(c, "ButtonColumn");
            var t = New("TabRow"); Hz(t, 4, Pad(4, 0), TextAnchor.MiddleLeft);
            Templates(t, out n, out p, out d, true);
            v = t.AddComponent<ButtonRowView>(); Bind(v, ("buttonTemplate", n), ("primaryTemplate", p), ("dangerTemplate", d));
            SaveW(t, "TabRow");
        }

        static void Cell()
        {
            var r = New("Cell"); var box = Box(r, A(30, 24, 20, 0.92f), PB, 1, 0, true); var cg = Group(r);
            V(r, 1, Pad(4, 4), TextAnchor.UpperCenter);
            var full = Ov(r, "Full", CLEAR, H("#ff9a3a"), 1); var on = Ov(r, "On", A(74, 52, 16, 0.8f), GOLD, 1);
            var gr = Ov(r, "Greater", CLEAR, H("#ff9a3a"), 1); var mid = Ov(r, "Middle", CLEAR, H("#8fb4ff"), 1);
            var hov = Ov(r, "Hover", CLEAR, H("#ff9a3a"), 1);
            var icon = New("Icon", r); LE(icon, 48, 48); var ri = icon.AddComponent<RawImage>(); ri.raycastTarget = false;
            var glyph = T(r, "Glyph", 22, H("#ff9a3a"), TextAlignmentOptions.Center, wrap: false);
            var title = T(r, "Title", 11, TEXT, TextAlignmentOptions.Center);
            var count = T(r, "Count", 11, MUTED, TextAlignmentOptions.Center, wrap: false);
            var btn = I("Button_Small", r, "Button"); Tx(btn, "Label").fontSize = P(10); btn.GetComponent<HorizontalLayoutGroup>().padding = Pad(1, 4);
            var hv = r.AddComponent<UiHoverLook>(); hv.Hover = hov;
            var ptr = r.AddComponent<UiPointer>();
            var a1 = Look(r, "A1", null, null, cg, 1); var a4 = Look(r, "A4", null, null, cg, 0.4f);
            var sw = States(r, "Normal", ("Normal", O(a1)), ("Empty", O(a4)), ("Full", O(a1, full)), ("On", O(a1, on)), ("Button", O(a1)),
                ("Greater", O(a1, gr)), ("Middle", O(a1, mid)), ("Lesser", O(a1)));
            var v = r.AddComponent<CellView>();
            Bind(v, ("glyph", glyph), ("title", title), ("count", count), ("icon", ri), ("button", btn.GetComponent<ButtonView>()), ("state", sw), ("pointer", ptr));
            SaveW(r, "Cell");
        }

        static void CellGrid()
        {
            GameObject Make(string name, float w, float h, Action<GameObject> mod)
            {
                var r = New(name); var g = r.AddComponent<GridLayoutGroup>(); g.cellSize = new Vector2(P(w), P(h)); g.spacing = new Vector2(P(6), P(6));
                g.startCorner = GridLayoutGroup.Corner.UpperLeft; g.childAlignment = TextAnchor.UpperLeft; g.constraint = GridLayoutGroup.Constraint.Flexible;
                var c = I("Cell", r, "Cell"); mod?.Invoke(c); c.SetActive(false);
                var v = r.AddComponent<CellGridView>(); Bind(v, ("cellTemplate", c.GetComponent<CellView>()));
                return r;
            }
            SaveW(Make("CellGrid", 92, 104, null), "CellGrid");
            SaveW(Make("CellGrid_Pouch", 80, 64, c => { var b = c.GetComponent<UiBox>(); b.color = A(10, 8, 10, 0.7f); b.BorderColor = H("#4a3d2a"); c.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter; }), "CellGrid_Pouch");
            SaveW(Make("CellGrid_Gallery", 120, 110, c => { c.GetComponent<UiBox>().color = CLEAR; }), "CellGrid_Gallery");
            SaveW(Make("CellGrid_Buttons", 110, 32, c =>
            {
                var b = c.GetComponent<UiBox>(); b.color = CLEAR; b.BorderColor = CLEAR; c.GetComponent<VerticalLayoutGroup>().padding = new RectOffset();
                c.GetComponent<VerticalLayoutGroup>().childForceExpandHeight = true; var bt = F(c, "Button"); Tx(bt.gameObject, "Label").fontSize = P(12);
            }), "CellGrid_Buttons");
        }

        // ---------- 문서 ----------
        static void TextStyles(GameObject r, TS[] styles, bool pointer, List<(string, Object)> list)
        {
            foreach (var s in styles)
            {
                var t = T(r, "Text" + s.N, s.Px, s.C, s.Al, wrap: true, ray: pointer);
                t.fontStyle = s.F; if (s.Alpha < 1) { var c = s.C; c.a = s.Alpha; t.color = c; }
                t.margin = new Vector4(P(s.Ml), P(s.Mt), 0, 0);
                if (pointer) t.gameObject.AddComponent<UiPointer>();
                Target(t.gameObject, "");
                t.gameObject.SetActive(false);
                list.Add((s.N, t));
            }
        }
        static T Tpl<T>(string widget, GameObject parent, string name) where T : Component
        {
            var g = I(widget, parent, name); Target(g, ""); g.SetActive(false); return g.GetComponent<T>();
        }
        static void DocBasic()
        {
            var r = New("Doc_Basic"); V(r, 4);
            var styles = new List<(string, Object)>(); TextStyles(r, DOC_STYLES, true, styles);
            var kv = Tpl<KvRowView>("ListRow", r, "Kv"); var row = Tpl<ItemRowView>("ItemRow", r, "Row"); var opt = Tpl<OptionRowView>("OptionRow", r, "Option");
            var bar = Tpl<BarRowView>("BarRow", r, "Bar"); var cells = Tpl<CellGridView>("CellGrid", r, "Cells");
            var runes = Tpl<CellGridView>("CellGrid", r, "CellsRunes"); var pouch = Tpl<CellGridView>("CellGrid_Pouch", r, "CellsPouch");
            var gal = Tpl<CellGridView>("CellGrid_Gallery", r, "CellsGallery"); var btnGrid = Tpl<CellGridView>("CellGrid_Buttons", r, "CellsButtons");
            var table = Tpl<TableRowView>("TableRow", r, "Table"); var tabs = Tpl<ButtonRowView>("TabRow", r, "Tabs");
            var btns = Tpl<ButtonRowView>("ButtonRow", r, "Buttons"); btns.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            var col = Tpl<ButtonRowView>("ButtonColumn", r, "Column");
            var v = r.AddComponent<DocView>();
            BindList(v, "textStyles", styles);
            BindList(v, "gridStyles", new List<(string, Object)> { ("Runes", runes), ("Pouch", pouch), ("Gallery", gal), ("Buttons", btnGrid) });
            Bind(v, ("kvTemplate", kv), ("rowTemplate", row), ("optionTemplate", opt), ("barTemplate", bar), ("cellsTemplate", cells), ("tableTemplate", table),
                ("tabsTemplate", tabs), ("buttonsTemplate", btns), ("columnTemplate", col));
            SaveW(r, "Doc_Basic");
        }
        static void Card()
        {
            var r = New("Card"); Box(r, A(30, 24, 20, 0.6f), H("#3a3024"), 1, 0, true); V(r, 0, Pad(6, 6));
            var known = Ov(r, "Known", CLEAR, GOLD, 1); var done = Ov(r, "Done", CLEAR, H("#8fd88f"), 1);
            var kept = Ov(r, "Kept", A(20, 40, 20, 0.35f), H("#4a7a4a"), 1); var lost = Ov(r, "Lost", A(60, 16, 10, 0.35f), H("#a04030"), 1);
            var body = I("Doc_Basic", r, "Body");
            var ptr = r.AddComponent<UiPointer>();
            var sw = States(r, "Normal", ("Normal", NONE), ("Known", O(known)), ("Done", O(done)), ("Kept", O(kept)), ("Lost", O(lost)));
            var v = r.AddComponent<CardView>(); Bind(v, ("body", body.GetComponent<DocView>()), ("state", sw), ("pointer", ptr));
            SaveW(r, "Card");
        }
        static void Cols()
        {
            var r = New("Cols"); var h = Hz(r, 8, null, TextAnchor.UpperLeft); h.childForceExpandWidth = true;
            var c = I("Card", r, "Card"); LE(c, fw: 1).preferredWidth = 0; c.SetActive(false);
            var v = r.AddComponent<ColsView>(); Bind(v, ("cardTemplate", c.GetComponent<CardView>()));
            SaveW(r, "Cols");
        }
        static void Doc()
        {
            Variant("Doc_Basic", "Doc", g =>
            {
                var card = Tpl<CardView>("Card", g, "Card"); var cols = Tpl<ColsView>("Cols", g, "Cols");
                Bind(g.GetComponent<DocView>(), ("cardTemplate", card), ("colsTemplate", cols));
            });
        }
        static void DocTooltip()
        {
            var r = New("Doc_Tooltip"); V(r, 1);
            var styles = new List<(string, Object)>(); TextStyles(r, TIP_STYLES, false, styles);
            var v = r.AddComponent<DocView>(); BindList(v, "textStyles", styles);
            SaveW(r, "Doc_Tooltip");
        }

        // ---------- 아이템 ----------
        static void SocketHole()
        {
            var r = New("SocketHole"); At(r, TL, MC, 0, 0, 10, 10);
            var ring = Box(r, A(0, 0, 0, 0.55f), A(220, 210, 180, 0.6f), 1, 999);
            var next = Ov(r, "Next", A(255, 140, 26, 0.35f), H("#ff8c1a"), 1, 999);
            var g = T(r, "Glyph", 7, H("#ffe0a0"), TextAlignmentOptions.Center, wrap: false); Stretch(g.gameObject, -4, -4, -4, -4);
            var sw = States(r, "Empty", ("Empty", NONE), ("Full", NONE), ("Next", O(next)));
            var v = r.AddComponent<SocketHoleView>(); Bind(v, ("ring", ring), ("glyph", g), ("state", sw));
            SaveW(r, "SocketHole");
        }
        static void ItemCell()
        {
            var r = New("ItemCell"); At(r, TL, TL, 0, 0, 34, 34);
            var frame = Box(r, A(255, 255, 255, 0.12f), A(255, 255, 255, 0.55f), 1, 0, true); var cg = Group(r);
            var icon = New("Icon", r); Stretch(icon); var ri = icon.AddComponent<RawImage>(); ri.raycastTarget = false;
            var glyph = T(r, "Glyph", 12, WHITE, TextAlignmentOptions.Center, wrap: false); At(glyph.gameObject, TL, MC, 0, 0, 24, 16); glyph.gameObject.SetActive(false);
            var sock = New("Sockets", r); Stretch(sock); var scg = Group(sock, 1, false);
            var line = New("Line", sock); At(line, TL, new Vector2(0, 0.5f), 0, 0, 10, 2); var li = Img(line, "white", A(212, 175, 55, 0.85f)); line.SetActive(false);
            var hole = I("SocketHole", sock, "Hole"); hole.SetActive(false);
            var lk = T(r, "Lock", 10, WHITE, TextAlignmentOptions.TopRight, wrap: false); At(lk.gameObject, TR, TR, -1, 0, 14, 14); lk.text = "🔒"; lk.gameObject.SetActive(false);
            var sel = Ov(r, "Selected", CLEAR, YEL, 2); var flash = Ov(r, "Flash", A(255, 230, 140, 0.55f));
            var st = Ov(r, "SockTarget", CLEAR, H("#ff8c1a"), 2); var bad = Ov(r, "SockBad", CLEAR, H("#ff4040"), 2);
            var hov = Ov(r, "Hover", CLEAR, WHITE, 1);
            var hv = r.AddComponent<UiHoverLook>(); hv.Hover = hov;
            var ptr = r.AddComponent<UiPointer>();
            var a1 = Look(r, "A1", null, null, cg, 1); var a3 = Look(r, "Drag", null, null, cg, 0.3f);
            var sw = States(r, "Normal", ("Normal", O(a1)), ("Selected", O(a1, sel)), ("Dragging", O(a3)), ("Flash", O(a1, flash)), ("SockTarget", O(a1, st)), ("SockBad", O(a1, bad)));
            var v = r.AddComponent<ItemCellView>();
            Bind(v, ("icon", ri), ("frame", frame), ("glyphTemplate", glyph), ("holeTemplate", hole.GetComponent<SocketHoleView>()), ("lineTemplate", li),
                ("lockBadge", lk.gameObject), ("socketLayer", scg), ("state", sw), ("pointer", ptr));
            SaveW(r, "ItemCell");
        }
        static void ItemGrid()
        {
            var r = New("ItemGrid"); var le = LE(r, 340, 204);
            var area = New("Area", r); At(area, TL, TL, 0, 0, 340, 204); Box(area, A(10, 8, 10, 0.75f), H("#4a3d2a"), 1, 0, true);
            var lines = New("Lines", area); Stretch(lines); var li = Img(lines, "gridcell", WHITE); li.type = Image.Type.Tiled; li.pixelsPerUnitMultiplier = 1;
            var cell = I("ItemCell", area, "Cell"); cell.SetActive(false);
            var hl = New("Highlight", area); At(hl, TL, TL, 0, 0, 34, 34);
            var ok = Ov(hl, "Ok", A(80, 200, 80, 0.3f)); var bad = Ov(hl, "Bad", A(220, 60, 60, 0.3f));
            var sw = States(hl, "Ok", ("Ok", O(ok)), ("Bad", O(bad))); hl.SetActive(false);
            var v = r.AddComponent<ItemGridView>();
            Bind(v, ("area", R(area)), ("cellTemplate", cell.GetComponent<ItemCellView>()), ("layout", le), ("highlight", R(hl)), ("highlightState", sw));
            SaveW(r, "ItemGrid");
        }
        static readonly (string id, string node, int x, int y, int w, int h)[] SLOTS =
        {
            ("helm", "SlotHelm", 114, 0, 2, 2), ("amulet", "SlotAmulet", 194, 17, 1, 1), ("weapon", "SlotWeapon", 6, 82, 2, 3), ("armor", "SlotArmor", 114, 82, 2, 3),
            ("shield", "SlotShield", 222, 82, 2, 3), ("gloves", "SlotGloves", 6, 196, 2, 2), ("belt", "SlotBelt", 114, 196, 2, 1), ("boots", "SlotBoots", 222, 196, 2, 2),
            ("ring1", "SlotRing1", 112, 238, 1, 1), ("ring2", "SlotRing2", 150, 238, 1, 1),
        };
        static void EquipSlot()
        {
            var r = New("EquipSlot"); At(r, TL, TL, 0, 0, 72, 72); Box(r, A(30, 24, 20, 0.9f), PB, 1, 0, true); var cg = Group(r);
            var lab = T(r, "Label", 10, H("#6a6050"), TextAlignmentOptions.Center); Stretch(lab.gameObject);
            var cell = I("ItemCell", r, "Cell"); var rt = R(cell); rt.anchorMin = rt.anchorMax = MC; rt.pivot = MC; rt.anchoredPosition = Vector2.zero; cell.SetActive(false);
            var ptr = r.AddComponent<UiPointer>();
            var a1 = Look(r, "A1", null, null, cg, 1); var a4 = Look(r, "Off", null, null, cg, 0.4f);
            var sw = States(r, "Empty", ("Empty", O(a1)), ("Filled", O(a1)), ("Disabled", O(a4)));
            var v = r.AddComponent<EquipSlotView>(); Bind(v, ("cell", cell.GetComponent<ItemCellView>()), ("label", lab), ("state", sw), ("pointer", ptr));
            SaveW(r, "EquipSlot");
        }
        static void EquipBox()
        {
            var r = New("EquipBox"); LE(r, 300, 280); Box(r, A(0, 0, 0, 0.25f), H("#3a3024"), 1, 0, true); Target(r, ".equip-box");
            var slots = new List<Object>();
            foreach (var s in SLOTS)
            {
                var g = I("EquipSlot", r, s.node); At(g, TL, TL, s.x, s.y, s.w * 34 + 4, s.h * 34 + 4);
                var sv = g.GetComponent<EquipSlotView>(); Bind(sv, ("slot", s.id)); slots.Add(sv);
            }
            var v = r.AddComponent<EquipBoxView>(); Bind(v, ("slots", slots.ToArray()));
            SaveW(r, "EquipBox");
        }
        static void NearbyRow()
        {
            var r = New("NearbyRow"); Edges(r, CLEAR, A(90, 74, 50, 0.35f), 0, 0, 1, 0, true); Hz(r, 4, Pad(2, 4), TextAnchor.MiddleLeft);
            var hov = Ov(r, "Hover", A(212, 175, 55, 0.12f));
            var ic = New("Icon", r); LE(ic, 26, 26); var ri = ic.AddComponent<RawImage>(); ri.raycastTarget = false;
            var g = T(r, "Glyph", 16, TEXT, TextAlignmentOptions.Center, wrap: false); LE(g.gameObject, 26, 26);
            var t = T(r, "Title", 12, TEXT, TextAlignmentOptions.MidlineLeft); Flex(t);
            var sz = T(r, "Size", 10, MUTED, TextAlignmentOptions.MidlineRight, wrap: false);
            var hv = r.AddComponent<UiHoverLook>(); hv.Hover = hov;
            var ptr = r.AddComponent<UiPointer>();
            var v = r.AddComponent<NearbyRowView>(); Bind(v, ("icon", ri), ("glyph", g), ("title", t), ("size", sz), ("pointer", ptr));
            SaveW(r, "NearbyRow");
        }
        static void MenuRow()
        {
            var r = New("MenuItem"); Box(r, CLEAR, default, 0, 0, true); var cg = Group(r); Hz(r, 0, Pad(5, 10), TextAnchor.MiddleLeft);
            var hov = Ov(r, "Hover", A(212, 175, 55, 0.18f));
            var lab = T(r, "Label", 13, TEXT, TextAlignmentOptions.MidlineLeft); Flex(lab);
            var hv = r.AddComponent<UiHoverLook>(); hv.Hover = hov;
            var ptr = r.AddComponent<UiPointer>();
            var g = new Graphic[] { lab };
            var sw = States(r, "Normal", ("Normal", O(Look(r, "Normal", g, TEXT, cg, 1))), ("Danger", O(Look(r, "Danger", g, H("#ff8080"), cg, 1))), ("Off", O(Look(r, "Off", g, TEXT, cg, 0.4f))));
            var v = r.AddComponent<MenuItemView>(); Bind(v, ("label", lab), ("state", sw), ("pointer", ptr));
            SaveW(r, "MenuItem");
        }
        static void ChoiceCard()
        {
            var r = New("ChoiceCard"); Box(r, A(22, 17, 22, 0.96f), PB, 2, 0, true); LE(r, 220, minH: 230); V(r, 2, Pad(12, 12), TextAnchor.UpperCenter, false);
            var ns = Ov(r, "NewSkill", CLEAR, H("#4a6a8a"), 2); var pa = Ov(r, "Passive", CLEAR, H("#4a7a4a"), 2); var va = Ov(r, "Variant", CLEAR, H("#a060d0"), 2);
            var hov = Ov(r, "Hover", CLEAR, GOLD, 2);
            var ib = New("IconBg", r); LE(ib, 56, 56); var ibi = Img(ib, "circle", H("#3a2c1e"));
            var ic = T(ib, "Icon", 30, WHITE, TextAlignmentOptions.Center, wrap: false, sh: true); Stretch(ic.gameObject);
            var cat = T(r, "Cat", 11, MUTED, TextAlignmentOptions.Center);
            var title = T(r, "Title", 17, H("#f0dca0"), TextAlignmentOptions.Center, true);
            var cn = T(r, "CardName", 14, YEL, TextAlignmentOptions.Center);
            var tag = T(r, "Tag", 11, SUBT, TextAlignmentOptions.Center);
            var syn = I("Label", r, "Synergy"); Box(syn, CLEAR, H("#4a7aa8"), 1); syn.GetComponent<HorizontalLayoutGroup>().padding = Pad(1, 4);
            var st = Tx(syn, "Value"); st.fontSize = P(10); st.color = H("#9fd0ff"); st.text = "시너지"; syn.SetActive(false);
            var desc = T(r, "Desc", 12, TEXT, TextAlignmentOptions.Top);
            var cost = T(r, "Cost", 12, MUTED, TextAlignmentOptions.Center);
            var key = T(r, "Key", 12, MUTED, TextAlignmentOptions.Center);
            var hv = r.AddComponent<UiHoverLook>(); hv.Hover = hov;
            var ptr = r.AddComponent<UiPointer>();
            var sw = States(r, "Owned", ("Main", NONE), ("Owned", NONE), ("NewSkill", O(ns)), ("Passive", O(pa)), ("Variant", O(va)), ("Slot", NONE));
            var v = r.AddComponent<ChoiceCardView>();
            Bind(v, ("iconBg", ibi), ("icon", ic), ("cat", cat), ("title", title), ("cardName", cn), ("tagLine", tag), ("desc", desc), ("cost", cost), ("key", key),
                ("synergy", syn), ("kind", sw), ("pointer", ptr));
            SaveW(r, "ChoiceCard");
        }
        static void MapIcons()
        {
            var r = New("MapIcons"); Stretch(r);
            var list = new List<(string, Object)>();
            foreach (var n in new[] { "dot", "square", "diamond", "up", "tri", "ring" })
            {
                var g = New(char.ToUpperInvariant(n[0]) + n.Substring(1), r); At(g, TL, MC, 0, 0, 6, 6); var img = Img(g, n, WHITE); g.SetActive(false); list.Add((n, img));
            }
            var pl = New("Player", r); At(pl, TL, MC, 0, 0, 8, 8); Img(pl, "dot", H("#ffe08a"));
            var ar = New("Arrow", pl); Stretch(ar);
            var tip = New("Tip", ar); At(tip, MR, ML, 0, 0, 6, 5); Img(tip, "arrow", H("#ffe08a"));
            var v = r.AddComponent<MapIconLayer>(); BindList(v, "shapes", list); Bind(v, ("player", R(pl)), ("playerArrow", R(ar)));
            SaveW(r, "MapIcons");
        }
        static void FacilityTab()
        {
            var r = New("FacilityTab"); var box = Box(r, A(30, 24, 20, 0.92f), PB, 1, 0, true); LE(r, fw: 1); V(r, 0, Pad(4, 2), TextAnchor.MiddleCenter);
            var on = Ov(r, "On", A(74, 52, 16, 0.95f), GOLD, 1); var hov = Ov(r, "Hover", CLEAR, GOLD, 1);
            var ic = T(r, "Icon", 20, GOLD, TextAlignmentOptions.Center, wrap: false);
            var lab = T(r, "Label", 10, SUBT, TextAlignmentOptions.Center, wrap: false);
            var badge = I("Badge", r, "Badge"); LE(badge, ignore: true); At(badge, TR, TR, -2, 1, 16, 14); Fit(badge, true, false); badge.SetActive(false);
            var b = r.AddComponent<UnityEngine.UI.Button>(); b.transition = Selectable.Transition.None; b.targetGraphic = box; b.navigation = new Navigation { mode = Navigation.Mode.None };
            var hv = r.AddComponent<UiHoverLook>(); hv.Hover = hov;
            var sw = States(r, "Off", ("On", O(on)), ("Off", NONE));
            var v = r.AddComponent<FacilityTabView>();
            Bind(v, ("button", b), ("icon", ic), ("label", lab), ("badge", badge), ("badgeText", Tx(badge, "Value")), ("state", sw));
            SaveW(r, "FacilityTab");
        }
        static void IdCard()
        {
            var r = New("IdCard"); Box(r, A(22, 17, 22, 0.96f), PB, 2); LE(r, 230, minH: 300); V(r, 0, Pad(8, 8), TextAnchor.UpperCenter); r.GetComponent<VerticalLayoutGroup>().childForceExpandHeight = true;
            var good = Ov(r, "Good", CLEAR, H("#ffe14a"), 2); var great = Ov(r, "Great", CLEAR, H("#ff9a2a"), 3);
            var back = New("Back", r); V(back, 4, null, TextAnchor.MiddleCenter); LE(back, fh: 1);
            T(back, "Mark", 64, GOLD, TextAlignmentOptions.Center, wrap: false).text = "?";
            var bn = T(back, "BackName", 12, SUBT, TextAlignmentOptions.Center);
            var front = New("Front", r); V(front, 4, null, TextAnchor.UpperCenter, false);
            var fi = I("ItemCell", front, "Icon"); LE(fi, 51, 51);
            var doc = I("Doc_Tooltip", front, "Lines"); LE(doc, 212);
            foreach (var t in doc.GetComponentsInChildren<TextMeshProUGUI>(true)) t.fontSize = Mathf.Min(t.fontSize, P(11));
            var face = States(r, "Back", ("Back", O(back)), ("Front", O(front)));
            var q = r.AddComponent<UiStateSwitch>(); q.States = new[] { new UiStateSwitch.State { Name = "Normal" }, new UiStateSwitch.State { Name = "Good", On = O(good) }, new UiStateSwitch.State { Name = "Great", On = O(great) } };
            var v = r.AddComponent<IdCardView>();
            Bind(v, ("face", face), ("quality", q), ("backName", bn), ("front", doc.GetComponent<DocView>()), ("frontIcon", fi.GetComponent<ItemCellView>()));
            SaveW(r, "IdCard");
        }

        // ---------- HUD 조각 ----------
        static void Slot()
        {
            var r = New("Slot"); LE(r, 60, 60); var bg = Img(r, "white", H("#1a1418"), true); var cg = Group(r);
            var cd = New("Cooldown", r); Stretch(cd); var cdi = Img(cd, "white", A(0, 0, 0, 0.6f)); cdi.type = Image.Type.Filled; cdi.fillMethod = Image.FillMethod.Radial360;
            cdi.fillOrigin = (int)Image.Origin360.Top; cdi.fillClockwise = true; cdi.fillAmount = 0;
            var frame = New("Frame", r); Stretch(frame); Box(frame, CLEAR, H("#6a5636"), 2);
            var ready = Ov(r, "Ready", CLEAR, YEL, 2); var cast = Ov(r, "Cast", CLEAR, WHITE, 2); var fail = Ov(r, "Fail", CLEAR, H("#ff5040"), 2); var act = Ov(r, "Active", CLEAR, H("#ffd25a"), 2);
            var glyph = T(r, "Glyph", 26, WHITE, TextAlignmentOptions.Top, wrap: false, sh: true); TopBand(glyph.gameObject, 0, 0, 4, 34);
            var title = T(r, "Title", 10, TEXT, TextAlignmentOptions.Bottom, wrap: false, sh: true); var trt = R(title); trt.anchorMin = new Vector2(0, 0); trt.anchorMax = new Vector2(1, 0); trt.pivot = BC; trt.offsetMin = new Vector2(0, P(1)); trt.offsetMax = new Vector2(0, P(15)); title.overflowMode = TextOverflowModes.Ellipsis;
            var key = T(r, "Key", 11, H("#f0d890"), TextAlignmentOptions.TopLeft, true, false, true); At(key.gameObject, TL, TL, 3, 0, 24, 16);
            var rank = T(r, "Rank", 10, H("#9fe39f"), TextAlignmentOptions.TopRight, wrap: false, sh: true); At(rank.gameObject, TR, TR, -3, 0, 24, 14);
            var ch = T(r, "Charges", 11, YEL, TextAlignmentOptions.BottomRight, true, false, true); At(ch.gameObject, BR, BR, -3, -12, 24, 14);
            var lk = T(r, "Lock", 16, WHITE, TextAlignmentOptions.Center, wrap: false); TopBand(lk.gameObject, 0, 0, 18, 20); lk.text = "🔒"; lk.gameObject.SetActive(false);
            var rb = I("Bar", r, "ResBar"); var rbt = R(rb); rbt.anchorMin = new Vector2(0, 0); rbt.anchorMax = new Vector2(1, 0); rbt.pivot = BC; rbt.offsetMin = new Vector2(P(3), P(14)); rbt.offsetMax = new Vector2(-P(3), P(18));
            var rbb = rb.GetComponent<UiBox>(); rbb.color = A(0, 0, 0, 0.6f); rbb.BorderColor = CLEAR; var rfill = F(rb, "Fill").GetComponent<Image>(); rfill.color = H("#ffd080");
            F(rb, "Value").gameObject.SetActive(false); LE(rb, ignore: true); rb.SetActive(false);
            var rt = T(r, "ResText", 9, H("#ffe0a0"), TextAlignmentOptions.Center, wrap: false, sh: true); TopBand(rt.gameObject, 0, 0, 30, 12);
            var ptr = r.AddComponent<UiPointer>();
            var a1 = Look(r, "A1", null, null, cg, 1); var a55 = Look(r, "A55", null, null, cg, 0.55f); var a45 = Look(r, "A45", null, null, cg, 0.45f);
            var avail = States(r, "Normal", ("Normal", O(a1)), ("NoMana", O(a55)), ("Locked", O(a45)), ("Active", O(a1, act)), ("Empty", O(a45)));
            var pulse = States(r, "None", ("None", NONE), ("Ready", O(ready)), ("Cast", O(cast)), ("Fail", O(fail)));
            var fg = new Graphic[] { rfill };
            var res = States(r, "None", ("None", NONE), ("Oil", O(Look(r, "Oil", fg, H("#ffd080")))), ("Mana", O(Look(r, "Mana", fg, H("#6aa0ff")))), ("Charge", O(Look(r, "Charge", fg, H("#ff8a30")))));
            var v = r.AddComponent<SkillSlotView>();
            Bind(v, ("background", bg), ("glyph", glyph), ("title", title), ("key", key), ("rank", rank), ("charges", ch), ("resText", rt), ("cooldown", cdi),
                ("resBar", rb.GetComponent<BarView>()), ("lockIcon", lk.gameObject), ("avail", avail), ("pulse", pulse), ("resKind", res), ("pointer", ptr));
            SaveW(r, "Slot");
            Variant("Slot", "Slot_Small", g =>
            {
                LE(g, 44, 60); g.GetComponent<Image>().color = H("#2e3c52");
                var k = Tx(g, "Key"); var kr = R(k); kr.anchorMin = new Vector2(0, 0); kr.anchorMax = new Vector2(1, 0); kr.pivot = BC; kr.offsetMin = new Vector2(0, P(2)); kr.offsetMax = new Vector2(0, P(14));
                k.alignment = TextAlignmentOptions.Bottom; k.fontSize = P(9); k.color = TEXT; k.fontStyle = FontStyles.Normal;
                Tx(g, "Title").gameObject.SetActive(false);
            });
        }
        static void Orb()
        {
            var r = New("Orb"); LE(r, 112, 112); Box(r, H("#120c0c"), H("#4a3d2a"), 3, 999);
            var f = New("Fill", r); Stretch(f, 3, 3, 3, 3); var fi = Img(f, "circle", H("#b01818")); fi.type = Image.Type.Filled; fi.fillMethod = Image.FillMethod.Vertical; fi.fillOrigin = (int)Image.OriginVertical.Bottom; fi.fillAmount = 0.7f;
            var sh = New("Shine", r); var srt = R(sh); srt.anchorMin = new Vector2(0.22f, 0.64f); srt.anchorMax = new Vector2(0.62f, 0.9f); srt.offsetMin = srt.offsetMax = Vector2.zero; Box(sh, A(255, 255, 255, 0.14f), default, 0, 999);
            var t = T(r, "Value", 13, TEXT, TextAlignmentOptions.Center, true, false, true); Stretch(t.gameObject);
            var v = r.AddComponent<BarView>(); Bind(v, ("fill", fi), ("text", t));
            SaveW(r, "Orb");
        }

        // ---------- 패널 (문서형 화면 바탕) ----------
        static void Panel()
        {
            var r = New("Panel"); Stretch(r);
            var fr = New("Frame", r); Abs(fr, null, null, null, null, 1000, 620); Box(fr, PANEL, PB, 2, 0, true); V(fr, 6, Pad(12, 14));
            var head = New("Header", fr); Hz(head, 8, null, TextAnchor.MiddleLeft); LE(head, minH: 28);
            var title = T(head, "Title", 18, GOLD, TextAlignmentOptions.MidlineLeft, ls: 2); Flex(title);
            var help = I("IconButton", head, "Help"); Tx(help, "Label").text = "?"; var hb = help.GetComponent<UiBox>(); hb.BorderColor = GOLD; hb.Radius = P(9); hb.color = CLEAR; Tx(help, "Label").color = GOLD; LE(help, 20, 20); help.SetActive(false);
            var close = I("IconButton", head, "Close");
            var sub = T(fr, "Subtitle", 13, SUBT); sub.gameObject.SetActive(false);
            var body = New("Body", fr); LE(body, fh: 1); var sr = body.AddComponent<ScrollRect>();
            var lim = body.AddComponent<UiSizeLimit>();
            var vp = New("Viewport", body); Stretch(vp); vp.AddComponent<RectMask2D>(); Box(vp, CLEAR, default, 0, 0, true);
            var doc = I("Doc", vp, "Content"); var crt = R(doc); crt.anchorMin = new Vector2(0, 1); crt.anchorMax = new Vector2(1, 1); crt.pivot = new Vector2(0.5f, 1); crt.offsetMin = crt.offsetMax = Vector2.zero;
            crt.offsetMax = new Vector2(-P(8), 0); Fit(doc, false, true);
            var sb = Scrollbar(body);
            sr.viewport = R(vp); sr.content = crt; sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40;
            sr.verticalScrollbar = sb; sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            lim.Source = crt;
            var foot = I("ButtonRow", fr, "Footer"); LE(foot, minH: 40);
            var v = r.AddComponent<DocScreenView>();
            Bind(v, ("title", title), ("subtitle", sub), ("closeButton", close.GetComponent<ButtonView>()), ("helpButton", help.GetComponent<ButtonView>()),
                ("body", doc.GetComponent<DocView>()), ("footer", foot.GetComponent<ButtonRowView>()), ("scroll", sr));
            SaveW(r, "Panel");
            Variant("Panel", "Panel_Modal", g =>
            {
                Box(g, DIM, default, 0, 0, true);
                var f = F(g, "Frame").gameObject; R(f).sizeDelta = new Vector2(P(640), R(f).sizeDelta.y);
                var fl = f.AddComponent<UiSizeLimit>(); fl.MaxHeight = P(660); Fit(f, false, true);
                F(g, "Frame/Body").GetComponent<UiSizeLimit>().MaxHeight = P(540);
                var t = Tx(g, "Frame/Header/Title"); t.fontSize = P(26); t.alignment = TextAlignmentOptions.Midline; t.characterSpacing = 6f / 26 * 100;
                F(g, "Frame/Header/Close").gameObject.SetActive(false);
            });
        }
        static Scrollbar Scrollbar(GameObject parent)
        {
            var g = New("Scrollbar", parent); var rt = R(g); rt.anchorMin = new Vector2(1, 0); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(1, 0.5f); rt.sizeDelta = new Vector2(P(5), 0); rt.anchoredPosition = Vector2.zero;
            Box(g, A(0, 0, 0, 0.35f), default, 0, 0, true);
            var area = New("Area", g); Stretch(area);
            var h = New("Handle", area); Stretch(h); var hb = Box(h, A(212, 175, 55, 0.45f), default, 0, 0, true);
            var sb = g.AddComponent<UnityEngine.UI.Scrollbar>(); sb.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop; sb.handleRect = R(h); sb.targetGraphic = hb; sb.transition = Selectable.Transition.None;
            sb.navigation = new Navigation { mode = Navigation.Mode.None };
            return sb;
        }
    }
}
