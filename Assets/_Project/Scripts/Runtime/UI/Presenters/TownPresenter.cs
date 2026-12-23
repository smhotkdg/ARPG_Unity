// web scenes/TownScene.ts: 베이스캠프 — 창고·반입 장비 · 시설 탭(석판 보관함·정비 작업대·보급관·수집가·의뢰·시설·암시장·감정사·박물관) · 출발
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using UnityEngine;

namespace Game.Runtime.UI
{
    public class TownPresenter
    {
        public const string ID = "town";
        static readonly (string id, string icon, string label)[] TABS =
        {
            ("stash", "▣", "창고 · 장비"), ("runes", "𓂀", "석판 보관함"), ("smith", "⚒", "정비 작업대"), ("vendor", "⚖", "보급관"), ("collector", "♜", "개인 수집가"),
            ("quests", "✉", "후원 재단"), ("facilities", "▲", "시설"), ("gamble", "⚄", "암시장"), ("appraiser", "⌕", "감정사"), ("museum", "⌂", "박물관"),
        };
        static readonly Dictionary<string, string> TAB_TUT = new Dictionary<string, string> { ["stash"] = "stash", ["runes"] = "tablets", ["smith"] = "smith", ["vendor"] = "vendor", ["collector"] = "collector", ["quests"] = "quests", ["facilities"] = "facilities", ["appraiser"] = "appraiser", ["museum"] = "museum" };
        static readonly string[] PICK_TABS = { "smith", "vendor", "gamble", "museum" };

        readonly UiRoot root; readonly GameRunner g; readonly TownView v;
        readonly ItemBoardPresenter board;
        // u0.19.2 캠프 장면: null = 아무것도 열지 않은 장면, "stash" = 창고만, 나머지 = 창고 + 시설 패널
        string tab, lastTab;
        EquipItem selected;
        float warnAt = -10;
        public readonly ItemCtx Ctx;
        readonly List<(float at, Action fn)> later = new List<(float, Action)>();
        Profile P => g.Profile;
        static Rng R => GlobalRng.Instance;
        static string N(double val) => JsFmt.Num(val);

