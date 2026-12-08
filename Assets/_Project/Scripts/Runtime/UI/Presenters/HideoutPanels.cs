// web ui/HideoutPanels.ts: 베이스캠프 시설 — 보급관 · 수집가 · 후원 재단 의뢰 · 시설 · 암시장(4종) · 감정사 · 박물관.
// 화면 요소를 만들지 않고 문서(Doc)를 만든다 → TownView의 시설 패널 DocView가 그린다.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Runtime.UI
{
    public class HideoutCtx
    {
        public Profile P; public ItemCtx Ctx;
        public Action Rerender; public Func<EquipItem> Selected; public Action<EquipItem> Select;
        public Action<string, double> Toast; public Action<string> Sfx; public Action Persist;
        public Action<string, string> Jackpot;
        /// <summary>감정 연출 (장비, 제목, 끝나면)</summary>
        public Action<List<EquipItem>, string> Identify;
        /// <summary>sec초 뒤에 실행</summary>
        public Action<float, Action> Later;
    }

    public static class HideoutPanels
    {
        static Rng R => GlobalRng.Instance;
        static string N(double v) => JsFmt.Num(v);

        /// <summary>아이템 칩 (올리면 툴팁)</summary>
        public static ChipData Chip(Item item, ItemCtx ctx) => new ChipData
        {
            Icon = ItemArt.Texture(item), Text = $"<color={LootModel.RarityCss(Items.ItemColorKey(item))}>{Items.ItemDisplayName(item)}</color>{ItemArt.SocketDots(item)}",
            Hover = p => TooltipPresenter.Instance?.Show(ItemTooltip.Build(item, ctx), ItemTooltip.Icon(item, ctx), p), Leave = () => TooltipPresenter.Instance?.Hide(),
        };
        public static List<ChipData> Chips(ItemCtx ctx, params Item[] items) => items.Select(i => Chip(i, ctx)).ToList();
        public static BtnData Btn(string label, string why, Action fn) => new BtnData(label, fn, why);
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
        static void GoldLine(Doc d, Profile p) => d.T($"은행 골드 <b>{N(p.Gold)}</b> · 심연 파편 <b><color=#c8a0ff>{N(p.Crystals)}</color></b>", "Gold");

        // ================= 보급관 =================
        public static void Vendor(Doc d, HideoutCtx c)
        {
            var p = c.P; GoldLine(d, p);
            var lv = Hideout.VendorLevel(p); var rep = GameData.HIDEOUT.Vendor.Reputation;
            d.T($"평판 <b>{lv}</b>단계 · 누적 판매 {N(p.Vendor.SoldGold)}{(lv + 1 < rep.Count ? $" / 다음 {N(rep[lv + 1])}" : " (최고)")} <color=#9a917e>— 평판이 오르면 재고 품질 상승</color>", "Sub");
            d.T("재고 <color=#9a917e><size=11>(탈출할 때마다 갱신)</size></color>", "Section");
            if (p.Vendor.Stock.Count == 0) d.T("재고가 없다. 탈출하고 돌아오면 채워진다.", "Hint").Target = ".hx-list";
            for (int i = 0; i < p.Vendor.Stock.Count; i++)
            {
                var e = p.Vendor.Stock[i]; var idx = i;
                var row = d.Row(Chips(c.Ctx, e.Item), Btn($"{N(e.Price)} 골드", p.Gold < e.Price ? "골드 부족" : null, () =>
                {
                    var r = Hideout.BuyStock(p, idx);
                    if (!r.Ok) { c.Toast(r.Reason, 2200); return; }
                    c.Persist(); c.Sfx("gold"); c.Toast($"구매: {Items.ItemDisplayName(r.Item)}", 2200); c.Rerender();
                }));
                if (i == 0) row.Target = ".hx-list";
            }
            var cart = p.JunkCart;
            if (cart != null && cart.Offers.Any(o => o.Left > 0))
            {
                d.T($"고물상 수레 <color=#9a917e><size=11>— 판매가 ×{N((double)Salvage.SALVAGE["junkCart"]["premium"])}로 매입 (잠긴 것 제외)</size></color>", "Section");
                for (int oi = 0; oi < cart.Offers.Count; oi++)
                {
                    var o = cart.Offers[oi]; if (o.Left <= 0) continue; var oIdx = oi;
                    var card = d.Card();
                    var rn = o.Rarity == "normal" ? "일반" : o.Rarity == "magic" ? "마법" : "레어";
                    card.T($"{rn} {Slots.SLOT_NAMES.Get(o.Slot)} · 남은 {N(o.Left)}개", "Title");
                    var cands = p.Stash.AllItems().Where(x => Salvage.JunkMatch(o, x)).Take(4).Cast<EquipItem>().ToList();
                    if (cands.Count == 0) card.T("창고에 맞는 장비가 없다", "Hint");
                    foreach (var it in cands)
                        card.Row(Chips(c.Ctx, it), Btn($"{N(Salvage.JunkPrice(it))} 골드", null, () => { var g = Salvage.SellToCart(p, oIdx, it); if (g != null) { c.Persist(); c.Sfx("gold"); c.Toast($"고물상 수레에 판매 +{N(g.Value)} 골드", 2200); c.Rerender(); } }));
                }
            }
            d.T($"판매 <color=#9a917e><size=11>(창고·반입 장비에서 클릭해 선택, 또는 아이템 우클릭 › 판매 · 추정 가치의 {N(GameData.HIDEOUT.Vendor.SellPct)}%)</size></color>", "Section");
            var sel = c.Selected();
            if (sel == null) d.T("선택한 아이템 없음", "Hint");
            else d.Row(Chips(c.Ctx, sel), Btn($"판매 {N(Hideout.SellPrice(sel))} 골드", Items.SupplyBlock(sel, "sell"), () =>
            {
                if (!RemoveOwned(p, sel)) return;
                var g = Hideout.Sell(p, sel); c.Select(null); c.Persist(); c.Sfx("gold"); c.Toast($"판매 +{N(g)} 골드", 2200); c.Rerender();
            }));
        }

        // ================= 수집가 =================
        static readonly Dictionary<string, string> COL_NAMES = new Dictionary<string, string> { ["gold"] = "골드", ["crystals"] = "심연 파편", ["runes"] = "중급 석판", ["socketBase"] = "최대 각인 홈 우수 베이스", ["scrap"] = "고철" };
        public static void Collector(Doc d, HideoutCtx c)
        {
            var p = c.P; GoldLine(d, p);
            d.T("귀환할 때마다 요청이 2건으로 채워진다. 납품하면 큰 보상.", "Sub");
            if (p.Collector.Count == 0) d.T("지금은 요청이 없다.", "Hint");
            for (int i = 0; i < p.Collector.Count; i++)
            {
                var r = p.Collector[i]; var idx = i;
                var card = d.Card();
                card.T(Hideout.DescribeRequest(r), "Title");
                var spec = r.Type == "bulk" ? (JObject)Salvage.SALVAGE["bulk"]["reward"] : GameData.HIDEOUT.Collector.Types.First(t => t.Type == r.Type).Reward;
                card.T("보상: " + SpecText(spec, COL_NAMES), "Hint");
                if (r.Type == "bulk")
                {
                    var cands = Salvage.BulkCandidates(p, r);
                    card.Row(cands.Select(it => Chip(it, c.Ctx)).ToList(), Btn($"자동 납품 ({cands.Count}/{N(r.Count ?? 0)})", cands.Count < (r.Count ?? 0) ? "창고에 맞는 장비가 부족합니다 (잠긴 것 제외)" : null, () =>
                    {
                        var res = Hideout.FulfillRequest(p, idx, R);
                        if (!res.Ok) { c.Toast(res.Reason, 2200); return; }
                        c.Persist(); c.Sfx("runeword"); c.Toast($"납품 완료 — {RewardText(res.Reward)}", 3500); c.Rerender();
                    }));
                    continue;
                }
                var match = r.Type == "runes" ? null : p.Stash.AllItems().OfType<EquipItem>().FirstOrDefault(x => x.Locked != true && Hideout.RequestMatches(r, x));
                var can = r.Type == "runes" ? p.RuneStorage.Get(r.Rune, 0) >= (r.Count ?? 0) : match != null;
                card.Row(match != null ? Chips(c.Ctx, match) : null, Btn("납품", can ? null : "창고에 맞는 물건이 없습니다", () =>
                {
                    if (match != null) p.Stash.Remove(match.Uid);
                    var res = Hideout.FulfillRequest(p, idx, R, match);
                    if (!res.Ok) { if (match != null) p.Stash.Add(match); c.Toast(res.Reason, 2200); return; }
                    c.Persist(); c.Sfx("runeword"); c.Toast($"납품 완료 — {RewardText(res.Reward)}", 3500); c.Rerender();
                }));
            }
        }

        // ================= 후원 재단 의뢰 =================
        static readonly Dictionary<string, string> Q_NAMES = new Dictionary<string, string> { ["gold"] = "골드", ["crystals"] = "심연 파편", ["runes"] = "중급 석판", ["fragments"] = "해독 노트" };
        public static void Quests(Doc d, HideoutCtx c)
        {
            var p = c.P; GoldLine(d, p); var qc = GameData.HIDEOUT.Quests;
            d.T($"의뢰 3개 동시 진행 · 완료하면 보상 받고 새 의뢰 · 방문당 교체 {N(qc.RerollsPerVisit)}회 (남은 {N(qc.RerollsPerVisit - p.QuestRerollUsed)})", "Sub");
            for (int i = 0; i < p.Quests.Count; i++)
            {
                var q = p.Quests[i]; var idx = i;
                var card = d.Card(q.Done ? "Done" : "Normal");
                card.T((q.Done ? "✔ " : "") + Hideout.DescribeQuest(q), "Title");
                card.T("보상: " + SpecText(qc.Types.First(t => t.Type == q.Type).Reward, Q_NAMES), "Hint");
                if (q.Done) card.Btns(Btn("보상 받기", null, () =>
                {
                    var r = Hideout.ClaimQuest(p, idx, R);
                    if (!r.Ok) return;
                    for (int k = 0; k < r.Reward.Fragments; k++) p.Fragments++;
                    c.Persist(); c.Sfx("runeword"); c.Toast($"의뢰 완료 — {RewardText(r.Reward)}", 3500); c.Rerender();
                }));
                else card.Btns(Btn("교체", p.QuestRerollUsed >= qc.RerollsPerVisit ? "이번 방문의 교체를 이미 썼습니다" : null, () => { if (Hideout.RerollQuest(p, idx, R)) { c.Persist(); c.Sfx("ui"); c.Rerender(); } }));
            }
        }

        // ================= 시설 =================
        public static void Facilities(Doc d, HideoutCtx c)
        {
            var p = c.P; GoldLine(d, p);
            d.T("시설은 경제·편의·드랍 품질만 올린다 (캐릭터 능력치는 오르지 않는다). 심연 파편은 지하 2층 이상 보스, 지하 3층 이상 정예가 드랍.", "Sub");
            foreach (var id in Hideout.FACILITY_IDS)
            {
                var f = Hideout.FACILITIES[id]; var lv = (int)Hideout.FacilityLevel(p, id); var cost = Hideout.FacilityUpgradeCost(p, id);
                var desc = (JArray)f["desc"];
                string D(int k) => k < desc.Count && desc[k].Type == JTokenType.String ? (string)desc[k] : "";
                var card = d.Card();
                card.T($"{(string)f["name"]} <color=#ffd84a>{new string('★', lv)}{new string('☆', Math.Max(0, 3 - lv))}</color>", "Title");
                card.T($"현재: {(D(lv) != "" ? D(lv) : "기본")}{(cost != null ? $" → 다음: <b>{D(lv + 1)}</b>" : "")}", "Hint");
                if (cost != null) card.Btns(Btn($"업그레이드 — {N(cost.Gold)} 골드 + 결정 {N(cost.Crystals)}", p.Gold < cost.Gold ? "골드 부족" : p.Crystals < cost.Crystals ? "심연 파편 부족" : null, () =>
                {
                    var r = Hideout.UpgradeFacility(p, id);
                    if (!r.Ok) { c.Toast(r.Reason, 2200); return; }
                    Resonance.ApplyMilestones(p); c.Persist(); c.Sfx("runeword"); c.Toast($"{(string)f["name"]} {N(Hideout.FacilityLevel(p, id))}단계", 2200); c.Rerender();
                }));
                else card.T("최고 단계", "Hint");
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
        static void Odds(Doc d, Profile p, string kind, double tier = 1)
        {
            var misses = p.Pity.Get(kind, 0); var pity = Gamble.PityOf(kind, p);
            foreach (var x in Gamble.OutcomeTable(kind, misses, p, tier))
                d.Kv((OUT_NAMES.TryGetValue(x.O.Id, out var n) ? n : x.O.Id) + (kind == "corruption" && x.O.Jackpot == true ? " (각인 홈 +1 초과 / 주력 스킬 강화 옵션)" : ""), $"<b>{JsFmt.Fixed(x.Pct, 1)}%</b>",
                    x.O.Jackpot == true ? "Jp" : x.O.Id == "destroy" ? "Bad" : "Odds");
            d.Bar($"천장 {N(misses)}/{N(pity.Start)}{(misses >= pity.Start ? " — <b><color=#ffd84a>잭팟 확률 상승 중</color></b>" : "")}", (float)Math.Min(1, misses / pity.Start)).Target = ".pity";
            if (kind == "sealedChest") d.T("잭팟 내용: 유니크 45% · 상급 석판 30% · 심연 파편 다발 25%", "Hint");
        }
        static void AfterGamble(GambleResult res, HideoutCtx c, string title)
        {
            var p = c.P; c.Persist();
            if (res.Jackpot) c.Jackpot("잭팟!", res.Text); else c.Sfx("runeword");
            var eq = res.Items.OfType<EquipItem>().ToList();
            var stored = eq.Where(x => p.Stash.Add(x)).ToList();
            foreach (var x in eq) if (!stored.Contains(x)) { p.Gold += JsMath.Round(Hideout.SellPrice(x)); c.Toast($"창고가 가득 차 {Items.ItemDisplayName(x)}을(를) 팔았다", 2200); }
            c.Persist();
            if (stored.Count > 0) c.Later(res.Jackpot ? 0.9f : 0.2f, () => c.Identify(stored, title));
            else { c.Toast($"{title}: {res.Text}", 3000); c.Rerender(); }
        }
        /// <summary>시설 탭의 튜토리얼 id (암시장은 하위 탭마다)</summary>
        public static string GambleTutorial => "gamble_" + gambleTab;

        public static void GamblePanel(Doc d, HideoutCtx c)
        {
            var p = c.P; GoldLine(d, p);
            d.Tabs(Gamble.GAMBLE_KINDS.Select(k => new BtnData(Gamble.GAMBLE_NAMES.Get(k), () => { gambleTab = k; c.Sfx("ui"); c.Rerender(); TutorialsPresenter.Show(GambleTutorial); }) { On = gambleTab == k }).ToList());
            if (gambleTab == "sealedChest")
            {
                var chests = p.Stash.AllItems().OfType<ConsumableItem>().Where(x => x.Cid == "sealed_chest").ToList();
                d.T("판 중에 주운 봉인된 석관을 골드를 내고 연다. 석관은 가방 2×2 — 죽으면 잃는다 (안전 주머니에 넣으면 지킨다).", "Sub").Target = ".gamble-page";
                if (chests.Count == 0) d.T("창고에 봉인된 석관이 없다.", "Hint");
                foreach (var ch in chests.Take(4))
                {
                    var cost = Gamble.ChestOpenCost(ch.Tier ?? 1);
                    d.Row(Chips(c.Ctx, ch), Btn($"열기 — {N(cost)} 골드", p.Gold < cost ? "골드 부족" : null, () =>
                    {
                        var r = Gamble.OpenChest(p, ch, R);
                        if (!r.Ok) { c.Toast(r.Reason, 2200); return; }
                        p.Stash.Remove(ch.Uid);
                        AfterGamble(r, c, "봉인된 석관");
                    }));
                }
                Odds(d, p, "sealedChest", chests.Count > 0 ? chests[0].Tier ?? 1 : 1);
            }
            else if (gambleTab == "gambler")
            {
                d.T("부위·무기 종류를 골라 미감정 장비를 산다. 가격은 부위와 최고 도달 층 기록에 따라 오른다.", "Sub").Target = ".gamble-page";
                var picks = GameData.WEAPON_TYPES.Select(kv => (kv.Value.Name, new GamblerPick { WeaponType = kv.Key }))
                    .Concat(new[] { "helm", "armor", "shield", "gloves" }.Select(s => (Slots.SLOT_NAMES.Get(s), new GamblerPick { Slot = s }))).ToList();
                d.Grid(picks.Select(x =>
                {
                    var (name, pick) = x; var price = Gamble.GamblerPrice(p, pick);
                    return new CellData { Button = Btn($"{name}\n<color=#9a917e><size=11>{N(price)} 골드</size></color>", p.Gold < price ? "골드 부족" : null, () =>
                    {
                        var r = Gamble.DoGamble(p, pick, R);
                        if (!r.Ok) { c.Toast(r.Reason, 2200); return; }
                        AfterGamble(r, c, "암시장 상인");
                    }), State = "Button" };
                }).ToList(), "Buttons");
                Odds(d, p, "gambler");
            }
            else if (gambleTab == "runeDice")
            {
                d.T("같은 등급 석판 3개를 걸고 굴린다. 결과 = 셋 중 가장 높은 순번 + 점프 (최대 24번).", "Sub").Target = ".gamble-page";
                d.Btns(new[] { ("lesser", "하급"), ("middle", "중급"), ("greater", "상급") }.Select(x => new BtnData(x.Item2, () => { diceTier = x.Item1; diceTray.Clear(); c.Rerender(); }) { On = diceTier == x.Item1 }).ToArray());
                d.Grid(GameData.RUNES.Where(x => x.Tier == diceTier).Select(r =>
                {
                    var have = p.RuneStorage.Get(r.Id, 0) - diceTray.Count(x => x == r.Id);
                    return new CellData { Glyph = r.Glyph, Name = r.Name, Count = $"×{N(have)}", State = have > 0 ? "Normal" : "Empty",
                        Click = () => { if (have > 0 && diceTray.Count < 3) { diceTray.Add(r.Id); c.Sfx("ui"); c.Rerender(); } } };
                }).ToList(), "Runes");
                var tt = string.Join(", ", diceTray.Select(x => $"{GameData.GetRune(x).Glyph} {GameData.GetRune(x).Name}"));
                d.Row(null, Btn("비우기", null, () => { diceTray.Clear(); c.Rerender(); }), Btn("굴리기", diceTray.Count == 3 ? null : "석판 3개를 고르세요", () =>
                {
                    var r = Gamble.RollRuneDice(p, diceTray.ToList(), R);
                    diceTray.Clear();
                    if (!r.Ok) { c.Toast(r.Reason, 2200); return; }
                    AfterGamble(r, c, "석판 맞추기");
                })).Text = $"걸 석판: {(tt != "" ? tt : "없음")} ({diceTray.Count}/3)";
                Odds(d, p, "runeDice");
            }
            else
            {
                d.T("가진 장비 하나를 저주를 새긴다. <b><color=#ff6060>20% 확률로 파괴</color></b>. 저주받은 장비는 대장간·재각인 불가. (창고·반입 장비에서 클릭해 선택)", "Sub").Target = ".gamble-page";
                var it = c.Selected();
                if (it == null) d.T("선택한 장비 없음", "Hint");
                else d.Row(Chips(c.Ctx, it), Btn("저주 각인하기", Gamble.CanCorrupt(it), () =>
                {
                    var r = Gamble.Corrupt(p, it, R);
                    if (!r.Ok) { c.Toast(r.Reason, 2200); return; }
                    if (r.Destroyed == true) { RemoveOwned(p, it); c.Select(null); }
                    c.Persist();
                    if (r.Jackpot) c.Jackpot("저주 각인 잭팟!", r.Text);
                    else { c.Sfx(r.Destroyed == true ? "monsterDie" : "runeword"); c.Toast($"저주 각인: {r.Text}", 3000); }
                    c.Rerender();
                }));
                Odds(d, p, "corruption");
            }
        }

        // ================= 감정사 =================
        public static void Appraiser(Doc d, HideoutCtx c)
        {
            var p = c.P; GoldLine(d, p); var RL = Relic.RELIC;
            d.T("판 중에 주운 <b>미확인 유물</b>을 단계별로 감정한다. 단계마다 <b>암시장에 지금 팔기</b>가 가능하다 — 매입가는 지금까지 드러난 정보로 정해진다.", "Sub");
            var relics = p.Stash.AllItems().OfType<ConsumableItem>().Where(x => x.Cid == "relic").ToList();
            if (relics.Count == 0) d.T("창고에 미확인 유물이 없다. 유물은 깊은 층일수록 자주, 좋은 것이 나온다. 죽으면 잃는다 — 안전 주머니에 넣으면 지킨다.", "Hint");
            var steps = new[] { "연대 측정", "세부 감정", "최종 감정" };
            foreach (var it in relics.Take(5))
            {
                var card = d.Card();
                var rv = Relic.Revealed(it);
                card.Row(Chips(c.Ctx, it));
                card.T(string.Join(" → ", steps.Select((t, k) => rv.Stage > k ? $"<color=#8fd88f>{k + 1}. {t}</color>" : rv.Stage == k ? $"<b><color=#ffe08a>{k + 1}. {t}</color></b>" : $"<color=#7a7268>{k + 1}. {t}</color>")), "Body");
                if (rv.GradeOdds != null && rv.Stage < 2)
                    foreach (var kv in rv.GradeOdds) card.Bar(RL.GradeNames.Get(kv.Key), (float)kv.Value, $"<b>{N(JsMath.Round(kv.Value * 100))}%</b>");
                if (rv.AuthenticChance != null && rv.Stage < 3) card.T($"진품일 확률 <b>{N(JsMath.Round(rv.AuthenticChance.Value * 100))}%</b>", "Body");
                var btns = new List<BtnData>();
                var cost = Relic.NextStageCost(it);
                if (cost != null) btns.Add(Btn($"{steps[rv.Stage]} — {N(cost.Value)} 골드", p.Gold < cost ? "골드 부족" : null, () =>
                {
                    var r = Relic.AppraiseRelic(p, it, R);
                    if (!r.Ok) { c.Toast(r.Reason, 2200); return; }
                    c.Persist();
                    if (r.Jackpot == true) c.Jackpot("전설 유물!", r.RewardRune != null ? GameData.GetRune(r.RewardRune).Name + " 석판" : r.RewardItem is EquipItem ei ? ei.Name : "");
                    else { c.Sfx(Relic.FinalAuthentic(it) ? "dropRare" : "ui"); c.Toast(r.Text, 2600); }
                    c.Rerender();
                }));
                btns.Add(Btn($"암시장에 팔기 {N(Relic.BlackMarketPrice(it))} 골드", null, () =>
                {
                    p.Stash.Remove(it.Uid); var g = Relic.SellRelic(p, it); c.Persist(); c.Sfx("gold"); c.Toast($"암시장 매각 +{N(g)} 골드", 2200); c.Rerender();
                }));
                if (Relic.FinalAuthentic(it)) btns.Add(Btn($"박물관에 기증 (명성 +{N(Relic.DonationFame(it))})", null, () =>
                {
                    p.Stash.Remove(it.Uid); var dn = Relic.Donate(p, it, Items.ItemDisplayName(it)); c.Persist(); c.Sfx("runeword");
                    c.Toast($"기증 완료 — 명성 +{N(dn.Fame)}{(dn.TierUp ? $" · 박물관이 「{Relic.MUSEUM.TierNames[Relic.MuseumTier(p)]}」(으)로 성장했다!" : "")}", 3200); c.Rerender();
                }));
                card.Btns(btns.ToArray());
            }
            d.T("감정 확률 <color=#9a917e><size=11>(모두 공개)</size></color>", "Section");
            foreach (var kv in RL.AuthenticByGrade)
                d.Kv($"{RL.GradeNames.Get(kv.Key)}: 진품 · 진품 중 전설", $"<b>{N(JsMath.Round(kv.Value * 100))}% · {N(JsMath.Round(RL.JackpotIfAuthentic.Get(kv.Key, 0) * 100))}%</b>", "Odds");
            d.T($"천장 {N(p.Pity.Get("relic", 0))}/{N(RL.Pity.Start)} — 진품이 연속으로 전설이 아니면 전설 확률이 오른다", "Note").Target = ".pity";
        }

        // ================= 박물관 =================
        public static void Museum(Doc d, HideoutCtx c)
        {
            var p = c.P; var M = Relic.MUSEUM;
            var tier = Relic.MuseumTier(p); var next = tier + 1 < M.Tiers.Count ? (double?)M.Tiers[tier + 1] : null;
            d.T($"명성 <b>{N(p.Museum.Fame)}</b> · 「{M.TierNames[tier]}」{(next != null ? $" <color=#9a917e>다음 단계 {N(next.Value)}</color>" : "")}", "Gold");
            d.T($"현재 효과: 후원 재단 의뢰 골드 ×{N(Relic.MuseumEffect(p, "questRewardMul"))} · 보급관 재고 +{N(Relic.MuseumEffect(p, "vendorDepthBonus"))}층 · 전시 {N(Relic.MuseumEffect(p, "displaySlots"))}칸 <color=#9a917e>(능력치는 오르지 않는다)</color>", "Sub");
            var sel = c.Selected();
            if (sel != null)
                d.Row(Chips(c.Ctx, sel),
                    Btn($"기증 (명성 +{N(Relic.DonationFame(sel))}) — 돌려받을 수 없다", Relic.CanDonate(sel), () =>
                    {
                        if (!RemoveOwned(p, sel)) return;
                        var dn = Relic.Donate(p, sel, Items.ItemDisplayName(sel)); c.Select(null); c.Persist(); c.Sfx("runeword");
                        c.Toast($"기증 완료 — 명성 +{N(dn.Fame)}{(dn.TierUp ? " · 박물관 단계 상승!" : "")}", 3000); c.Rerender();
                    }),
                    Btn("전시하기 (돌려받기 가능)", p.Gallery.Count >= Relic.MuseumEffect(p, "displaySlots") ? "전시 칸이 가득 찼습니다" : null, () =>
                    {
                        if (!RemoveOwned(p, sel)) return;
                        if (!Hideout.Exhibit(p, sel)) { p.Stash.Add(sel); return; }
                        c.Select(null); c.Persist(); c.Sfx("ui"); c.Rerender();
                    }));
            else d.T("창고·반입 장비에서 장비를 클릭해 선택하면 기증하거나 전시할 수 있다. 진품 유물은 감정사에서 기증한다.", "Hint");
            d.T($"전시 <color=#9a917e><size=11>({p.Gallery.Count}/{N(Relic.MuseumEffect(p, "displaySlots"))} — 전시 중엔 반입 불가)</size></color>", "Section");
            var cells = new List<CellData>();
            for (int i = 0; i < p.Gallery.Count; i++)
            {
                var it = p.Gallery[i]; var idx = i;
                cells.Add(new CellData { Icon = ItemArt.Texture(it), Name = $"<color={LootModel.RarityCss(Items.ItemColorKey(it))}>{Items.ItemDisplayName(it)}</color>", State = "Full",
                    Hover = q => TooltipPresenter.Instance?.Show(ItemTooltip.Build(it, c.Ctx), ItemTooltip.Icon(it, c.Ctx), q), Leave = () => TooltipPresenter.Instance?.Hide(),
                    Button = Btn("돌려받기", null, () => { if (Hideout.Unexhibit(p, idx)) { c.Persist(); c.Rerender(); } else c.Toast("창고에 공간이 없습니다", 2200); }) });
            }
            if (cells.Count > 0) d.Grid(cells, "Gallery");
            if (p.Museum.Donations.Count > 0)
            {
                d.T($"기증품 <color=#9a917e><size=11>({p.Museum.Donations.Count}점)</size></color>", "Section");
                foreach (var dn in p.Museum.Donations.Take(8)) d.T($"{dn.Name} <color=#9a917e>명성 +{N(dn.Fame)}</color>", "Log");
            }
            d.T("원정 기록", "Section");
            var r = p.Records; var st = p.Stats;
            foreach (var (k, v) in new[] { ("최고 도달 층", $"지하 {N(st.MaxDepth)}층"), ("최고 가치 탈출", $"{N(r.BestExtractValue)} 골드"), ("대제사장 처치", N(st.BossKills)), ("탈출 / 사망", $"{N(st.Extracts)} / {N(st.Deaths)}") })
                d.Kv(k, $"<b>{v}</b>");
            if (r.Jackpots.Count == 0) d.T("아직 잭팟 기록이 없다.", "Hint");
            foreach (var j in r.Jackpots) d.T($"★ {j.Text} <color=#9a917e>{DateTimeOffset.FromUnixTimeMilliseconds((long)j.At).LocalDateTime:yyyy. M. d.}</color>", "Log");
        }
    }
}
