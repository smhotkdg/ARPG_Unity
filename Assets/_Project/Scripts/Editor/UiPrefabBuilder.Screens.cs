// UI 프리팹 생성기 — 화면 (Screens/) · UiScreens.asset · UiColors.asset · Resources/UiRoot.prefab
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    public static partial class UiPrefabBuilder
    {
        static GameObject Root(string name) { var r = New(name); Stretch(r); return r; }
        static void HideText(GameObject bar) => F(bar, "Value").gameObject.SetActive(false);
        static void BarLook(GameObject bar, Color bg, Color border, float bw, Color fill)
        {
            var b = bar.GetComponent<UiBox>(); b.color = bg; b.BorderColor = border; var w = Bw(bw); b.Border = new Vector4(w, w, w, w);
            var f = R(F(bar, "Fill")); f.offsetMin = new Vector2(w, w); f.offsetMax = new Vector2(-w, -w);
            F(bar, "Fill").GetComponent<Image>().color = fill;
        }
        static GameObject HelpBtn(GameObject parent, string name)
        {
            var h = I("IconButton", parent, name); var t = Tx(h, "Label"); t.text = "?"; t.color = GOLD; t.fontSize = P(12);
            var b = h.GetComponent<UiBox>(); b.color = CLEAR; b.BorderColor = GOLD; b.Radius = P(9); LE(h, 20, 20); h.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset();
            return h;
        }
        /// <summary>세로 스크롤 영역 (내용 = 위젯 인스턴스). 반환: ScrollRect, 내용</summary>
        static (ScrollRect, GameObject) ScrollOf(GameObject parent, string name, string contentWidget, bool fitWidth = false)
        {
            var body = New(name, parent); LE(body, fh: 1, fw: 1); var sr = body.AddComponent<ScrollRect>();
            var vp = New("Viewport", body); Stretch(vp); vp.AddComponent<RectMask2D>(); Box(vp, CLEAR, default, 0, 0, true);
            var c = I(contentWidget, vp, "Content"); var crt = R(c);
            crt.anchorMin = new Vector2(0, 1); crt.anchorMax = new Vector2(fitWidth ? 0 : 1, 1); crt.pivot = new Vector2(0, 1); crt.offsetMin = crt.offsetMax = Vector2.zero;
            if (!fitWidth) crt.offsetMax = new Vector2(-P(8), 0);
            Fit(c, fitWidth, true);
            var sb = Scrollbar(body);
            sr.viewport = R(vp); sr.content = crt; sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40;
            sr.verticalScrollbar = sb; sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return (sr, c);
        }

        static readonly List<(string id, string prefab, UiLayer layer)> SCREEN_LIST = new List<(string, string, UiLayer)>
        {
            ("hud", "Hud", UiLayer.Hud), ("minimap", "Minimap", UiLayer.Hud), ("bigmap", "BigMap", UiLayer.Panel), ("notify", "Notify", UiLayer.Notify),
            ("levelup", "LevelUp", UiLayer.Modal), ("gate", "Gate", UiLayer.Modal), ("result", "Result", UiLayer.Modal), ("bulk", "Bulk", UiLayer.Modal),
            ("confirm", "Confirm", UiLayer.Modal), ("pause", "Pause", UiLayer.Modal), ("codex", "Codex", UiLayer.Panel), ("skillInfo", "SkillInfo", UiLayer.Panel),
            ("inventory", "Inventory", UiLayer.Panel), ("town", "Town", UiLayer.Panel), ("tooltip", "Tooltip", UiLayer.Tooltip), ("context-menu", "ContextMenu", UiLayer.Tooltip),
            ("identify", "Identify", UiLayer.Modal), ("tutorial", "Tutorial", UiLayer.Tutorial), ("jackpot", "Jackpot", UiLayer.Tutorial), ("drag", "Drag", UiLayer.Tooltip),
        };

        static void BuildScreens()
        {
            Hud(); Minimap(); BigMap(); Notify(); LevelUp(); Gate(); DocScreens(); Inventory(); Town(); Tooltip(); ContextMenu(); Identify(); Tutorial(); Jackpot(); Drag();
            var asset = AssetDatabase.LoadAssetAtPath<UiScreens>(SCREENS);
            if (!asset) { asset = ScriptableObject.CreateInstance<UiScreens>(); AssetDatabase.CreateAsset(asset, SCREENS); }
            asset.Screens = SCREEN_LIST.Select(s => new UiScreens.Entry { Id = s.id, Prefab = S[s.prefab], Layer = s.layer }).ToList();
            EditorUtility.SetDirty(asset);
            if (!AssetDatabase.LoadAssetAtPath<UiColors>(COLORS)) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<UiColors>(), COLORS);
        }

        // ---------- HUD ----------
        static void Hud()
        {
            var r = Root("Hud");
            var low = New("LowHp", r); Stretch(low); Box(low, CLEAR, A(160, 0, 0, 0.55f), 70); var lcg = Group(low, 0, false);
            var info = T(r, "MapInfo", 13, TEXT, sh: true); At(info.gameObject, TL, TL, 14, 10, 600, 120);
            // 대상
            var tg = New("Target", r); At(tg, TC, TC, 0, 10, 300, 40); V(tg, 2, null, TextAnchor.UpperCenter);
            var tn = T(tg, "Name", 15, TEXT, TextAlignmentOptions.Center, wrap: false, sh: true);
            var tb = I("Bar", tg, "Bar"); BarLook(tb, H("#1a0a0a"), H("#5a3a2a"), 1, H("#b02828")); HideText(tb);
            var elite = States(tg, "Normal", ("Normal", O(Look(tg, "Normal", new Graphic[] { tn }, TEXT))), ("Elite", O(Look(tg, "Elite", new Graphic[] { tn }, H("#8fb4ff")))));
            tg.SetActive(false);
            // 보스
            var bs = New("Boss", r); At(bs, TC, TC, 0, 14, 560, 60); V(bs, 3, null, TextAnchor.UpperCenter);
            var bn = T(bs, "Name", 20, H("#e0c0ff"), TextAlignmentOptions.Center, wrap: false, sh: true, ls: 4);
            var bb = I("Bar", bs, "Bar"); LE(bb, h: 16); BarLook(bb, H("#120818"), H("#6d5f8f"), 2, H("#8a2ab8")); HideText(bb);
            var hold = New("StaggerRow", bs); var hl = Hz(hold, 0, Pad(0, 60), TextAnchor.MiddleCenter); hl.childForceExpandWidth = true;
            var sg = I("Bar", hold, "Stagger"); LE(sg, h: 5, fw: 1); BarLook(sg, A(0, 0, 0, 0.6f), CLEAR, 0, H("#e8c060")); HideText(sg);
            var sfill = new Graphic[] { F(sg, "Fill").GetComponent<Image>() };
            var ss = States(sg, "Normal", ("Normal", O(Look(sg, "Normal", sfill, H("#e8c060")))), ("Active", O(Look(sg, "Active", sfill, WHITE))));
            Bind(sg.GetComponent<BarView>(), ("state", ss));
            bs.SetActive(false);
            // 실패 문구
            var fail = I("Label", r, "Fail"); At(fail, BC, BC, 0, -150, 600, 24); var ft = Tx(fail, "Value"); ft.fontSize = P(15); ft.color = H("#ffb0a0"); ft.fontSharedMaterial = shadowMat;
            fail.GetComponent<CanvasGroup>().alpha = 0;
            // 구급 상자
            var pot = New("Potions", r); At(pot, BL, BL, 160, -14, 200, 22); Hz(pot, 4, null, TextAnchor.MiddleLeft);
            var pip = I("Label", pot, "Pip"); LE(pip, 14, 18); Box(pip, H("#20181a"), H("#6a5636"), 1);
            var full = Ov(pip, "Full", H("#c03030"), H("#ff8a7a"), 1);
            var ps = States(pip, "Empty", ("Empty", NONE), ("Full", O(full))); Bind(pip.GetComponent<LabelView>(), ("state", ps)); pip.SetActive(false);
            var pk = T(pot, "Key", 11, H("#f0d890"), TextAlignmentOptions.MidlineLeft, wrap: false);
            pot.SetActive(false);
            // 줍기 줄 · 사거리 글자
            var feed = I("Label", r, "Feed"); At(feed, TL, TL, 0, 0, 300, 16); var fdt = Tx(feed, "Value"); fdt.fontSize = P(12); fdt.alignment = TextAlignmentOptions.Bottom; fdt.fontSharedMaterial = shadowMat;
            feed.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.LowerCenter; feed.SetActive(false);
            var rg = I("Label", r, "Range"); At(rg, TL, TL, 0, 0, 120, 18); Fit(rg, true, true); var rgt = Tx(rg, "Value"); rgt.fontSize = P(12); rgt.fontSharedMaterial = shadowMat; rg.SetActive(false);
            // 아래 줄 (자주 바뀜 → 별도 Canvas)
            var dyn = New("Dynamic", r); Stretch(dyn); dyn.AddComponent<Canvas>(); dyn.AddComponent<GraphicRaycaster>();
            var bar = New("Bar", dyn); At(bar, BC, BC, 0, -6, 800, 140); Hz(bar, 14, null, TextAnchor.LowerCenter); Fit(bar, true, true);
            var hp = I("Orb", bar, "OrbHp");
            var mid = New("Mid", bar); V(mid, 4, Pad(0, 0, 6, 0), TextAnchor.UpperCenter, false);
            var buffs = New("Buffs", mid); LE(buffs, ignore: true); var brt = R(buffs); brt.anchorMin = brt.anchorMax = TC; brt.pivot = BC; brt.anchoredPosition = new Vector2(0, P(4)); brt.sizeDelta = new Vector2(P(800), P(22));
            Hz(buffs, 6, null, TextAnchor.LowerCenter);
            var buff = I("Label", buffs, "Buff"); Box(buff, A(60, 45, 10, 0.9f), H("#c9a227"), 1); buff.GetComponent<HorizontalLayoutGroup>().padding = Pad(2, 6);
            var bt = Tx(buff, "Value"); bt.fontSize = P(11); bt.color = H("#ffd870");
            var rage = Ov(buff, "Rage", A(70, 20, 10, 0.9f), H("#c0502a"), 1); rage.transform.SetSiblingIndex(0);
            var bsw = States(buff, "Buff", ("Buff", O(Look(buff, "Buff", new Graphic[] { bt }, H("#ffd870")))), ("Rage", O(rage, Look(buff, "Rage", new Graphic[] { bt }, H("#ff9a70")))));
            Bind(buff.GetComponent<LabelView>(), ("state", bsw)); buff.SetActive(false);
            var xp = I("Bar", mid, "Xp"); LE(xp, 352, 10);
            var row = New("SkillRow", mid); Box(row, A(10, 8, 10, 0.85f), H("#4a3d2a"), 1, 0, true); Hz(row, 6, Pad(6, 6), TextAnchor.MiddleCenter); Target(row, ".skill-row");
            var rc = I("Slot", row, "SlotRc"); rc.GetComponent<Image>().color = H("#2a2420"); Target(rc, ".rc-slot");
            var main = I("Slot", row, "SlotMain"); main.GetComponent<Image>().color = H("#3e3a3c");
            var sk = Enumerable.Range(1, 4).Select(i => I("Slot", row, "Slot" + i).GetComponent<SkillSlotView>()).ToArray();
            var dash = I("Slot_Small", row, "SlotDash");
            var inact = T(mid, "Inactive", 11, MUTED, TextAlignmentOptions.Center, wrap: false);
            var mp = I("Orb", bar, "OrbMp"); F(mp, "Fill").GetComponent<Image>().color = H("#1e44b0");
            var gain = Ov(mp, "Gain", CLEAR, H("#9fc8ff"), 3, 999);
            var mg = States(mp, "Normal", ("Normal", NONE), ("Gain", O(gain)));
            var v = r.AddComponent<HudView>();
            Bind(v, ("hpOrb", hp.GetComponent<BarView>()), ("mpOrb", mp.GetComponent<BarView>()), ("mpGain", mg), ("xpBar", xp.GetComponent<BarView>()),
                ("rightClickSlot", rc.GetComponent<SkillSlotView>()), ("mainSlot", main.GetComponent<SkillSlotView>()), ("skillSlots", sk), ("dashSlot", dash.GetComponent<SkillSlotView>()),
                ("inactiveCards", inact), ("buffTemplate", buff.GetComponent<LabelView>()), ("targetFrame", tg), ("targetName", tn), ("targetElite", elite), ("targetBar", tb.GetComponent<BarView>()),
                ("bossFrame", bs), ("bossName", bn), ("bossBar", bb.GetComponent<BarView>()), ("bossStagger", sg.GetComponent<BarView>()), ("mapInfo", info),
                ("failMessage", fail.GetComponent<LabelView>()), ("lowHpVignette", lcg), ("potionBelt", pot), ("potionTemplate", pip.GetComponent<LabelView>()), ("potionKey", pk),
                ("feedTemplate", feed.GetComponent<LabelView>()), ("rangeText", rg.GetComponent<LabelView>()));
            SaveS(r, "Hud");
        }

        static void Minimap()
        {
            var r = Root("Minimap");
            var fr = New("Frame", r); At(fr, TR, TR, -12, 12, 180, 180); Box(fr, A(8, 6, 10, 0.55f), default, 0, 0, true); fr.AddComponent<RectMask2D>(); Target(fr, ".minimap");
            var wheel = fr.AddComponent<UiWheel>();
            var map = New("Map", fr); At(map, TL, TL, 0, 0, 100, 100); var ri = map.AddComponent<RawImage>(); ri.raycastTarget = false;
            var icons = I("MapIcons", fr, "Icons");
            var border = New("Border", fr); Stretch(border); var bb = Box(border, CLEAR, PB, 2);
            var v = r.AddComponent<MinimapView>();
            Bind(v, ("frame", R(fr)), ("frameBox", bb), ("map", ri), ("icons", icons.GetComponent<MapIconLayer>()), ("wheel", wheel));
            SaveS(r, "Minimap");
        }
        static void BigMap()
        {
            var r = Root("BigMap");
            var fr = New("Frame", r); At(fr, TL, TL, 210, 60, 860, 600); Box(fr, A(8, 6, 10, 0.7f), PB, 2); V(fr, 4, Pad(8, 8)); Fit(fr, false, true);
            var title = T(fr, "Title", 16, GOLD);
            var area = New("Area", fr); LE(area, 840, 560); area.AddComponent<RectMask2D>();
            var map = New("Map", area); At(map, TL, TL, 0, 0, 100, 100); var ri = map.AddComponent<RawImage>(); ri.raycastTarget = false;
            var icons = I("MapIcons", area, "Icons");
            var v = r.AddComponent<BigMapView>(); Bind(v, ("area", R(area)), ("map", ri), ("icons", icons.GetComponent<MapIconLayer>()), ("title", title));
            SaveS(r, "BigMap");
        }
        static void Notify()
        {
            var r = Root("Notify");
            var bn = New("Banner", r); TopBand(bn, 0, 0, 150, 90); V(bn, 4, null, TextAnchor.UpperCenter); var bg = Group(bn, 1, false);
            var big = T(bn, "Big", 34, H("#e8d8b0"), TextAlignmentOptions.Center, wrap: false, sh: true, ls: 4);
            var small = T(bn, "Small", 15, SUBT, TextAlignmentOptions.Center, wrap: false, sh: true);
            bn.SetActive(false);
            var toast = I("Label", r, "Toast"); TopBand(toast, 0, 0, 0, 24); var tt = Tx(toast, "Value"); tt.color = H("#f0e6c8"); tt.fontSharedMaterial = shadowMat; toast.SetActive(false);
            var v = r.AddComponent<NotifyView>(); Bind(v, ("banner", R(bn)), ("bannerGroup", bg), ("bannerBig", big), ("bannerSmall", small), ("toastTemplate", toast.GetComponent<LabelView>()));
            SaveS(r, "Notify");
        }
        static void LevelUp()
        {
            var r = Root("LevelUp"); Box(r, DIM, default, 0, 0, true);
            var col = New("Frame", r); Abs(col, null, null, null, null, 900, 500); V(col, 10, null, TextAnchor.UpperCenter, false); Fit(col, true, true);
            var title = T(col, "Title", 30, GOLD, TextAlignmentOptions.Center, wrap: false, sh: true, ls: 6);
            var sub = T(col, "Subtitle", 14, SUBT, TextAlignmentOptions.Center, wrap: false);
            var row = New("Cards", col); Hz(row, 18, null, TextAnchor.UpperCenter); Target(row, ".overlay.levelup .choice-row"); var dim = Group(row);
            var card = I("ChoiceCard", row, "Card"); card.SetActive(false);
            var foot = New("Footer", col); Hz(foot, 12, Pad(16, 0, 0, 0), TextAnchor.MiddleCenter);
            var refresh = I("Button", foot, "Refresh"); Target(refresh, ".overlay.levelup .refresh");
            var back = I("Button", foot, "Back"); Tx(back, "Label").text = "← 뒤로";
            var arm = I("Bar", r, "Arm"); var art = R(arm); art.anchorMin = new Vector2(0, 0); art.anchorMax = new Vector2(1, 0); art.pivot = BC; art.offsetMin = Vector2.zero; art.offsetMax = new Vector2(0, P(3));
            BarLook(arm, CLEAR, CLEAR, 0, GOLD); HideText(arm);
            var v = r.AddComponent<LevelUpView>();
            Bind(v, ("title", title), ("subtitle", sub), ("cardTemplate", card.GetComponent<ChoiceCardView>()), ("refreshButton", refresh.GetComponent<ButtonView>()),
                ("backButton", back.GetComponent<ButtonView>()), ("armBar", arm.GetComponent<BarView>()), ("armDim", dim), ("shakeTarget", R(col)));
            SaveS(r, "LevelUp");
        }
        static void Gate()
        {
            var r = Root("Gate"); Box(r, DIM, default, 0, 0, true);
            var fr = New("Frame", r); Abs(fr, null, null, null, null, 460, 300); Box(fr, PANEL, PB, 2, 0, true); V(fr, 6, Pad(18, 22), TextAnchor.UpperCenter); Fit(fr, false, true);
            Target(fr, ".overlay.gate .gate-card");
            var icon = T(fr, "Icon", 40, H("#9fd0ff"), TextAlignmentOptions.Center, wrap: false, sh: true);
            var title = T(fr, "Title", 26, GOLD, TextAlignmentOptions.Center, wrap: false, ls: 4);
            var sub = T(fr, "Subtitle", 13, SUBT, TextAlignmentOptions.Center);
            var desc = T(fr, "Desc", 14, TEXT, TextAlignmentOptions.Center);
            var left = T(fr, "Left", 14, H("#ffcf6a"), TextAlignmentOptions.Center);
            var only = I("Toggle", fr, "OnlyRare"); only.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            var row = New("Buttons", fr); Hz(row, 12, Pad(10, 0, 0, 0), TextAnchor.MiddleCenter); Target(row, ".overlay.gate .gate-row"); var dim = Group(row);
            var go = I("Button_Primary", row, "Go"); var stay = I("Button", row, "Stay"); Tx(stay, "Label").text = "머무른다";
            var arm = I("Bar", fr, "Arm"); LE(arm, h: 3); BarLook(arm, CLEAR, CLEAR, 0, GOLD); HideText(arm);
            var ig = new Graphic[] { icon };
            var mode = States(fr, "Extract", ("Extract", O(Look(fr, "Extract", ig, H("#9fd0ff")))), ("Deeper", O(Look(fr, "Deeper", ig, H("#d8a0ff")))), ("Zone", O(Look(fr, "Zone", ig, H("#ffd090")))));
            var v = r.AddComponent<GateView>();
            Bind(v, ("title", title), ("subtitle", sub), ("icon", icon), ("mode", mode), ("desc", desc), ("leftItems", left), ("goButton", go.GetComponent<ButtonView>()),
                ("stayButton", stay.GetComponent<ButtonView>()), ("onlyRare", only.GetComponent<ToggleView>()), ("armBar", arm.GetComponent<BarView>()), ("armDim", dim));
            SaveS(r, "Gate");
        }

        // ---------- 문서형 화면 (Panel · Panel_Modal 변형) ----------
        static void DocScreen(string baseW, string name, float w, float h, Action<GameObject> mod)
        {
            var g = I(baseW, null, name);
            var fr = R(F(g, "Frame")); fr.sizeDelta = new Vector2(P(w), h > 0 ? P(h) : fr.sizeDelta.y);
            mod?.Invoke(g); SaveS(g, name);
        }
        static void DocScreens()
        {
            DocScreen("Panel_Modal", "Result", 640, 0, g =>
            {
                var t = Tx(g, "Frame/Header/Title"); var tg = new Graphic[] { t };
                var st = States(g, "Extract", ("Extract", O(Look(g, "Extract", tg, GOLD))), ("Death", O(Look(g, "Death", tg, H("#ff6060")))));
                Bind(g.GetComponent<DocScreenView>(), ("state", st));
            });
            DocScreen("Panel_Modal", "Bulk", 700, 0, g => { Target(F(g, "Frame").gameObject, ".bulk-box .settings"); Target(F(g, "Frame/Body").gameObject, ".bulk-list"); });
            DocScreen("Panel_Modal", "Confirm", 460, 0, g => { var t = Tx(g, "Frame/Header/Title"); t.fontSize = P(20); t.characterSpacing = 0; });
            DocScreen("Panel_Modal", "Pause", 600, 0, null);
            DocScreen("Panel", "Codex", 1000, 620, null);
            DocScreen("Panel", "SkillInfo", 1000, 620, null);
        }

        static void Inventory()
        {
            var r = Root("Inventory");
            var fr = New("Frame", r); At(fr, TL, TL, 90, 40, 1100, 620); Box(fr, PANEL, PB, 2, 0, true); V(fr, 6, Pad(10, 14));
            var head = New("Header", fr); Hz(head, 8, null, TextAnchor.MiddleLeft); LE(head, minH: 28);
            var title = T(head, "Title", 18, GOLD, TextAlignmentOptions.MidlineLeft, ls: 2); title.text = "가방"; Flex(title);
            var close = I("IconButton", head, "Close");
            var body = New("Body", fr); var bh = Hz(body, 12, null, TextAnchor.UpperLeft, true); LE(body, fh: 1);
            var nc = New("Nearby", body); LE(nc, 250); Box(nc, A(0, 0, 0, 0.25f), H("#3a3024"), 1, 0, true); V(nc, 4, Pad(6, 6));
            T(nc, "Title", 14, GOLD).text = "주변";
            var list = New("List", nc); V(list, 0); LE(list, fh: 1); list.AddComponent<RectMask2D>();
            var row = I("NearbyRow", list, "Row"); row.SetActive(false);
            var empty = T(nc, "Empty", 12, MUTED); empty.text = "바닥에 아이템이 없다";
            var foot = New("Footer", nc); Hz(foot, 6, null, TextAnchor.MiddleLeft);
            var skip = I("Toggle", foot, "SkipEquip"); LE(skip, fw: 1);
            var pick = I("Button_Small", foot, "PickAll"); Tx(pick, "Label").text = "모두 줍기";
            var help = T(nc, "Help", 11, MUTED); help.text = "클릭: 줍기 · 끌어서 가방·장비에 놓기";
            var left = New("Left", body); V(left, 4, null, TextAnchor.UpperLeft, false); LE(left, 300);
            var eq = I("EquipBox", left, "Equip");
            var st = T(left, "SafeTitle", 14, H("#9fd0ff")); st.text = "안전 주머니"; st.margin = new Vector4(0, P(10), 0, 0);
            var safe = I("ItemGrid", left, "Safe"); var sa = F(safe, "Area").GetComponent<UiBox>(); sa.color = A(10, 16, 26, 0.75f); sa.BorderColor = H("#4a6a8a");
            var right = New("Right", body); V(right, 6, null, TextAnchor.UpperLeft, false); LE(right, fw: 1);
            var bag = I("ItemGrid", right, "Bag");
            var stats = I("Doc_Basic", right, "Stats"); LE(stats, 340);
            var v = r.AddComponent<InventoryView>();
            Bind(v, ("closeButton", close.GetComponent<ButtonView>()), ("nearbyColumn", R(nc)), ("nearbyTemplate", row.GetComponent<NearbyRowView>()), ("nearbyEmpty", empty),
                ("skipEquip", skip.GetComponent<ToggleView>()), ("pickAllButton", pick.GetComponent<ButtonView>()), ("equip", eq.GetComponent<EquipBoxView>()),
                ("bag", bag.GetComponent<ItemGridView>()), ("safe", safe.GetComponent<ItemGridView>()), ("stats", stats.GetComponent<DocView>()));
            SaveS(r, "Inventory");
        }

        static void Town()
        {
            var r = Root("Town");
            var title = T(r, "Title", 28, GOLD, TextAlignmentOptions.Top, wrap: false, sh: true, ls: 4); TopBand(title.gameObject, 0, 0, 8, 44);
            var stats = T(r, "Stats", 14, TEXT, TextAlignmentOptions.Top, sh: true); TopBand(stats.gameObject, 0, 0, 70, 24);
            // 창고
            var st = New("Stash", r); Abs(st, 14, 96, null, 14, 600, 0); Box(st, PANEL, PB, 2, 0, true); V(st, 4, Pad(8, 10)); Target(st, ".town-stash");
            var sh = New("Header", st); Hz(sh, 8, null, TextAnchor.MiddleLeft); LE(sh, minH: 26);
            var stitle = T(sh, "Title", 18, GOLD, TextAlignmentOptions.MidlineLeft, ls: 2); Flex(stitle);
            var shelp = HelpBtn(sh, "Help");
            var bulk = I("Button_Small", sh, "Bulk"); Target(bulk, ".bulk-btn"); Tx(bulk, "Label").text = "일괄 정리";
            var gold = T(st, "Gold", 14, TEXT); var mats = T(st, "Materials", 12, SUBT);
            var over = I("Doc_Basic", st, "Overflow"); Box(over, A(60, 16, 10, 0.4f), H("#a04030"), 1); over.GetComponent<VerticalLayoutGroup>().padding = Pad(4, 4); over.SetActive(false);
            var sb = New("Body", st); Hz(sb, 8, null, TextAnchor.UpperLeft, true); LE(sb, fh: 1);
            var sl = New("Left", sb); V(sl, 6, null, TextAnchor.UpperLeft, false); LE(sl, 306);
            var eq = I("EquipBox", sl, "Equip");
            var kit = I("Button", sl, "Kit"); Tx(kit, "Label").text = "반입 장비";
            var (sscr, grid) = ScrollOf(sb, "Grid", "ItemGrid", true); sscr.horizontal = true; Target(grid, ".inv-grid[data-grid=\"stash\"]");
            // 시설 탭
            var fb = New("Facilities", r); Abs(fb, 626, 96, 14, null, 0, 62); var fh = Hz(fb, 4, null, TextAnchor.MiddleLeft, true); fh.childForceExpandWidth = true; Target(fb, ".facility-bar");
            var tab = I("FacilityTab", fb, "Tab"); tab.SetActive(false);
            // 시설 패널
            var pn = New("FacilityPanel", r); Abs(pn, 626, 164, 14, 50); Box(pn, PANEL, PB, 2, 0, true); V(pn, 6, Pad(8, 10));
            var ph = New("Header", pn); Hz(ph, 8, null, TextAnchor.MiddleLeft); LE(ph, minH: 26);
            var ptitle = T(ph, "Title", 18, GOLD, TextAlignmentOptions.MidlineLeft, ls: 2); Flex(ptitle);
            var phelp = HelpBtn(ph, "Help");
            var (tscr, doc) = ScrollOf(pn, "Body", "Doc"); Target(tscr.gameObject, ".town-tab-body");
            var btns = I("ButtonRow", pn, "Buttons"); btns.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleRight; Target(F(btns, "ButtonPrimary").gameObject, ".btn.go");
            var help = T(pn, "Help", 11, MUTED);
            var sys = I("ButtonRow", r, "System"); Abs(sys, null, null, 14, 10, 600, 36); sys.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleRight;
            var v = r.AddComponent<TownView>();
            Bind(v, ("title", title), ("stats", stats), ("gold", gold), ("materials", mats), ("bulkButton", bulk.GetComponent<ButtonView>()), ("overflow", over.GetComponent<DocView>()),
                ("equip", eq.GetComponent<EquipBoxView>()), ("kitButton", kit.GetComponent<ButtonView>()), ("stashTitle", stitle), ("stash", grid.GetComponent<ItemGridView>()),
                ("tabTemplate", tab.GetComponent<FacilityTabView>()), ("panelTitle", ptitle), ("stashHelp", shelp.GetComponent<ButtonView>()), ("panelHelp", phelp.GetComponent<ButtonView>()),
                ("tabBody", doc.GetComponent<DocView>()), ("tabScroll", tscr), ("buttons", btns.GetComponent<ButtonRowView>()), ("help", help), ("system", sys.GetComponent<ButtonRowView>()));
            SaveS(r, "Town");
        }

        static void Tooltip()
        {
            var r = Root("Tooltip"); Group(r, 1, false);
            var fr = New("Frame", r); At(fr, TL, TL, 0, 0, 340, 100); Box(fr, A(12, 10, 14, 0.97f), H("#6a5636"), 1); V(fr, 4, Pad(8, 10), TextAnchor.UpperCenter, false);
            var lim = fr.AddComponent<UiSizeLimit>(); lim.MaxWidth = P(340); Fit(fr, true, true);
            var icon = I("ItemCell", fr, "Icon"); LE(icon, 51, 51);
            var lines = I("Doc_Tooltip", fr, "Lines");
            var v = r.AddComponent<TooltipView>(); Bind(v, ("frame", R(fr)), ("icon", icon.GetComponent<ItemCellView>()), ("lines", lines.GetComponent<DocView>()));
            SaveS(r, "Tooltip");
        }
        static void ContextMenu()
        {
            var r = Root("ContextMenu");
            var fr = New("Frame", r); At(fr, TL, TL, 0, 0, 220, 100); Box(fr, A(16, 13, 18, 0.98f), H("#6a5636"), 1, 0, true); V(fr, 0, Pad(4, 0)); Fit(fr, false, true);
            var title = T(fr, "Title", 12, GOLD); title.margin = new Vector4(P(10), P(2), P(10), P(4));
            var item = I("MenuItem", fr, "Item"); item.SetActive(false);
            var v = r.AddComponent<ContextMenuView>(); Bind(v, ("frame", R(fr)), ("title", title), ("itemTemplate", item.GetComponent<MenuItemView>()));
            SaveS(r, "ContextMenu");
        }
        static void Identify()
        {
            var r = Root("Identify"); Box(r, DIM, default, 0, 0, true);
            var col = New("Frame", r); Abs(col, null, null, null, null, 1200, 600); V(col, 10, null, TextAnchor.UpperCenter, false); Fit(col, true, true);
            var title = T(col, "Title", 30, GOLD, TextAlignmentOptions.Center, wrap: false, sh: true, ls: 6);
            var hint = T(col, "Hint", 13, SUBT, TextAlignmentOptions.Center, wrap: false);
            var row = New("Cards", col); Hz(row, 12, null, TextAnchor.UpperCenter);
            var card = I("IdCard", row, "Card"); card.SetActive(false);
            var btn = I("Button_Primary", col, "Button");
            var v = r.AddComponent<IdentifyView>(); Bind(v, ("title", title), ("hint", hint), ("cardTemplate", card.GetComponent<IdCardView>()), ("button", btn.GetComponent<ButtonView>()));
            SaveS(r, "Identify");
        }
        static void Tutorial()
        {
            var r = Root("Tutorial");
            var dims = new List<Object>();
            for (int i = 0; i < 4; i++) { var d = New("Dim" + i, r); At(d, TL, TL, 0, 0, 0, 0); Box(d, A(0, 0, 0, 0.62f), default, 0, 0, true); dims.Add(R(d)); }
            var spot = New("Spot", r); At(spot, TL, TL, 0, 0, 100, 100); Box(spot, CLEAR, H("#ffd84a"), 2);
            var card = New("Card", r); At(card, TL, TL, 0, 0, 380, 150); Box(card, A(16, 13, 18, 0.98f), GOLD, 2, 0, true); V(card, 4, Pad(10, 12)); Fit(card, false, true);
            var title = T(card, "Title", 15, YEL, bold: true);
            var text = T(card, "Value", 13, TEXT);
            var row = New("Footer", card); Hz(row, 8, Pad(8, 0, 0, 0), TextAnchor.MiddleRight);
            var dont = I("Toggle", row, "DontShow"); LE(dont, fw: 1);
            var skip = I("Button_Small", row, "Skip"); Tx(skip, "Label").text = "건너뛰기";
            var next = I("Button_Primary", row, "Next"); Small(next);
            var v = r.AddComponent<TutorialView>();
            Bind(v, ("dims", dims.ToArray()), ("spot", R(spot)), ("card", R(card)), ("title", title), ("text", text), ("dontShow", dont.GetComponent<ToggleView>()),
                ("skipButton", skip.GetComponent<ButtonView>()), ("nextButton", next.GetComponent<ButtonView>()));
            SaveS(r, "Tutorial");
        }
        static void Jackpot()
        {
            var r = Root("Jackpot"); Group(r, 1, false);
            var fl = New("Flash", r); Stretch(fl); Box(fl, A(255, 216, 74, 0.45f)); var fcg = Group(fl, 0, false);
            var tb = New("TextBox", r); TopBand(tb, 0, 0, 240, 120); V(tb, 4, null, TextAnchor.UpperCenter); var tcg = Group(tb, 1, false);
            var big = T(tb, "Big", 56, H("#ffd84a"), TextAlignmentOptions.Center, true, false, true);
            var sub = T(tb, "Sub", 20, H("#fff0c0"), TextAlignmentOptions.Center, wrap: false, sh: true);
            var v = r.AddComponent<JackpotView>(); Bind(v, ("flash", fcg), ("textBox", R(tb)), ("textGroup", tcg), ("big", big), ("sub", sub));
            SaveS(r, "Jackpot");
        }
        static void Drag()
        {
            var r = Root("Drag"); Group(r, 1, false);
            var gl = New("GhostLayer", r); Stretch(gl); Group(gl, 0.85f, false);
            var ghost = I("ItemCell", gl, "Ghost");
            var pv = I("Label", r, "Preview"); At(pv, TL, TL, 0, 0, 200, 24); Fit(pv, true, true); Box(pv, A(16, 13, 18, 0.95f)); pv.GetComponent<HorizontalLayoutGroup>().padding = Pad(3, 6);
            var pt = Tx(pv, "Value"); pt.fontSize = P(12); var tg = new Graphic[] { pt };
            (string, GameObject[]) S0(string n, string border, string text) { var o = Ov(pv, "Border" + n, CLEAR, H(border), 1); o.transform.SetAsLastSibling(); return (n, O(o, Look(pv, n, tg, H(text)))); }
            var sw = States(pv, "Progress", S0("Progress", "#ff8c1a", "#ffd8a0"), S0("Done", "#8fd88f", "#c8f0c8"), S0("Unknown", "#9a917e", "#c8bfa8"),
                S0("Mismatch", "#ff4040", "#ff9090"), S0("Plain", "#6a5636", "#e8e0cc"), S0("Bad", "#ff4040", "#ff9090"));
            Bind(pv.GetComponent<LabelView>(), ("state", sw)); pv.SetActive(false);
            var v = r.AddComponent<DragView>(); Bind(v, ("ghost", ghost.GetComponent<ItemCellView>()), ("preview", pv.GetComponent<LabelView>()));
            SaveS(r, "Drag");
        }

        // ---------- UiRoot ----------
        static void BuildRoot()
        {
            var r = new GameObject("UiRoot");
            var ui = r.AddComponent<UiRoot>();
            var names = new[] { "Hud", "Panel", "Modal", "Tooltip", "Notify", "Tutorial" };
            var layers = new List<RectTransform>();
            for (int i = 0; i < names.Length; i++)
            {
                var g = New("Canvas" + names[i], r);
                var c = g.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 10 + i * 10; c.pixelPerfect = true;
                var s = g.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080);
                s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; s.matchWidthOrHeight = 0.5f; s.referencePixelsPerUnit = 100;
                g.AddComponent<GraphicRaycaster>();
                layers.Add(R(g));
            }
            var es = new GameObject("EventSystem"); es.transform.SetParent(r.transform, false);
            var ev = es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>();
            Bind(ui, ("screens", AssetDatabase.LoadAssetAtPath<UiScreens>(SCREENS)), ("colors", AssetDatabase.LoadAssetAtPath<UiColors>(COLORS)), ("worldFont", font),
                ("hudLayer", layers[0]), ("panelLayer", layers[1]), ("modalLayer", layers[2]), ("tooltipLayer", layers[3]), ("notifyLayer", layers[4]), ("tutorialLayer", layers[5]), ("eventSystem", ev));
            Save(r, ROOT);
        }
    }
}