        /// <summary>u0.20.0 걷는 마을: 장면(배경·표지·아래 버튼)을 감추고, 시설은 월드의 사람·물건이 연다 (TownWalk)</summary>
        readonly bool walk;
        public TownPresenter(UiRoot root, GameRunner g, bool openBulk, bool walk = false)
        {
            this.root = root; this.g = g; this.walk = walk;
            v = root.Show<TownView>(ID);
            Ctx = new ItemCtx { Profile = P, Equipment = P.Loadout, KeyOf = a => Keybinds.KeyLabel(Keybinds.KeymapOf(P.Settings.ControlMode ?? "action", P.Settings.Keybinds).Get(a)) };
            if (P.Vendor.Stock.Count == 0 && P.Stats.Runs == 0) Hideout.RefreshStock(P, R);
            Hideout.FillQuests(P, R); if (P.Stats.Extracts > 0) Hideout.FillRequests(P, R);
            var p = P;
            board = new ItemBoardPresenter(new BoardHooks
            {
                Equipment = () => P.Loadout, Level = () => 1,
                OnChanged = () => { Persist(); Sfx("ui"); RenderButtons(); },
                Panel = v,
                Hint = (it, where) => it is EquipItem ? (PICK_TABS.Contains(tab) ? "클릭: 선택" : where == "grid" ? "우클릭: 반입 장비로" : "우클릭: 창고로") : null,
                OnPick = it => { if (PICK_TABS.Contains(tab) && it is EquipItem e) { selected = e; Sfx("ui"); Render(); } },
                OnContextMenu = (it, grid, slot, pos) => ItemMenu(it, slot, pos),
                Toast = t => Toast(t), Ctx = () => Ctx,
            }, root);
            if (v)
            {
                board.MountEquip(v.Equip);
                board.MountGrid(v.Stash, new BoardGrid
                {
                    Id = "stash", Inv = P.Stash, Accept = it =>
                    {
                        if (!Items.IsSupply(it) || P.Stash.Get(it.Uid) != null) return true;
                        if (Time.unscaledTime - warnAt > 1.5f) { warnAt = Time.unscaledTime; Toast(Items.SupplyBlock(it, "stash")); }
                        return false;
                    },
                });
                v.Bulk.Bind(OpenBulk);
                v.Kit.Bind(() => { var n = Extraction.GrantBasicKit(P); Persist(); Sfx("ui"); Toast(n > 0 ? $"기본 보급 {n}개 지급" : "빈 자리가 없습니다"); Render(); });
                v.Kit.SetTip("짧은 검·누빈 작업복·버클러. 빈 반입 슬롯에만 장착합니다(보급품: 가치 없음 · 판매·분해·납품·기증 불가 · 창고 보관 불가).");
                v.TabClicked += i => { var tid = TABS[i].id; if (tab != tid) { tab = tid; selected = null; Sfx("ui"); Render(true); if (TAB_TUT.TryGetValue(tid, out var tt)) TutorialsPresenter.Show(tt); else if (tid == "gamble") TutorialsPresenter.Show(HideoutPanels.GambleTutorial); } };
                v.CloseClicked += CloseTab;
                v.SetScene(ArtLib.UiSprite("ui_town_bg") ?? ArtLib.CampBackdrop(), Hero());
                v.StashHelpClicked += () => TutorialsPresenter.Help("stash");
                v.PanelHelpClicked += () => { var id = tab == "gamble" ? HideoutPanels.GambleTutorial : TAB_TUT.TryGetValue(tab, out var t) ? t : null; if (id != null) TutorialsPresenter.Help(id); };
            }
            UiStack.Instance.Clear();
            Render(true);
            Later(0.4f, CampTutorial);   // 창고 안내는 창고를 처음 열 때 (TAB_TUT)
            if (openBulk) Later(0.25f, OpenBulk);
        }
        void Later(float sec, Action fn) => later.Add((Time.unscaledTime + sec, fn));
        void Sfx(string n) => g.Audio?.Play(n, 1, 1, P.Settings);
        void Toast(string t, double ms = 2200) => g.Ui?.Notify.Toast(t, ms);
        void Persist() => g.Persist();
        void OpenBulk() { Sfx("ui"); g.Ui?.Bulk.Show(P, Sfx, Persist, Toast, () => Render()); Later(0, () => TutorialsPresenter.Show("cleanup")); }

        /// <summary>u0.20.0 제목 화면이 떠 있으면 걷힐 때까지 기다린다</summary>
        void CampTutorial() { if (g.Ui?.Title != null) { Later(0.3f, CampTutorial); return; } TutorialsPresenter.Show("camp"); }
        void CloseTab() { if (tab == null) return; tab = null; selected = null; Sfx("ui"); TooltipPresenter.Instance?.Hide(); Render(true); }
        // ---- u0.20.0 걷는 마을이 부른다 ----
        public bool IsOpen => tab != null;
        public void Close() => CloseTab();
        public string Badge(string id) => TabBadge(id);
        public void ToggleStash() { if (tab == "stash") CloseTab(); else Open("stash"); }
        public void Open(string id)
        {
            if (tab == id || !TABS.Any(t => t.id == id)) return;
            tab = id; selected = null; Sfx("ui"); Render(true);
            if (TAB_TUT.TryGetValue(id, out var tt)) TutorialsPresenter.Show(tt); else if (id == "gamble") TutorialsPresenter.Show(HideoutPanels.GambleTutorial);
        }
        /// <summary>캠프 가운데 캐릭터: 카툰 몸 숨쉬기 프레임 (body_s_idle_N), 없으면 null</summary>
        static Sprite Hero(int f = 0) => ArtLib.IsCartoon ? ArtLib.CartoonSprite("body_s_idle_" + f) ?? ArtLib.CartoonSprite("body_s_0") : null;
        int heroF = -1;

        public void Update()
        {
            board.Update();
            if (v && tab == null) { var f = (int)(Time.unscaledTime * 6) % 9; if (f != heroF) { heroF = f; v.SetHeroFrame(Hero(f)); } }
            if (later.Count == 0) return;
            var now = Time.unscaledTime;
            foreach (var x in later.Where(x => now >= x.at).ToList()) { later.Remove(x); x.fn(); }
        }

