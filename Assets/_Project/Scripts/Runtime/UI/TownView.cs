// web scenes/TownScene.ts: 베이스캠프 — 창고·반입 장비 · 시설 탭(석판 보관함·정비 작업대·보급관·수집가·의뢰·시설·암시장·감정사·박물관) · 출발
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime.UI
{
    public class TownView
    {
        static readonly (string id, string icon, string label)[] TABS =
        {
            ("runes", "𓂀", "석판 보관함"), ("smith", "⚒", "정비 작업대"), ("vendor", "⚖", "보급관"), ("collector", "♜", "개인 수집가"),
            ("quests", "✉", "후원 재단"), ("facilities", "▲", "시설"), ("gamble", "⚄", "암시장"), ("appraiser", "⌕", "감정사"), ("museum", "⌂", "박물관"),
        };
        static readonly Dictionary<string, string> TAB_TUT = new Dictionary<string, string> { ["runes"] = "tablets", ["smith"] = "smith", ["vendor"] = "vendor", ["collector"] = "collector", ["quests"] = "quests", ["facilities"] = "facilities", ["appraiser"] = "appraiser", ["museum"] = "museum" };
        static readonly string[] PICK_TABS = { "smith", "vendor", "gamble", "museum" };

        public readonly VisualElement Root;
        readonly UiRoot ui; readonly GameRunner g;
        ItemBoard board;
        string tab = "runes";
        EquipItem selected;
        VisualElement btnBox;
        float warnAt = -10;
        public readonly ItemCtx Ctx;
        Profile P => g.Profile;
        static Rng R => GlobalRng.Instance;
        static string N(double v) => JsFmt.Num(v);

        public TownView(UiRoot ui, GameRunner g, bool openBulk)
        {
            this.ui = ui; this.g = g;
            Root = El.Div("town", ui.HudLayer, PickingMode.Ignore);
            Ctx = new ItemCtx { Profile = P, Equipment = P.Loadout, KeyOf = a => Keybinds.KeyLabel(Keybinds.KeymapOf(P.Settings.ControlMode ?? "action", P.Settings.Keybinds).Get(a)) };
            if (P.Vendor.Stock.Count == 0 && P.Stats.Runs == 0) Hideout.RefreshStock(P, R);
            Hideout.FillQuests(P, R); if (P.Stats.Extracts > 0) Hideout.FillRequests(P, R);
            HideoutPanels.ShowTutorial = id => Tutorials.Show(id);
            HideoutPanels.HelpButton = (parent, id) => Tutorials.HelpButton(parent, id);
            Render();
            UiStack.Instance.Clear();
            Root.schedule.Execute(() => { Tutorials.Show("camp"); Tutorials.Show("stash"); }).StartingIn(400);
            if (openBulk) Root.schedule.Execute(OpenBulk).StartingIn(250);
        }
        void Sfx(string n) => g.Audio?.Play(n, 1, 1, P.Settings);
        void Toast(string t, double ms = 2200) => g.Ui?.Notify.Toast(t, ms);
        void Persist() => g.Persist();
        void OpenBulk() { Sfx("ui"); new BulkCleanupView(ui.OverlayLayer, P, Sfx, Persist, Toast, Render); Root.schedule.Execute(() => Tutorials.Show("cleanup")); }

        public void Render()
        {
            var p = P;
            board?.Destroy(); board = null;
            Root.Clear();
            El.Text("town-title", Root, "RUNE · ARPG\n<size=13><color=#9a917e>저주받은 원정대 — 다크 고고학 핵앤슬래시 (Unity u0.7.0 · 웹 v0.19.1)</color></size>");
            var st = p.Stats;
            El.Text("town-stats hint", Root, $"{(p.Title != null ? $"<b><color=#ffd84a>「{p.Title}」</color></b> " : "")}런 {N(st.Runs)} · 탈출 {N(st.Extracts)} · 사망 {N(st.Deaths)} · 보스 {N(st.BossKills)} · 최고 지하 {N(st.MaxDepth)}층 · 도감 {Resonance.CodexCount(p)}/{Resonance.CodexTotal()}");

            // ---- 왼쪽: 창고 · 반입 장비 ----
            var left = El.Div("panel town-stash", Root, PickingMode.Position);
            var h = El.Div("panel-head", left); El.Text("panel-title", h, "창고 · 반입 장비"); Tutorials.HelpButton(h, "stash");
            El.Text("town-gold", left, $"은행 골드 <b><color=#e8d070>{N(p.Gold)}</color></b>");
            El.Text("town-mats hint", left, string.Join(" · ", Salvage.MATERIAL_IDS.Select(m => $"{Salvage.MaterialName(m)} <b>{N(p.Materials.Get(m, 0))}</b>")));
            El.Btn("small bulk-btn", left, "일괄 정리", OpenBulk);
            if (p.Overflow.Count > 0) RenderOverflow(left);
            var body = El.Div("stash-body", left);
            var eqCol = El.Div("stash-eq", body);
            El.Text("town-sec", eqCol, "반입 장비 <color=#9a917e><size=11>— 죽으면 잃는다</size></color>");
            board = new ItemBoard(new BoardHooks
            {
                Equipment = () => p.Loadout, Level = () => 1,
                OnChanged = () => { Persist(); Sfx("ui"); RenderButtons(); },
                Panel = left,
                Hint = (it, where) => it is EquipItem ? (PICK_TABS.Contains(tab) ? "클릭: 선택" : where == "grid" ? "우클릭: 반입 장비로" : "우클릭: 창고로") : null,
                OnPick = it => { if (PICK_TABS.Contains(tab) && it is EquipItem e) { selected = e; Sfx("ui"); Render(); } },
                OnContextMenu = (it, grid, slot, pos) => ItemMenu(it, slot, pos),
                Toast = t => Toast(t), Ctx = () => Ctx,
            }, ui.Root);
            board.SelectedUid = selected?.Uid;
            board.MountEquip(eqCol);
            var kit = El.Btn("small kit", eqCol, "기본 보급 받기 (무료)", () => { var n = Extraction.GrantBasicKit(p); Persist(); Sfx("ui"); Toast(n > 0 ? $"기본 보급 {n}개 지급" : "빈 자리가 없습니다"); Render(); });
            kit.tooltip = "짧은 검·누빈 작업복·버클러. 빈 반입 슬롯에만 장착합니다(보급품: 가치 없음 · 판매·분해·납품·기증 불가 · 창고 보관 불가)."; El.HoverTip(kit);
            var stCol = El.Div("stash-grid-col", body);
            El.Text("town-sec", stCol, $"창고 <color=#9a917e><size=11>{p.Stash.Cols}×{p.Stash.Rows}</size></color>");
            var sv = new ScrollView(ScrollViewMode.Vertical); sv.AddToClassList("stash-scroll"); stCol.Add(sv);
            board.MountGrid(sv, new BoardGrid
            {
                Id = "stash", Inv = p.Stash, Accept = it =>
                {
                    if (!Items.IsSupply(it) || p.Stash.Get(it.Uid) != null) return true;
                    if (Time.unscaledTime - warnAt > 1.5f) { warnAt = Time.unscaledTime; Toast(Items.SupplyBlock(it, "stash")); }
                    return false;
                },
            });
            board.Render();

            // ---- 시설 바 · 오른쪽 패널 ----
            var bar = El.Div("facility-bar", Root, PickingMode.Position);
            foreach (var (id, icon, label) in TABS)
            {
                var t = El.Div("fac-btn" + (tab == id ? " on" : ""), bar, PickingMode.Position);
                El.Text("fac-ic", t, icon); El.Text("fac-lb", t, label);
                var badge = TabBadge(id); if (badge != "") El.Text("fac-badge", t, badge);
                var tid = id;
                t.RegisterCallback<ClickEvent>(_ => { if (tab != tid) { tab = tid; selected = null; Sfx("ui"); Render(); if (TAB_TUT.TryGetValue(tid, out var tt)) Tutorials.Show(tt); } });
            }
            var panel = El.Div("panel town-panel", Root, PickingMode.Position);
            var h2 = El.Div("panel-head", panel); El.Text("panel-title", h2, TABS.First(x => x.id == tab).label);
            if (TAB_TUT.TryGetValue(tab, out var tut)) Tutorials.HelpButton(h2, tut);
            if (tab != "runes") UiStack.Instance.Push(new UiEntry { Id = "town-tab", Close = () => { tab = "runes"; selected = null; Render(); } });
            else UiStack.Instance.Remove("town-tab");
            var tabSv = new ScrollView(ScrollViewMode.Vertical); tabSv.AddToClassList("town-tab-body"); panel.Add(tabSv);
            var hc = new HideoutCtx { P = p, Ctx = Ctx, Rerender = Render, Selected = () => selected, Select = it => selected = it, Toast = Toast, Sfx = Sfx, Persist = Persist, Jackpot = (a, b) => Tutorials.Jackpot(a, b), Layer = ui.OverlayLayer };
            switch (tab)
            {
                case "smith": RenderSmith(tabSv); break;
                case "vendor": HideoutPanels.Vendor(tabSv, hc); break;
                case "collector": HideoutPanels.Collector(tabSv, hc); break;
                case "quests": HideoutPanels.Quests(tabSv, hc); break;
                case "facilities": HideoutPanels.Facilities(tabSv, hc); break;
                case "gamble": HideoutPanels.GamblePanel(tabSv, hc); break;
                case "appraiser": HideoutPanels.Appraiser(tabSv, hc); break;
                case "museum": HideoutPanels.Museum(tabSv, hc); break;
                default: RenderRunes(tabSv); break;
            }
            btnBox = El.Div("town-btns", panel);
            RenderButtons();
            var action = p.Settings.ControlMode == "action";
            var sys = El.Div("town-sys", Root, PickingMode.Position);
            El.Btn("small", sys, "전체 화면 (F11)", () => Screen.fullScreen = !Screen.fullScreen);
#if !UNITY_EDITOR
            El.Btn("small", sys, "게임 종료", Application.Quit);
#endif
            string K(string a) => Ctx.KeyOf(a);
            var sk = string.Join("/", Enumerable.Range(1, 4).Select(i => K("skill" + i)));
            El.Text("hint town-help", panel, action
                ? $"조작: WASD 이동 · 좌클릭(유지) 공격 · {K("dash")} 구르기 · {sk} 스킬 · {K("pickup")} 줍기 · {K("nearby")} 주변 · {K("inventory")} 가방 · {K("codex")} 도감 · Esc 메뉴"
                : $"조작: 좌클릭 이동/공격 · Shift+클릭 제자리 공격 · {K("dash")} 구르기 · {sk} 스킬 · {K("pickup")} 줍기 · {K("nearby")} 주변 · {K("inventory")} 가방 · {K("codex")} 도감 · Esc 메뉴");
        }

        void RenderRunes(VisualElement tabBody)
        {
            var p = P;
            var store = El.Div("rune-store", tabBody);
            foreach (var r in GameData.RUNES.Where(x => Items.RuneImplemented(x.Id) || p.RuneStorage.Get(x.Id, 0) > 0))
            {
                var n = p.RuneStorage.Get(r.Id, 0);
                var cell = El.Div("rune-cell" + (n > 0 ? "" : " empty"), store, PickingMode.Position);
                El.Text("g", cell, r.Glyph); El.Text("nm", cell, r.Name); El.Text("cnt", cell, $"×{N(n)}");
                var target = Save.SynthTarget(r.Id); var rid = r.Id;
                var b = El.Btn("synth", cell, target != null ? $"합성 → {target.Name}" : "합성 불가", () =>
                {
                    var res = Save.Synthesize(p, rid);
                    if (res != null) { Persist(); Sfx("runeword"); Toast($"합성 성공: {GameData.GetRune(res).Name} 석판 획득"); Render(); }
                });
                b.SetEnabled(target != null && n >= Save.SYNTH_COST);
                b.RegisterCallback<ClickEvent>(e => e.StopPropagation());
                cell.RegisterCallback<ClickEvent>(_ =>
                {
                    if (n <= 0) return;
                    if (!Save.PutInPouch(p, rid)) { Toast("석판 가방가 가득 찼습니다"); return; }
                    Persist(); Sfx("ui"); Render();
                });
                RuneTip(cell, rid);
            }
            var size = (int)Save.PouchSize(p);
            El.Text("town-sec", tabBody, $"석판 가방 <color=#9a917e><size=11>({size}칸 · 클릭: 창고로 · 출발 시 가방으로 · 죽으면 잃음)</size></color>");
            var pouch = El.Div("pouch", tabBody);
            for (int i = 0; i < size; i++)
            {
                var id = i < p.Pouch.Count ? p.Pouch[i] : null; var idx = i;
                var slot = El.Div("pouch-slot" + (id != null ? " full" : ""), pouch, PickingMode.Position);
                if (id != null)
                {
                    El.Text("g", slot, GameData.GetRune(id).Glyph); El.Text("nm", slot, GameData.GetRune(id).Name);
                    slot.RegisterCallback<ClickEvent>(_ => { Save.RemoveFromPouch(p, idx); Persist(); Sfx("ui"); Render(); });
                    RuneTip(slot, id);
                }
                else El.Text("nm", slot, "비어 있음");
            }
            El.Text("town-sec", tabBody, $"안전 주머니 <color=#9a917e><size=11>{p.SafePouch.Cols}×{p.SafePouch.Rows} · 판 중에 넣은 것은 죽어도 창고로 돌아온다 (출발 시 비움)</size></color>");
        }
        void RuneTip(VisualElement node, string runeId) => HideoutPanels.Tip(node, new RuneItem { RuneId = runeId, Uid = -1 }, Ctx);

        string TabBadge(string id)
        {
            var p = P;
            int n = 0;
            if (id == "quests") n = p.Quests.Count(q => q.Done);
            else if (id == "gamble") n = p.Stash.AllItems().Count(x => x is ConsumableItem c && c.Cid == "sealed_chest");
            else if (id == "collector") n = p.Collector.Count;
            else if (id == "appraiser") n = p.Stash.AllItems().Count(x => x is ConsumableItem c && c.Cid == "relic");
            return n > 0 ? n.ToString() : "";
        }

        /// <summary>우클릭 메뉴: 반입/창고 이동 · 판매 · 분해 · 버리기 · 잠금</summary>
        void ItemMenu(Item it, string slot, Vector2 pt)
        {
            var p = P;
            var locked = it.Locked == true ? "잠긴 아이템입니다" : null;
            void Done(string msg, string sfx = "ui") { Persist(); Sfx(sfx); Toast(msg); if (selected?.Uid == it.Uid) selected = null; Render(); }
            string MatText(SalvagePreviewResult pv) => string.Join(" · ", Salvage.MATERIAL_IDS.Where(m => pv.Mats.Get(m) != null).Select(m => $"{Salvage.MaterialName(m)} {N(pv.Mats[m][0])}~{N(pv.Mats[m][1])}"));
            var items = new List<Menus.MenuItem>();
            if (it is EquipItem eqi && slot == null) items.Add(new Menus.MenuItem { Label = "반입 장비로", Action = () => { if (board.EquipFrom(board.Grids[0], eqi)) Done("반입 장비로 옮겼습니다"); else Toast("옮길 수 없습니다"); } });
            if (slot != null) items.Add(new Menus.MenuItem { Label = "창고로", Disabled = Items.SupplyBlock(it, "stash"), Action = () => { if (EquipRules.UnequipTo(p.Loadout, slot, board.Grids[0])) Done("창고로 옮겼습니다"); else Toast("창고에 공간이 없습니다"); } });
            items.Add(new Menus.MenuItem { Label = "판매", Hint = $"{N(Hideout.SellPrice(it))} 골드", Disabled = locked ?? Items.SupplyBlock(it, "sell"), Action = () => { if (HideoutPanels.RemoveOwned(p, it)) Done($"판매 +{N(Hideout.Sell(p, it))} 골드", "gold"); } });
            var pv = Salvage.SalvagePreview(it);
            items.Add(new Menus.MenuItem
            {
                Label = "분해",
                Hint = pv != null ? MatText(pv) + (pv.Runes > 0 ? $" · 석판 {N(pv.Runes)}개 회수" : "") : Items.IsSupply(it) ? "보급품" : "장비만",
                Disabled = locked ?? Items.SupplyBlock(it, "salvage") ?? (pv != null ? null : "장비만 분해할 수 있습니다"),
                Action = () =>
                {
                    void DoIt()
                    {
                        if (!HideoutPanels.RemoveOwned(p, it)) return;
                        var r = Salvage.DoSalvage(p, it, R);
                        var ms = Salvage.FormatMaterials(r.Mats);
                        Done($"분해 — {(string.IsNullOrEmpty(ms) ? "재료 없음" : ms)}{(r.Runes.Count > 0 ? $" · 석판 {string.Join(", ", r.Runes.Select(x => GameData.GetRune(x).Name))}" : "")}", "runeword");
                    }
                    if (it is EquipItem e && pv != null && (e.Rarity == "rare" || e.Rarity == "unique" || !string.IsNullOrEmpty(e.Runeword) || e.Socketed.Count > 0))
                        Menus.Confirm(ui.OverlayLayer, "분해", $"<b>{Items.ItemDisplayName(it)}</b>을(를) 분해합니다.\n얻는 것: {MatText(pv)}{(pv.Runes > 0 ? $"\n박힌 석판 {e.Socketed.Count}개 중 <b>{N(pv.Runes)}개</b>만 무작위 회수" : "")}", "분해", DoIt);
                    else DoIt();
                },
            });
            items.Add(new Menus.MenuItem { Label = "버리기", Danger = true, Disabled = locked, Action = () => Menus.Confirm(ui.OverlayLayer, "버리기", $"<b>{Items.ItemDisplayName(it)}</b>을(를) 완전히 버립니다. 되돌릴 수 없습니다.", "버리기", () => { if (HideoutPanels.RemoveOwned(p, it)) Done("버렸습니다"); }) });
            items.Add(new Menus.MenuItem { Label = it.Locked == true ? "잠금 해제" : "잠금", Hint = it.Locked == true ? null : "판매·분해·버리기·일괄 정리에서 제외", Action = () => { var v = Salvage.ToggleLock(it); Done(v ? "잠갔습니다" : "잠금을 풀었습니다"); } });
            Menus.Show(ui.OverlayLayer, pt, Items.ItemDisplayName(it), items);
        }

        /// <summary>임시 보관함: 창고가 가득 찬 채 탈출한 장비</summary>
        void RenderOverflow(VisualElement parent)
        {
            var p = P;
            var box = El.Div("overflow-box", parent);
            El.Text("town-sec", box, $"임시 보관함 {p.Overflow.Count}개 <color=#9a917e><size=11>— 창고가 가득 차서 여기 왔다. 출발 전에 비워야 한다</size></color>");
            for (int i = 0; i < p.Overflow.Count; i++)
            {
                var it = p.Overflow[i]; var idx = i;
                var row = El.Div("hx-row", box);
                HideoutPanels.Chip(row, it, Ctx);
                El.Btn("small", row, "창고로", () => { if (Salvage.OverflowToStash(p, idx)) { Persist(); Sfx("ui"); Render(); } else Toast("창고에 공간이 없습니다"); });
                El.Btn("small", row, $"판매 {N(Hideout.SellPrice(it))}", () => { p.Overflow.RemoveAt(idx); Hideout.Sell(p, it); Persist(); Sfx("gold"); Render(); });
                if (it is EquipItem) El.Btn("small", row, "분해", () => { p.Overflow.RemoveAt(idx); var r = Salvage.DoSalvage(p, it, R); Persist(); Sfx("runeword"); Toast($"분해 — {Salvage.FormatMaterials(r.Mats)}"); Render(); });
            }
        }

        /// <summary>정비 작업대: 창고·반입 장비에서 클릭한 아이템에 작업</summary>
        void RenderSmith(VisualElement body)
        {
            var p = P;
            El.Text("smith-gold", body, $"은행 골드 <b>{N(p.Gold)}</b>");
            var it = selected != null && (p.Stash.Get(selected.Uid) != null || p.Loadout.Values.Contains(selected)) ? selected : null;
            var sel = El.Div("smith-sel", body);
            if (it == null) El.Text("hint", sel, "왼쪽 창고·반입 장비에서 아이템을 <b>클릭</b>해 선택하세요.");
            else { El.Text("smith-name", sel, $"<color={LootModel.RarityCss(Items.ItemColorKey(it))}>{Items.ItemDisplayName(it)}</color>"); HideoutPanels.Tip(sel, it, Ctx); }
            var acts = El.Div("smith-acts", body);
            void Act(string title, string desc, string why, Func<bool, SmithResult> run, JsDict<double> altCost = null, string altBase = "none")
            {
                var hasAlt = altCost != null && altBase == null;
                var row = El.Div("smith-act" + (why != null && !(hasAlt && Salvage.HasMaterials(p, altCost)) ? " off" : ""), acts);
                var txt = El.Div("smith-act-txt", row);
                El.Text("smith-act-t", txt, title);
                El.Text("smith-act-d hint", txt, (why ?? desc) + (hasAlt ? $" <color=#c8a868>또는 재료: {Salvage.FormatMaterials(altCost)}</color>" : ""));
                void Go(bool useMat)
                {
                    var r = run(useMat);
                    if (!r.Ok) { Toast(r.Reason); Sfx("ui"); return; }
                    Persist();
                    Toast(r.Msg); Sfx(r.Success == false ? "ui" : "runeword");
                    Render();
                }
                var b = El.Btn("small", row, "실행", () => Go(false)); b.SetEnabled(why == null);
                if (hasAlt)
                {
                    var m = El.Btn("small mat-btn", row, "재료로", () => Go(true));
                    if (!Salvage.HasMaterials(p, altCost)) { m.SetEnabled(false); m.tooltip = $"재료 부족 ({Salvage.FormatMaterials(altCost)})"; }
                }
            }
            string Gold(double c) => p.Gold < c ? $"골드 부족 ({N(c)})" : null;
            if (it != null && Items.IsSupply(it)) El.Text("hint smith-supply", acts, Items.SupplyBlock(it, "smith"));
            if (it != null && !Items.IsSupply(it))
            {
                var punchWhy = Blacksmith.CanPunch(it);
                var pc = Blacksmith.SocketPunchCost(it, p);
                Act("각인 홈 파기", $"{N(pc)} 골드 · 각인 홈 {it.Sockets} → {it.Sockets + 1} (최대 {Items.MaxSocketsFor(it)})", punchWhy ?? Gold(pc), u => Blacksmith.PunchSocket(p, it, u), Salvage.AltCost("socketPunch", it), punchWhy);
                var qi = Blacksmith.QualityUpgradeInfo(it, p);
                Act("품질 올리기", qi != null ? $"{N(qi.Cost)} 골드 · {(GameData.GetQuality(it.Quality).Name is string qn && qn != "" ? qn : "일반")} → {GameData.GetQuality(qi.Next).Name} · 성공 {N(JsMath.Round(qi.Chance * 100))}% (실패 시 골드만 소모)" : "",
                    qi != null ? Gold(qi.Cost) : "이미 최고 품질", u => Blacksmith.UpgradeQuality(p, it, R, u), Salvage.AltCost("qualityUpgrade", it), qi != null ? (it.Corrupted == true ? "저주" : null) : "최고");
                var dn = Blacksmith.DismantleRecoverCount(it.Socketed.Count);
                var hasRw = !string.IsNullOrEmpty(it.Runeword);
                Act("고대 주문 해체", $"{N(Blacksmith.DismantleCost(p))} 골드 · 베이스로 되돌리고 석판 {N(dn)}개 무작위 회수", hasRw ? Gold(Blacksmith.DismantleCost(p)) : "고대 주문 아이템만",
                    u => Blacksmith.Dismantle(p, it, R, u), Salvage.AltCost("dismantle", it), hasRw ? null : "아님");
                var rc = Blacksmith.RerollCost(it, p);
                var have = rc.Rune != null ? p.RuneStorage.Get(rc.Rune, 0) : 0;
                Act("재련 (수치 다시 굴림)", rc.Rune != null ? $"{N(rc.Gold)} 골드 + {GameData.GetRune(rc.Rune).Glyph} {GameData.GetRune(rc.Rune).Name} 석판 {N(rc.RuneCount)}개 (보유 {N(have)})" : "",
                    !hasRw ? "고대 주문 아이템만" : have < rc.RuneCount ? $"{GameData.GetRune(rc.Rune).Name} 석판이 필요합니다" : Gold(rc.Gold), _ => Blacksmith.Reroll(p, it, R));
                var mc = Blacksmith.MainRerollCost(it, p);
                var isW = Weapons.WeaponTypeOf(it) != null;
                Act("주력 스킬 재굴림", it.MainSkill != null ? $"{N(mc)} 골드 · 지금: {GameData.GetSkill(it.MainSkill).Name} → 같은 무기 종류의 다른 주력" : "",
                    isW ? Gold(mc) : "무기만", u => Blacksmith.RerollMainSkill(p, it, R, u), Salvage.AltCost("mainReroll", it), isW ? null : "무기만");
            }
            var ec = Blacksmith.StashExpandCost(p);
            Act("창고 확장", ec != null ? $"{N(ec.Value)} 골드 · 창고 {p.Stash.Cols}×{p.Stash.Rows} → ×{p.Stash.Rows + (int)(double)Blacksmith.BLACKSMITH["stashExpand"]["rowsPerPurchase"]}" : "",
                ec == null ? "최대 확장" : Gold(ec.Value), _ => Blacksmith.ExpandStash(p));
        }

        void RenderButtons()
        {
            if (btnBox == null) return;
            var p = P;
            btnBox.Clear();
            El.Btn("", btnBox, $"도감 ({Ctx.KeyOf("codex")})", () => g.Ui?.Codex.Toggle());
            var action = p.Settings.ControlMode == "action";
            var mode = El.Btn("", btnBox, $"조작: {(action ? "액션" : "클래식")} ⇄", () => { p.Settings.ControlMode = action ? "classic" : "action"; Persist(); g.Input.Build(p.Settings); Sfx("ui"); Render(); });
            mode.tooltip = "액션: WASD 이동 + 좌클릭 유지로 커서 방향 연속 공격 / 클래식: 디아블로식 클릭 이동·공격"; El.HoverTip(mode);
            var go = El.Btn("go", btnBox, "출발 — 유적 탐사 ▶", () => g.Depart());
            go.tooltip = Extraction.LoadoutEmpty(p) ? "반입 장비가 없으면 기본 보급을 자동으로 장착합니다" : "반입 장비를 들고 출발합니다. 죽으면 잃습니다."; El.HoverTip(go);
        }

        public void Destroy() { board?.Destroy(); Root.RemoveFromHierarchy(); UiStack.Instance.Remove("town-tab"); TooltipView.Instance?.Hide(); Menus.Close(); }
    }
}
