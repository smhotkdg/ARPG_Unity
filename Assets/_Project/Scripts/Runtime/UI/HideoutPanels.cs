// web ui/HideoutPanels.ts: 베이스캠프 시설 — 보급관 · 수집가 · 후원 재단 의뢰 · 시설 · 암시장(4종) · 감정사 · 박물관
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime.UI
{
    public class HideoutCtx
    {
        public Profile P; public ItemCtx Ctx;
        public Action Rerender; public Func<EquipItem> Selected; public Action<EquipItem> Select;
        public Action<string, double> Toast; public Action<string> Sfx; public Action Persist;
        public Action<string, string> Jackpot;
        /// <summary>감정 연출 등 전체 화면 창을 올릴 곳</summary>
        public VisualElement Layer;
    }

    public static class HideoutPanels
    {
        static Rng R => GlobalRng.Instance;
        static string N(double v) => JsFmt.Num(v);

        public static VisualElement Tip(VisualElement node, Item item, ItemCtx ctx)
        {
            node.pickingMode = PickingMode.Position;
            node.RegisterCallback<PointerEnterEvent>(e => TooltipView.Instance?.Show(ItemTooltip.Build(item, ctx), e.position));
            node.RegisterCallback<PointerMoveEvent>(e => TooltipView.Instance?.Move(e.position));
            node.RegisterCallback<PointerLeaveEvent>(_ => TooltipView.Instance?.Hide());
            return node;
        }
        public static VisualElement Chip(VisualElement parent, Item item, ItemCtx ctx)
        {
            var c = El.Div("hx-item", parent);
            var img = new Image { image = ItemIcons.Texture(item), scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore }; img.style.width = 24; img.style.height = 24; c.Add(img);
            El.Text("", c, $"<color={LootModel.RarityCss(Items.ItemColorKey(item))}>{Items.ItemDisplayName(item)}</color>{ItemIcons.SocketDots(item)}");
            return Tip(c, item, ctx);
        }
        public static Button Btn(VisualElement parent, string label, string why, Action fn)
        {
            var b = El.Btn("small", parent, label, fn);
            if (why != null) { b.SetEnabled(false); b.tooltip = why; var wrap = b; El.HoverTip(wrap); }
            return b;
        }
        /// <summary>창고·반입 장비에서 아이템 빼기</summary>
        public static bool RemoveOwned(Profile p, Item it)
        {
            if (p.Stash.Remove(it.Uid) != null) return true;
            foreach (var s in Slots.SLOTS) if (p.Loadout.Get(s)?.Uid == it.Uid) { p.Loadout[s] = null; return true; }
            return false;
        }
        static string RewardText(Reward r) => string.Join(" · ", new[]
        {
            r.Gold != 0 ? $"{N(r.Gold)} 골드" : null, r.Crystals != 0 ? $"심연 파편 {N(r.Crystals)}" : null,
            r.Runes.Count > 0 ? string.Join(", ", r.Runes.Select(x => GameData.GetRune(x).Name + " 석판")) : null,
            r.Fragments != 0 ? $"해독 노트 {N(r.Fragments)}" : null,
            r.Items.Count > 0 ? string.Join(", ", r.Items.Select(Items.ItemDisplayName)) : null,
        }.Where(x => x != null));
        static string SpecText(JObject spec, Dictionary<string, string> names) => string.Join(" · ", spec.Properties().Select(kv =>
            $"{(names.TryGetValue(kv.Name, out var n) ? n : kv.Name)} {(kv.Value is JArray a ? $"{N((double)a[0])}~{N((double)a[1])}" : N((double)kv.Value))}"));
        static void GoldLine(VisualElement parent, Profile p) => El.Text("smith-gold", parent, $"은행 골드 <b>{N(p.Gold)}</b> · 심연 파편 <b><color=#c8a0ff>{N(p.Crystals)}</color></b>");

        // ================= 보급관 =================
        public static void Vendor(VisualElement body, HideoutCtx c)
        {
            var p = c.P; GoldLine(body, p);
            var lv = Hideout.VendorLevel(p); var rep = GameData.HIDEOUT.Vendor.Reputation;
            El.Text("hx-sub", body, $"평판 <b>{lv}</b>단계 · 누적 판매 {N(p.Vendor.SoldGold)}{(lv + 1 < rep.Count ? $" / 다음 {N(rep[lv + 1])}" : " (최고)")} <color=#9a917e>— 평판이 오르면 재고 품질 상승</color>");
            El.Text("town-sec", body, "재고 <color=#9a917e><size=11>(탈출할 때마다 갱신)</size></color>");
            var list = El.Div("hx-list", body);
            if (p.Vendor.Stock.Count == 0) El.Text("hint", list, "재고가 없다. 탈출하고 돌아오면 채워진다.");
            for (int i = 0; i < p.Vendor.Stock.Count; i++)
            {
                var e = p.Vendor.Stock[i]; var idx = i;
                var row = El.Div("hx-row", list); Chip(row, e.Item, c.Ctx);
                Btn(row, $"{N(e.Price)} 골드", p.Gold < e.Price ? "골드 부족" : null, () =>
                {
                    var r = Hideout.BuyStock(p, idx);
                    if (!r.Ok) { c.Toast(r.Reason, 2200); return; }
                    c.Persist(); c.Sfx("gold"); c.Toast($"구매: {Items.ItemDisplayName(r.Item)}", 2200); c.Rerender();
                });
            }
            var cart = p.JunkCart;
            if (cart != null && cart.Offers.Any(o => o.Left > 0))
            {
                El.Text("town-sec junk-sec", body, $"고물상 수레 <color=#9a917e><size=11>— 판매가 ×{N((double)Salvage.SALVAGE["junkCart"]["premium"])}로 매입 (잠긴 것 제외)</size></color>");
                for (int oi = 0; oi < cart.Offers.Count; oi++)
                {
                    var o = cart.Offers[oi]; if (o.Left <= 0) continue; var oIdx = oi;
                    var card = El.Div("hx-card", body);
                    var rn = o.Rarity == "normal" ? "일반" : o.Rarity == "magic" ? "마법" : "레어";
                    El.Text("hx-title", card, $"{rn} {Slots.SLOT_NAMES.Get(o.Slot)} · 남은 {N(o.Left)}개");
                    var row = El.Div("hx-row", card);
                    var cands = p.Stash.AllItems().Where(x => Salvage.JunkMatch(o, x)).Take(4).Cast<EquipItem>().ToList();
                    if (cands.Count == 0) El.Text("hint", row, "창고에 맞는 장비가 없다");
                    foreach (var it in cands)
                    {
                        Chip(row, it, c.Ctx);
                        Btn(row, $"{N(Salvage.JunkPrice(it))} 골드", null, () => { var g = Salvage.SellToCart(p, oIdx, it); if (g != null) { c.Persist(); c.Sfx("gold"); c.Toast($"고물상 수레에 판매 +{N(g.Value)} 골드", 2200); c.Rerender(); } });
                    }
                }
            }
            El.Text("town-sec", body, $"판매 <color=#9a917e><size=11>(창고·반입 장비에서 클릭해 선택, 또는 아이템 우클릭 › 판매 · 추정 가치의 {N(GameData.HIDEOUT.Vendor.SellPct)}%)</size></color>");
            var sel = c.Selected();
            var srow = El.Div("hx-row", body);
            if (sel == null) El.Text("hint", srow, "선택한 아이템 없음");
            else
            {
                Chip(srow, sel, c.Ctx);
                Btn(srow, $"판매 {N(Hideout.SellPrice(sel))} 골드", Items.SupplyBlock(sel, "sell"), () =>
                {
                    if (!RemoveOwned(p, sel)) return;
                    var g = Hideout.Sell(p, sel); c.Select(null); c.Persist(); c.Sfx("gold"); c.Toast($"판매 +{N(g)} 골드", 2200); c.Rerender();
                });
            }
        }

        // ================= 수집가 =================
        static readonly Dictionary<string, string> COL_NAMES = new Dictionary<string, string> { ["gold"] = "골드", ["crystals"] = "심연 파편", ["runes"] = "중급 석판", ["socketBase"] = "최대 각인 홈 우수 베이스", ["scrap"] = "고철" };
        public static void Collector(VisualElement body, HideoutCtx c)
        {
            var p = c.P; GoldLine(body, p);
            El.Text("hx-sub", body, "귀환할 때마다 요청이 2건으로 채워진다. 납품하면 큰 보상.");
            if (p.Collector.Count == 0) El.Text("hint", body, "지금은 요청이 없다.");
            for (int i = 0; i < p.Collector.Count; i++)
            {
                var r = p.Collector[i]; var idx = i;
                var card = El.Div("hx-card", body);
                El.Text("hx-title", card, Hideout.DescribeRequest(r));
                var spec = r.Type == "bulk" ? (JObject)Salvage.SALVAGE["bulk"]["reward"] : GameData.HIDEOUT.Collector.Types.First(t => t.Type == r.Type).Reward;
                El.Text("hint", card, "보상: " + SpecText(spec, COL_NAMES));
                var row = El.Div("hx-row", card);
                if (r.Type == "bulk")
                {
                    var cands = Salvage.BulkCandidates(p, r);
                    foreach (var it in cands) Chip(row, it, c.Ctx);
                    Btn(row, $"자동 납품 ({cands.Count}/{N(r.Count ?? 0)})", cands.Count < (r.Count ?? 0) ? "창고에 맞는 장비가 부족합니다 (잠긴 것 제외)" : null, () =>
                    {
                        var res = Hideout.FulfillRequest(p, idx, R);
                        if (!res.Ok) { c.Toast(res.Reason, 2200); return; }
                        c.Persist(); c.Sfx("runeword"); c.Toast($"납품 완료 — {RewardText(res.Reward)}", 3500); c.Rerender();
                    });
                    continue;
                }
                var match = r.Type == "runes" ? null : p.Stash.AllItems().OfType<EquipItem>().FirstOrDefault(x => x.Locked != true && Hideout.RequestMatches(r, x));
                var can = r.Type == "runes" ? p.RuneStorage.Get(r.Rune, 0) >= (r.Count ?? 0) : match != null;
                if (match != null) Chip(row, match, c.Ctx);
                Btn(row, "납품", can ? null : "창고에 맞는 물건이 없습니다", () =>
                {
                    if (match != null) p.Stash.Remove(match.Uid);
                    var res = Hideout.FulfillRequest(p, idx, R, match);
                    if (!res.Ok) { if (match != null) p.Stash.Add(match); c.Toast(res.Reason, 2200); return; }
                    c.Persist(); c.Sfx("runeword"); c.Toast($"납품 완료 — {RewardText(res.Reward)}", 3500); c.Rerender();
                });
            }
        }

        // ================= 후원 재단 의뢰 =================
        static readonly Dictionary<string, string> Q_NAMES = new Dictionary<string, string> { ["gold"] = "골드", ["crystals"] = "심연 파편", ["runes"] = "중급 석판", ["fragments"] = "해독 노트" };
        public static void Quests(VisualElement body, HideoutCtx c)
        {
            var p = c.P; GoldLine(body, p); var qc = GameData.HIDEOUT.Quests;
            El.Text("hx-sub", body, $"의뢰 3개 동시 진행 · 완료하면 보상 받고 새 의뢰 · 방문당 교체 {N(qc.RerollsPerVisit)}회 (남은 {N(qc.RerollsPerVisit - p.QuestRerollUsed)})");
            for (int i = 0; i < p.Quests.Count; i++)
            {
                var q = p.Quests[i]; var idx = i;
                var card = El.Div("hx-card" + (q.Done ? " done" : ""), body);
                El.Text("hx-title", card, (q.Done ? "✔ " : "") + Hideout.DescribeQuest(q));
                El.Text("hint", card, "보상: " + SpecText(qc.Types.First(t => t.Type == q.Type).Reward, Q_NAMES));
                var row = El.Div("hx-row", card);
                if (q.Done) Btn(row, "보상 받기", null, () =>
                {
                    var r = Hideout.ClaimQuest(p, idx, R);
                    if (!r.Ok) return;
                    for (int k = 0; k < r.Reward.Fragments; k++) p.Fragments++;
                    c.Persist(); c.Sfx("runeword"); c.Toast($"의뢰 완료 — {RewardText(r.Reward)}", 3500); c.Rerender();
                });
                else Btn(row, "교체", p.QuestRerollUsed >= qc.RerollsPerVisit ? "이번 방문의 교체를 이미 썼습니다" : null, () => { if (Hideout.RerollQuest(p, idx, R)) { c.Persist(); c.Sfx("ui"); c.Rerender(); } });
            }
        }

        // ================= 시설 =================
        public static void Facilities(VisualElement body, HideoutCtx c)
        {
            var p = c.P; GoldLine(body, p);
            El.Text("hx-sub", body, "시설은 경제·편의·드랍 품질만 올린다 (캐릭터 능력치는 오르지 않는다). 심연 파편은 지하 2층 이상 보스, 지하 3층 이상 정예가 드랍.");
            foreach (var id in Hideout.FACILITY_IDS)
            {
                var f = Hideout.FACILITIES[id]; var lv = (int)Hideout.FacilityLevel(p, id); var cost = Hideout.FacilityUpgradeCost(p, id);
                var desc = (JArray)f["desc"];
                string D(int k) => k < desc.Count && desc[k].Type == JTokenType.String ? (string)desc[k] : "";
                var card = El.Div("hx-card", body);
                El.Text("hx-title", card, $"{(string)f["name"]} <color=#ffd84a>{new string('★', lv)}{new string('☆', Math.Max(0, 3 - lv))}</color>");
                El.Text("hint", card, $"현재: {(D(lv) != "" ? D(lv) : "기본")}{(cost != null ? $" → 다음: <b>{D(lv + 1)}</b>" : "")}");
                var row = El.Div("hx-row", card);
                if (cost != null) Btn(row, $"업그레이드 — {N(cost.Gold)} 골드 + 결정 {N(cost.Crystals)}", p.Gold < cost.Gold ? "골드 부족" : p.Crystals < cost.Crystals ? "심연 파편 부족" : null, () =>
                {
                    var r = Hideout.UpgradeFacility(p, id);
                    if (!r.Ok) { c.Toast(r.Reason, 2200); return; }
                    Resonance.ApplyMilestones(p); c.Persist(); c.Sfx("runeword"); c.Toast($"{(string)f["name"]} {N(Hideout.FacilityLevel(p, id))}단계", 2200); c.Rerender();
                });
                else El.Text("hint", row, "최고 단계");
            }
        }

        // ================= 암시장 =================
        static string gambleTab = "sealedChest", diceTier = "lesser";
        static readonly List<string> diceTray = new List<string>();
        static readonly Dictionary<string, string> OUT_NAMES = new Dictionary<string, string>
        {
            ["gold_s"] = "골드 (소)", ["gold_m"] = "골드 (중)", ["gold_l"] = "골드 (대)", ["magic"] = "마법 장비", ["rare"] = "레어 장비 (미감정)", ["rare2"] = "레어 장비 2개", ["runes"] = "석판", ["crystals"] = "심연 파편",
            ["jackpot"] = "★ 잭팟", ["unique"] = "★ 유니크", ["elite_max"] = "★ 정교 + 최대 각인 홈", ["plus1"] = "+1 순번", ["plus2"] = "+2 순번", ["plus3"] = "+3 순번", ["plus5"] = "★ +5 순번", ["fail"] = "꽝 (하급 석판 1개)",
            ["nothing"] = "무변화", ["reroll"] = "옵션 전체 재굴림", ["destroy"] = "파괴",
        };
        static void Odds(VisualElement parent, Profile p, string kind, double tier = 1)
        {
            var misses = p.Pity.Get(kind, 0); var pity = Gamble.PityOf(kind, p);
            var box = El.Div("odds", parent);
            foreach (var x in Gamble.OutcomeTable(kind, misses, p, tier))
            {
                var r = El.Div("odds-row" + (x.O.Jackpot == true ? " jp" : "") + (x.O.Id == "destroy" ? " bad" : ""), box);
                El.Text("", r, (OUT_NAMES.TryGetValue(x.O.Id, out var n) ? n : x.O.Id) + (kind == "corruption" && x.O.Jackpot == true ? " (각인 홈 +1 초과 / 주력 스킬 강화 옵션)" : ""));
                El.Text("", r, $"<b>{JsFmt.Fixed(x.Pct, 1)}%</b>");
            }
            var bar = El.Div("pity", parent);
            El.Text("", bar, $"천장 {N(misses)}/{N(pity.Start)}{(misses >= pity.Start ? " — <b><color=#ffd84a>잭팟 확률 상승 중</color></b>" : "")}");
            var pb = El.Div("pity-bar", bar); var fill = El.Div("pity-fill", pb); fill.style.width = Length.Percent((float)Math.Min(1, misses / pity.Start) * 100);
            if (kind == "sealedChest") El.Text("hint", parent, "잭팟 내용: 유니크 45% · 상급 석판 30% · 심연 파편 다발 25%");
        }
        static void AfterGamble(GambleResult res, HideoutCtx c, string title)
        {
            var p = c.P; c.Persist();
            if (res.Jackpot) c.Jackpot("잭팟!", res.Text); else c.Sfx("runeword");
            var eq = res.Items.OfType<EquipItem>().ToList();
            var stored = eq.Where(x => p.Stash.Add(x)).ToList();
            foreach (var x in eq) if (!stored.Contains(x)) { p.Gold += JsMath.Round(Hideout.SellPrice(x)); c.Toast($"창고가 가득 차 {Items.ItemDisplayName(x)}을(를) 팔았다", 2200); }
            c.Persist();
            if (stored.Count > 0) c.Layer.schedule.Execute(() => new IdentifyView(c.Layer, stored, c.Ctx, c.Sfx, c.Persist, c.Rerender, title, c.Jackpot)).StartingIn(res.Jackpot ? 900 : 200);
            else { c.Toast($"{title}: {res.Text}", 3000); c.Rerender(); }
        }
        public static Action<string> ShowTutorial = _ => { };
        public static Action<VisualElement, string> HelpButton = (_, __) => { };

        public static void GamblePanel(VisualElement body, HideoutCtx c)
        {
            var p = c.P; GoldLine(body, p);
            var tabs = El.Div("town-tabs", body);
            foreach (var k in Gamble.GAMBLE_KINDS)
            {
                var t = El.Text("town-tab" + (gambleTab == k ? " on" : ""), tabs, Gamble.GAMBLE_NAMES.Get(k), PickingMode.Position);
                var kk = k; t.RegisterCallback<ClickEvent>(_ => { gambleTab = kk; c.Sfx("ui"); c.Rerender(); });
            }
            var page = El.Div("gamble-page", body);
            HelpButton(tabs, "gamble_" + gambleTab);
            var tid = "gamble_" + gambleTab; body.schedule.Execute(() => ShowTutorial(tid));
            if (gambleTab == "sealedChest")
            {
                var chests = p.Stash.AllItems().OfType<ConsumableItem>().Where(x => x.Cid == "sealed_chest").ToList();
                El.Text("hx-sub", page, "판 중에 주운 봉인된 석관을 골드를 내고 연다. 석관은 가방 2×2 — 죽으면 잃는다 (안전 주머니에 넣으면 지킨다).");
                if (chests.Count == 0) El.Text("hint", page, "창고에 봉인된 석관이 없다.");
                foreach (var ch in chests.Take(4))
                {
                    var row = El.Div("hx-row", page); Chip(row, ch, c.Ctx);
                    var cost = Gamble.ChestOpenCost(ch.Tier ?? 1);
                    Btn(row, $"열기 — {N(cost)} 골드", p.Gold < cost ? "골드 부족" : null, () =>
                    {
                        var r = Gamble.OpenChest(p, ch, R);
                        if (!r.Ok) { c.Toast(r.Reason, 2200); return; }
                        p.Stash.Remove(ch.Uid);
                        AfterGamble(r, c, "봉인된 석관");
                    });
                }
                Odds(page, p, "sealedChest", chests.Count > 0 ? chests[0].Tier ?? 1 : 1);
            }
            else if (gambleTab == "gambler")
            {
                El.Text("hx-sub", page, "부위·무기 종류를 골라 미감정 장비를 산다. 가격은 부위와 최고 도달 층 기록에 따라 오른다.");
                var grid = El.Div("gambler-grid", page);
                var picks = GameData.WEAPON_TYPES.Select(kv => (kv.Value.Name, new GamblerPick { WeaponType = kv.Key }))
                    .Concat(new[] { "helm", "armor", "shield", "gloves" }.Select(s => (Slots.SLOT_NAMES.Get(s), new GamblerPick { Slot = s }))).ToList();
                foreach (var (name, pick) in picks)
                {
                    var price = Gamble.GamblerPrice(p, pick);
                    Btn(grid, $"{name}\n<color=#9a917e><size=11>{N(price)} 골드</size></color>", p.Gold < price ? "골드 부족" : null, () =>
                    {
                        var r = Gamble.DoGamble(p, pick, R);
                        if (!r.Ok) { c.Toast(r.Reason, 2200); return; }
                        AfterGamble(r, c, "암시장 상인");
                    });
                }
                Odds(page, p, "gambler");
            }
            else if (gambleTab == "runeDice")
            {
                El.Text("hx-sub", page, "같은 등급 석판 3개를 걸고 굴린다. 결과 = 셋 중 가장 높은 순번 + 점프 (최대 24번).");
                var tiers = El.Div("hx-row", page);
                foreach (var (t, n) in new[] { ("lesser", "하급"), ("middle", "중급"), ("greater", "상급") })
                {
                    var b = Btn(tiers, n, null, () => { diceTier = t; diceTray.Clear(); c.Rerender(); });
                    if (diceTier == t) b.AddToClassList("on");
                }
                var store = El.Div("rune-store small", page);
                foreach (var r in GameData.RUNES.Where(x => x.Tier == diceTier))
                {
                    var have = p.RuneStorage.Get(r.Id, 0) - diceTray.Count(x => x == r.Id);
                    var cell = El.Div("rune-cell" + (have > 0 ? "" : " empty"), store, PickingMode.Position);
                    El.Text("g", cell, r.Glyph); El.Text("nm", cell, r.Name); El.Text("cnt", cell, $"×{N(have)}");
                    var rid = r.Id; cell.RegisterCallback<ClickEvent>(_ => { if (have > 0 && diceTray.Count < 3) { diceTray.Add(rid); c.Sfx("ui"); c.Rerender(); } });
                }
                var tray = El.Div("hx-row", page);
                var tt = string.Join(", ", diceTray.Select(x => $"{GameData.GetRune(x).Glyph} {GameData.GetRune(x).Name}"));
                El.Text("", tray, $"걸 석판: {(tt != "" ? tt : "없음")} ({diceTray.Count}/3)");
                Btn(tray, "비우기", null, () => { diceTray.Clear(); c.Rerender(); });
                Btn(tray, "굴리기", diceTray.Count == 3 ? null : "석판 3개를 고르세요", () =>
                {
                    var r = Gamble.RollRuneDice(p, diceTray.ToList(), R);
                    diceTray.Clear();
                    if (!r.Ok) { c.Toast(r.Reason, 2200); return; }
                    AfterGamble(r, c, "석판 맞추기");
                });
                Odds(page, p, "runeDice");
            }
            else
            {
                El.Text("hx-sub", page, "가진 장비 하나를 저주를 새긴다. <b><color=#ff6060>20% 확률로 파괴</color></b>. 저주받은 장비는 대장간·재각인 불가. (창고·반입 장비에서 클릭해 선택)");
                var it = c.Selected();
                var row = El.Div("hx-row", page);
                if (it == null) El.Text("hint", row, "선택한 장비 없음");
                else
                {
                    Chip(row, it, c.Ctx);
                    Btn(row, "저주 각인하기", Gamble.CanCorrupt(it), () =>
                    {
                        var r = Gamble.Corrupt(p, it, R);
                        if (!r.Ok) { c.Toast(r.Reason, 2200); return; }
                        if (r.Destroyed == true) { RemoveOwned(p, it); c.Select(null); }
                        c.Persist();
                        if (r.Jackpot) c.Jackpot("저주 각인 잭팟!", r.Text);
                        else { c.Sfx(r.Destroyed == true ? "monsterDie" : "runeword"); c.Toast($"저주 각인: {r.Text}", 3000); }
                        c.Rerender();
                    });
                }
                Odds(page, p, "corruption");
            }
        }

        // ================= 감정사 =================
        public static void Appraiser(VisualElement body, HideoutCtx c)
        {
            var p = c.P; GoldLine(body, p); var RL = Relic.RELIC;
            El.Text("hx-sub", body, "판 중에 주운 <b>미확인 유물</b>을 단계별로 감정한다. 단계마다 <b>암시장에 지금 팔기</b>가 가능하다 — 매입가는 지금까지 드러난 정보로 정해진다.");
            var relics = p.Stash.AllItems().OfType<ConsumableItem>().Where(x => x.Cid == "relic").ToList();
            if (relics.Count == 0) El.Text("hint", body, "창고에 미확인 유물이 없다. 유물은 깊은 층일수록 자주, 좋은 것이 나온다. 죽으면 잃는다 — 안전 주머니에 넣으면 지킨다.");
            var steps = new[] { "연대 측정", "세부 감정", "최종 감정" };
            foreach (var it in relics.Take(5))
            {
                var card = El.Div("hx-card", body);
                var rv = Relic.Revealed(it);
                Chip(El.Div("hx-row", card), it, c.Ctx);
                El.Text("relic-steps", card, string.Join(" → ", steps.Select((t, k) => rv.Stage > k ? $"<color=#8fd88f>{k + 1}. {t}</color>" : rv.Stage == k ? $"<b><color=#ffe08a>{k + 1}. {t}</color></b>" : $"<color=#7a7268>{k + 1}. {t}</color>")));
                if (rv.GradeOdds != null && rv.Stage < 2)
                {
                    var bars = El.Div("relic-bars", card);
                    foreach (var kv in rv.GradeOdds)
                    {
                        var r = El.Div("relic-bar-row", bars);
                        El.Text("rb-name", r, RL.GradeNames.Get(kv.Key));
                        var rb = El.Div("rb", r); El.Div("rb-fill", rb).style.width = Length.Percent((float)kv.Value * 100);
                        El.Text("", r, $"<b>{N(JsMath.Round(kv.Value * 100))}%</b>");
                    }
                }
                if (rv.AuthenticChance != null && rv.Stage < 3) El.Text("relic-auth", card, $"진품일 확률 <b>{N(JsMath.Round(rv.AuthenticChance.Value * 100))}%</b>");
                var row = El.Div("hx-row", card);
                var cost = Relic.NextStageCost(it);
                if (cost != null) Btn(row, $"{steps[rv.Stage]} — {N(cost.Value)} 골드", p.Gold < cost ? "골드 부족" : null, () =>
                {
                    var r = Relic.AppraiseRelic(p, it, R);
                    if (!r.Ok) { c.Toast(r.Reason, 2200); return; }
                    c.Persist();
                    if (r.Jackpot == true) c.Jackpot("전설 유물!", r.RewardRune != null ? GameData.GetRune(r.RewardRune).Name + " 석판" : r.RewardItem is EquipItem ei ? ei.Name : "");
                    else { c.Sfx(Relic.FinalAuthentic(it) ? "dropRare" : "ui"); c.Toast(r.Text, 2600); }
                    c.Rerender();
                });
                Btn(row, $"암시장에 팔기 {N(Relic.BlackMarketPrice(it))} 골드", null, () =>
                {
                    p.Stash.Remove(it.Uid); var g = Relic.SellRelic(p, it); c.Persist(); c.Sfx("gold"); c.Toast($"암시장 매각 +{N(g)} 골드", 2200); c.Rerender();
                });
                if (Relic.FinalAuthentic(it)) Btn(row, $"박물관에 기증 (명성 +{N(Relic.DonationFame(it))})", null, () =>
                {
                    p.Stash.Remove(it.Uid); var d = Relic.Donate(p, it, Items.ItemDisplayName(it)); c.Persist(); c.Sfx("runeword");
                    c.Toast($"기증 완료 — 명성 +{N(d.Fame)}{(d.TierUp ? $" · 박물관이 「{Relic.MUSEUM.TierNames[Relic.MuseumTier(p)]}」(으)로 성장했다!" : "")}", 3200); c.Rerender();
                });
            }
            El.Text("town-sec", body, "감정 확률 <color=#9a917e><size=11>(모두 공개)</size></color>");
            var t2 = El.Div("odds", body);
            foreach (var kv in RL.AuthenticByGrade)
            {
                var r = El.Div("odds-row", t2);
                El.Text("", r, $"{RL.GradeNames.Get(kv.Key)}: 진품 · 진품 중 전설");
                El.Text("", r, $"<b>{N(JsMath.Round(kv.Value * 100))}% · {N(JsMath.Round(RL.JackpotIfAuthentic.Get(kv.Key, 0) * 100))}%</b>");
            }
            El.Text("pity", body, $"천장 {N(p.Pity.Get("relic", 0))}/{N(RL.Pity.Start)} — 진품이 연속으로 전설이 아니면 전설 확률이 오른다");
        }

        // ================= 박물관 =================
        public static void Museum(VisualElement body, HideoutCtx c)
        {
            var p = c.P; var M = Relic.MUSEUM;
            var tier = Relic.MuseumTier(p); var next = tier + 1 < M.Tiers.Count ? (double?)M.Tiers[tier + 1] : null;
            El.Text("museum-fame", body, $"명성 <b>{N(p.Museum.Fame)}</b> · 「{M.TierNames[tier]}」{(next != null ? $" <color=#9a917e>다음 단계 {N(next.Value)}</color>" : "")}");
            El.Text("hx-sub", body, $"현재 효과: 후원 재단 의뢰 골드 ×{N(Relic.MuseumEffect(p, "questRewardMul"))} · 보급관 재고 +{N(Relic.MuseumEffect(p, "vendorDepthBonus"))}층 · 전시 {N(Relic.MuseumEffect(p, "displaySlots"))}칸 <color=#9a917e>(능력치는 오르지 않는다)</color>");
            var sel = c.Selected();
            var row = El.Div("hx-row", body);
            if (sel != null)
            {
                Chip(row, sel, c.Ctx);
                Btn(row, $"기증 (명성 +{N(Relic.DonationFame(sel))}) — 돌려받을 수 없다", Relic.CanDonate(sel), () =>
                {
                    if (!RemoveOwned(p, sel)) return;
                    var d = Relic.Donate(p, sel, Items.ItemDisplayName(sel)); c.Select(null); c.Persist(); c.Sfx("runeword");
                    c.Toast($"기증 완료 — 명성 +{N(d.Fame)}{(d.TierUp ? " · 박물관 단계 상승!" : "")}", 3000); c.Rerender();
                });
                Btn(row, "전시하기 (돌려받기 가능)", p.Gallery.Count >= Relic.MuseumEffect(p, "displaySlots") ? "전시 칸이 가득 찼습니다" : null, () =>
                {
                    if (!RemoveOwned(p, sel)) return;
                    if (!Hideout.Exhibit(p, sel)) { p.Stash.Add(sel); return; }
                    c.Select(null); c.Persist(); c.Sfx("ui"); c.Rerender();
                });
            }
            else El.Text("hint", row, "창고·반입 장비에서 장비를 클릭해 선택하면 기증하거나 전시할 수 있다. 진품 유물은 감정사에서 기증한다.");
            El.Text("town-sec", body, $"전시 <color=#9a917e><size=11>({p.Gallery.Count}/{N(Relic.MuseumEffect(p, "displaySlots"))} — 전시 중엔 반입 불가)</size></color>");
            var slots = El.Div("gallery", body);
            for (int i = 0; i < p.Gallery.Count; i++)
            {
                var it = p.Gallery[i]; var idx = i;
                var s2 = El.Div("gal-slot full", slots);
                var img = new Image { image = ItemIcons.Texture(it), scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore }; img.style.width = 40; img.style.height = 40; s2.Add(img);
                El.Text("gal-name", s2, $"<color={LootModel.RarityCss(Items.ItemColorKey(it))}>{Items.ItemDisplayName(it)}</color>");
                Tip(s2, it, c.Ctx);
                Btn(s2, "돌려받기", null, () => { if (Hideout.Unexhibit(p, idx)) { c.Persist(); c.Rerender(); } else c.Toast("창고에 공간이 없습니다", 2200); });
            }
            if (p.Museum.Donations.Count > 0)
            {
                El.Text("town-sec", body, $"기증품 <color=#9a917e><size=11>({p.Museum.Donations.Count}점)</size></color>");
                var log0 = El.Div("jp-log", body);
                foreach (var d in p.Museum.Donations.Take(8)) El.Text("jp-row don", log0, $"{d.Name} <color=#9a917e>명성 +{N(d.Fame)}</color>");
            }
            El.Text("town-sec", body, "원정 기록");
            var r = p.Records; var st = p.Stats;
            var board = El.Div("stats-box", body);
            foreach (var (k, v) in new[] { ("최고 도달 층", $"지하 {N(st.MaxDepth)}층"), ("최고 가치 탈출", $"{N(r.BestExtractValue)} 골드"), ("대제사장 처치", N(st.BossKills)), ("탈출 / 사망", $"{N(st.Extracts)} / {N(st.Deaths)}") })
            { var rr = El.Div("stat-row", board); El.Text("k", rr, k); El.Text("v", rr, $"<b>{v}</b>"); }
            var log = El.Div("jp-log", body);
            if (r.Jackpots.Count == 0) El.Text("hint", log, "아직 잭팟 기록이 없다.");
            foreach (var j in r.Jackpots) El.Text("jp-row", log, $"★ {j.Text} <color=#9a917e>{DateTimeOffset.FromUnixTimeMilliseconds((long)j.At).LocalDateTime:yyyy. M. d.}</color>");
        }
    }
}