        public void Render() => Render(false);
        void Render(bool scrollTop)
        {
            if (!v) return;
            var p = P; var st = p.Stats;
            v.SetHeader("저주받은 원정대\n<size=13><color=#9a917e>다크 고고학 핵앤슬래시</color></size>",
                $"{(p.Title != null ? $"<b><color=#ffd84a>「{p.Title}」</color></b> " : "")}런 {N(st.Runs)} · 탈출 {N(st.Extracts)} · 사망 {N(st.Deaths)} · 보스 {N(st.BossKills)} · 최고 지하 {N(st.MaxDepth)}층 · 도감 {Resonance.CodexCount(p)}/{Resonance.CodexTotal()} · 골드 <b><color=#e8d070>{N(p.Gold)}</color></b>");
            v.SetStashInfo($"은행 골드 <b><color=#e8d070>{N(p.Gold)}</color></b>", string.Join(" · ", Salvage.MATERIAL_IDS.Select(m => $"{Salvage.MaterialName(m)} <b>{N(p.Materials.Get(m, 0))}</b>")),
                $"창고 <color=#9a917e><size=11>{p.Stash.Cols}×{p.Stash.Rows}</size></color>");
            v.SetOverflow(p.Overflow.Count > 0 ? Overflow() : null);
            board.SelectedUid = selected?.Uid;
            board.Render();
            // 시설 탭 · 패널
            v.SetTabs(TABS.Select(t => (t.icon, t.label, TabBadge(t.id), tab == t.id)).ToList());
            if (tab != null) { if (!UiStack.Instance.Has("town-tab")) UiStack.Instance.Push(new UiEntry { Id = "town-tab", Close = () => { tab = null; selected = null; Render(true); } }); }
            else UiStack.Instance.Remove("town-tab");
            v.SetCamp(tab == null, tab != null && tab != "stash", walk);
            RenderButtons();
            if (tab == null || tab == "stash") { lastTab = tab; RenderFooter(p); return; }
            var hc = new HideoutCtx
            {
                P = p, Ctx = Ctx, Rerender = Render, Selected = () => selected, Select = it => selected = it, Toast = Toast, Sfx = Sfx, Persist = Persist,
                Jackpot = (a, b) => TutorialsPresenter.Jackpot(a, b),
                Identify = (items, title) => g.Ui?.Identify.Show(items, Ctx, Sfx, Persist, Render, title, (a, b) => TutorialsPresenter.Jackpot(a, b)),
                Later = Later,
            };
            var d = new Doc();
            switch (tab)
            {
                case "smith": RenderSmith(d); break;
                case "vendor": HideoutPanels.Vendor(d, hc); break;
                case "collector": HideoutPanels.Collector(d, hc); break;
                case "quests": HideoutPanels.Quests(d, hc); break;
                case "facilities": HideoutPanels.Facilities(d, hc); break;
                case "gamble": HideoutPanels.GamblePanel(d, hc); break;
                case "appraiser": HideoutPanels.Appraiser(d, hc); break;
                case "museum": HideoutPanels.Museum(d, hc); break;
                default: RenderRunes(d); break;
            }
            v.SetPanel(TABS.First(x => x.id == tab).label, tab == "gamble" || TAB_TUT.ContainsKey(tab), d, scrollTop || lastTab != tab);
            lastTab = tab;
            RenderFooter(p);
        }
        void RenderFooter(Profile p)
        {
            var sys = new List<BtnData> { new BtnData("전체 화면 (F11)", () => Screen.fullScreen = !Screen.fullScreen) };
            if (!Application.isEditor) sys.Add(new BtnData("게임 종료", Application.Quit));
            v.SetSystem(sys);
            var action = p.Settings.ControlMode == "action";
            string K(string a) => Ctx.KeyOf(a);
            var sk = string.Join("/", Enumerable.Range(1, 4).Select(i => K("skill" + i)));
            if (walk) { v.SetHelp($"<b>베이스캠프</b> · 골드 <b><color=#e8d070>{N(p.Gold)}</color></b>    클릭·WASD 이동 · 사람·물건 클릭 또는 {K("interact")} 대화 · {K("inventory")} 창고 · {K("codex")} 도감 · 북쪽 갱 입구 = 출발 · Esc 메뉴"); return; }
            v.SetHelp(action
                ? $"조작: WASD 이동 · 좌클릭(유지) 공격 · {K("dash")} 구르기 · {sk} 스킬 · {K("pickup")} 줍기 · {K("nearby")} 주변 · {K("inventory")} 가방 · {K("codex")} 도감 · Esc 메뉴"
                : $"조작: 좌클릭 이동/공격 · Shift+클릭 제자리 공격 · {K("dash")} 구르기 · {sk} 스킬 · {K("pickup")} 줍기 · {K("nearby")} 주변 · {K("inventory")} 가방 · {K("codex")} 도감 · Esc 메뉴");
        }
        void RenderRunes(Doc d)
        {
            var p = P;
            var cells = new List<CellData>();
            foreach (var r in GameData.RUNES.Where(x => Items.RuneImplemented(x.Id) || p.RuneStorage.Get(x.Id, 0) > 0))
            {
                var n = p.RuneStorage.Get(r.Id, 0);
                var target = Save.SynthTarget(r.Id); var rid = r.Id; var it = new RuneItem { RuneId = rid, Uid = -1 };
                cells.Add(new CellData
                {
                    Glyph = r.Glyph, Name = r.Name, Count = $"×{N(n)}", State = n > 0 ? "Normal" : "Empty",
                    Button = new BtnData(target != null ? $"합성 → {target.Name}" : "합성 불가", () =>
                    {
                        var res = Save.Synthesize(p, rid);
                        if (res != null) { Persist(); Sfx("runeword"); Toast($"합성 성공: {GameData.GetRune(res).Name} 석판 획득"); Render(); }
                    }, target != null && n >= Save.SYNTH_COST ? null : target == null ? "합성 불가" : $"석판 {Save.SYNTH_COST}개가 필요합니다"),
                    Click = () =>
                    {
                        if (n <= 0) return;
                        if (!Save.PutInPouch(p, rid)) { Toast("석판 가방가 가득 찼습니다"); return; }
                        Persist(); Sfx("ui"); Render();
                    },
                    Hover = q => TooltipPresenter.Instance?.Show(ItemTooltip.Build(it, Ctx), null, q), Leave = () => TooltipPresenter.Instance?.Hide(),
                });
            }
            d.Grid(cells, "Runes").Target = ".rune-store";
            var size = (int)Save.PouchSize(p);
            d.T($"석판 가방 <color=#9a917e><size=11>({size}칸 · 클릭: 창고로 · 출발 시 가방으로 · 죽으면 잃음)</size></color>", "Section");
            var pouch = new List<CellData>();
            for (int i = 0; i < size; i++)
            {
                var id = i < p.Pouch.Count ? p.Pouch[i] : null; var idx = i;
                if (id == null) { pouch.Add(new CellData { Name = "비어 있음", State = "Empty" }); continue; }
                var it = new RuneItem { RuneId = id, Uid = -1 };
                pouch.Add(new CellData
                {
                    Glyph = GameData.GetRune(id).Glyph, Name = GameData.GetRune(id).Name, State = "Full",
                    Click = () => { Save.RemoveFromPouch(p, idx); Persist(); Sfx("ui"); Render(); },
                    Hover = q => TooltipPresenter.Instance?.Show(ItemTooltip.Build(it, Ctx), null, q), Leave = () => TooltipPresenter.Instance?.Hide(),
                });
            }
            d.Grid(pouch, "Pouch").Target = ".pouch";
            d.T($"안전 주머니 <color=#9a917e><size=11>{p.SafePouch.Cols}×{p.SafePouch.Rows} · 판 중에 넣은 것은 죽어도 창고로 돌아온다 (출발 시 비움)</size></color>", "Section");
        }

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
            var items = new List<MenuEntry>();
            if (it is EquipItem eqi && slot == null) items.Add(new MenuEntry { Label = "반입 장비로", Action = () => { if (board.EquipFrom(board.Grids[0], eqi)) Done("반입 장비로 옮겼습니다"); else Toast("옮길 수 없습니다"); } });
            if (slot != null) items.Add(new MenuEntry { Label = "창고로", Disabled = Items.SupplyBlock(it, "stash"), Action = () => { if (EquipRules.UnequipTo(p.Loadout, slot, board.Grids[0])) Done("창고로 옮겼습니다"); else Toast("창고에 공간이 없습니다"); } });
            items.Add(new MenuEntry { Label = "판매", Hint = $"{N(Hideout.SellPrice(it))} 골드", Disabled = locked ?? Items.SupplyBlock(it, "sell"), Action = () => { if (HideoutPanels.RemoveOwned(p, it)) Done($"판매 +{N(Hideout.Sell(p, it))} 골드", "gold"); } });
            var pv = Salvage.SalvagePreview(it);
            items.Add(new MenuEntry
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
                        MenusPresenter.Instance?.Confirm("분해", $"<b>{Items.ItemDisplayName(it)}</b>을(를) 분해합니다.\n얻는 것: {MatText(pv)}{(pv.Runes > 0 ? $"\n박힌 석판 {e.Socketed.Count}개 중 <b>{N(pv.Runes)}개</b>만 무작위 회수" : "")}", "분해", DoIt);
                    else DoIt();
                },
            });
            items.Add(new MenuEntry { Label = "버리기", Danger = true, Disabled = locked, Action = () => MenusPresenter.Instance?.Confirm("버리기", $"<b>{Items.ItemDisplayName(it)}</b>을(를) 완전히 버립니다. 되돌릴 수 없습니다.", "버리기", () => { if (HideoutPanels.RemoveOwned(p, it)) Done("버렸습니다"); }) });
            items.Add(new MenuEntry { Label = it.Locked == true ? "잠금 해제" : "잠금", Hint = it.Locked == true ? null : "판매·분해·버리기·일괄 정리에서 제외", Action = () => { var v = Salvage.ToggleLock(it); Done(v ? "잠갔습니다" : "잠금을 풀었습니다"); } });
            MenusPresenter.Instance?.Show(pt, Items.ItemDisplayName(it), items);
        }

        /// <summary>임시 보관함: 창고가 가득 찬 채 탈출한 장비</summary>
        Doc Overflow()
        {
            var p = P; var d = new Doc();
            d.T($"임시 보관함 {p.Overflow.Count}개 <color=#9a917e><size=11>— 창고가 가득 차서 여기 왔다. 출발 전에 비워야 한다</size></color>", "Section");
            for (int i = 0; i < p.Overflow.Count; i++)
            {
                var it = p.Overflow[i]; var idx = i;
                var btns = new List<BtnData>
                {
                    new BtnData("창고로", () => { if (Salvage.OverflowToStash(p, idx)) { Persist(); Sfx("ui"); Render(); } else Toast("창고에 공간이 없습니다"); }),
                    new BtnData($"판매 {N(Hideout.SellPrice(it))}", () => { p.Overflow.RemoveAt(idx); Hideout.Sell(p, it); Persist(); Sfx("gold"); Render(); }),
                };
                if (it is EquipItem) btns.Add(new BtnData("분해", () => { p.Overflow.RemoveAt(idx); var r = Salvage.DoSalvage(p, it, R); Persist(); Sfx("runeword"); Toast($"분해 — {Salvage.FormatMaterials(r.Mats)}"); Render(); }));
                d.Row(HideoutPanels.Chips(Ctx, it), btns.ToArray());
            }
            return d;
        }

        /// <summary>정비 작업대: 창고·반입 장비에서 클릭한 아이템에 작업</summary>
        void RenderSmith(Doc d)
        {
            var p = P;
            d.T($"은행 골드 <b>{N(p.Gold)}</b>", "Gold");
            var it = selected != null && (p.Stash.Get(selected.Uid) != null || p.Loadout.Values.Contains(selected)) ? selected : null;
            if (it == null) d.T("오른쪽 창고·반입 장비에서 아이템을 <b>클릭</b>해 선택하세요.", "Hint");
            else d.Row(HideoutPanels.Chips(Ctx, it));
            bool first = true;
            void Act(string title, string desc, string why, Func<bool, SmithResult> run, JsDict<double> altCost = null, string altBase = "none")
            {
                var hasAlt = altCost != null && altBase == null;
                var off = why != null && !(hasAlt && Salvage.HasMaterials(p, altCost));
                void Go(bool useMat)
                {
                    var r = run(useMat);
                    if (!r.Ok) { Toast(r.Reason); Sfx("ui"); return; }
                    Persist();
                    Toast(r.Msg); Sfx(r.Success == false ? "ui" : "runeword");
                    Render();
                }
                var btns = new List<BtnData> { new BtnData("실행", () => Go(false), why) };
                if (hasAlt) btns.Add(new BtnData("재료로", () => Go(true), Salvage.HasMaterials(p, altCost) ? null : $"재료 부족 ({Salvage.FormatMaterials(altCost)})"));
                var text = $"<b>{title}</b>\n<color=#{(off ? "6a6258" : "9a917e")}><size=11>{why ?? desc}{(hasAlt ? $" <color=#c8a868>또는 재료: {Salvage.FormatMaterials(altCost)}</color>" : "")}</size></color>";
                var row = d.Row(null, btns.ToArray()); row.Text = text;
                if (first) { row.Target = ".smith-acts"; first = false; }
            }
            string Gold(double c) => p.Gold < c ? $"골드 부족 ({N(c)})" : null;
            if (it != null && Items.IsSupply(it)) d.T(Items.SupplyBlock(it, "smith"), "Hint").Target = ".smith-acts";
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
            // u0.21.0 석판 합성: 같은 석판 3개 → 다음 순번 1개 (실패 없음). 석판 맞추기(도박)는 운에 거는 쪽
            d.T("석판 합성", "Section");
            var any = false;
            foreach (var r in GameData.RUNES.OrderBy(x => x.Order))
            {
                var have = p.RuneStorage.Get(r.Id, 0); var uc = Blacksmith.RuneUpgradeCost(r.Id, p);
                if (uc == null || have < uc.Count) continue;
                any = true; var nx = GameData.GetRune(uc.Next); var id = r.Id;
                Act($"{r.Glyph} {r.Name} ×{N(uc.Count)} → {nx.Glyph} {nx.Name}", $"보유 {N(have)} · {N(uc.Gold)} 골드{(uc.Crystals > 0 ? $" + 심연 파편 {N(uc.Crystals)}" : "")}",
                    Blacksmith.CanUpgradeRune(p, id), _ => Blacksmith.UpgradeRune(p, id));
            }
            if (!any) d.T("같은 석판을 3개 모으면 다음 순번 석판 1개로 합성할 수 있다 (하급 → 중급 → 상급).", "Hint");
        }

        void RenderButtons()
        {
            if (!v) return;
            var p = P;
            var action = p.Settings.ControlMode == "action";
            v.SetButtons(new List<BtnData>
            {
                new BtnData($"도감 ({Ctx.KeyOf("codex")})", () => g.Ui?.Codex.Toggle()),
                new BtnData($"조작: {(action ? "액션" : "클래식")} ⇄", () => { p.Settings.ControlMode = action ? "classic" : "action"; Persist(); g.Input.Build(p.Settings); Sfx("ui"); Render(); })
                    { Tip = "액션: WASD 이동 + 좌클릭 유지로 커서 방향 연속 공격 / 클래식: 디아블로식 클릭 이동·공격" },
                new BtnData("출발 — 유적 탐사 ▶", () => g.Depart(), null, "go")
                    { Tip = Extraction.LoadoutEmpty(p) ? "반입 장비가 없으면 기본 보급을 자동으로 장착합니다" : "반입 장비를 들고 출발합니다. 죽으면 잃습니다." },
            });
        }

        public void Destroy() { board.Destroy(); root.Hide(ID); UiStack.Instance.Remove("town-tab"); TooltipPresenter.Instance?.Hide(); MenusPresenter.Instance?.Close(); }
    }
}
