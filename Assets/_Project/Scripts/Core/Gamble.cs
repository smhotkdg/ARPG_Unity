// gamble.ts — 도박 4종: 봉인된 석관 · 암시장 상인 · 석판 맞추기 · 저주 각인. 모든 확률은 OutcomeTable로 공개.
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class Outcome
    {
        public string Id; public double Weight; public bool? Jackpot;
        public double[] Gold; public string Rarity; public double? Count, Runes; public string Tier; public double[] Crystals;
        public string Quality; public bool? MaxSockets; public double? Jump; public bool? Fail;
    }
    public class PityCfg { public double Start, Step, MaxBonus; }
    public class OutcomeRow { public Outcome O; public double Pct; }
    public class GambleResult
    {
        public bool Ok; public string Reason;
        public Outcome Outcome; public bool Jackpot;
        public List<Item> Items = new List<Item>(); public List<string> Runes = new List<string>();
        public double Gold, Crystals; public string Text; public bool? Destroyed;
        public static GambleResult FailWith(string r) => new GambleResult { Ok = false, Reason = r };
    }
    /// <summary>암시장 상인 선택: Slot(무기 외 부위) 또는 WeaponType</summary>
    public class GamblerPick { public string Slot, WeaponType; }

    public static class Gamble
    {
        public static string[] GAMBLE_KINDS = { "sealedChest", "gambler", "runeDice", "corruption" };
        public static JsDict<string> GAMBLE_NAMES = new JsDict<string> { ["sealedChest"] = "봉인된 석관", ["gambler"] = "암시장 상인", ["runeDice"] = "석판 맞추기", ["corruption"] = "저주 각인", ["relic"] = "진품 감정" };
        static JObject G => Items.GAMBLE;

        public static PityCfg PityOf(string kind, Profile p = null)
        {
            var b = Json.To<PityCfg>(G[kind]["pity"]);
            if (kind == "runeDice" && p != null) b.Start = Hideout.FacilityEffect(p, "altar", "dicePityStart");
            return b;
        }
        /// <summary>천장 보너스: 잭팟 가중치에 더해지는 값</summary>
        public static double PityBonus(string kind, double misses, Profile p = null)
        {
            var q = PityOf(kind, p);
            return Math.Min(q.MaxBonus, Math.Max(0, misses - q.Start + 1) * q.Step);
        }
        /// <summary>결과표 + 확률(%) — 천장 반영. 잭팟이 여러 개면 보너스를 가중치 비율로 나눈다</summary>
        public static List<OutcomeRow> OutcomeTable(string kind, double misses = 0, Profile p = null, double tier = 1)
        {
            var raw = Json.To<List<Outcome>>(kind == "sealedChest" ? G["sealedChest"]["outcomes"][JsFmt.Num(tier)] : G[kind]["outcomes"]);
            var bonus = PityBonus(kind, misses, p);
            var jw = raw.Where(o => o.Jackpot == true).Aggregate(0.0, (s, o) => s + o.Weight);
            var ws = raw.Select(o => o.Weight + (o.Jackpot == true && jw > 0 ? (bonus * o.Weight) / jw : 0)).ToList();
            var total = ws.Aggregate(0.0, (a, b) => a + b);
            return raw.Select((o, i) => new OutcomeRow { O = o, Pct = (ws[i] / total) * 100 }).ToList();
        }
        public static Outcome RollOutcome(Rng rng, string kind, double misses = 0, Profile p = null, double tier = 1)
        {
            var t = OutcomeTable(kind, misses, p, tier);
            return t[int.Parse(rng.Weighted(t.Select((x, i) => (i.ToString(), x.Pct))))].O;
        }
        /// <summary>천장 갱신 + 잭팟 기록</summary>
        static void SettlePity(Profile p, string kind, bool jackpot, string text)
        {
            p.Pity[kind] = jackpot ? 0 : p.Pity.Get(kind, 0) + 1;
            if (jackpot)
            {
                p.Records.Jackpots.Insert(0, new JackpotRecord { Kind = kind, Text = text, At = JsClock.Now() });
                p.Records.Jackpots = JsList.Slice(p.Records.Jackpots, 0, 10);
            }
        }
        /// <summary>깊이 기록에 따른 생성 깊이 (도박 보상 품질)</summary>
        static double GenDepth(Profile p) => Math.Max(1, p.Stats.MaxDepth);
        static string RuneOfTier(Rng rng, string tier) => rng.Pick(GameData.RUNES.Where(r => r.Tier == tier).ToList()).Id;

        // ---------- 1. 봉인된 석관 ----------
        public static double ChestOpenCost(double tier) => (double)G["sealedChest"]["openCost"][JsFmt.Num(tier)];
        public static GambleResult OpenChest(Profile p, ConsumableItem chest, Rng rng)
        {
            var tier = chest.Tier ?? 1;
            var cost = ChestOpenCost(tier);
            if (p.Gold < cost) return GambleResult.FailWith($"골드가 부족합니다 ({JsFmt.Num(cost)})");
            p.Gold -= cost;
            var misses = p.Pity.Get("sealedChest", 0);
            var o = RollOutcome(rng, "sealedChest", misses, p, tier);
            var res = new GambleResult { Ok = true, Outcome = o, Jackpot = o.Jackpot == true, Text = "" };
            if (o.Jackpot == true)
            {
                var js = Json.To<List<Outcome>>(G["sealedChest"]["jackpots"]);
                o = js[int.Parse(rng.Weighted(js.Select((j, i) => (i.ToString(), j.Weight))))];
            }
            Grant(p, o, rng, res);
            SettlePity(p, "sealedChest", res.Jackpot, $"{tier}등급 봉인된 석관 — {res.Text}");
            return res;
        }
        static bool T(double? v) => v != null && v.Value != 0 && !double.IsNaN(v.Value);
        /// <summary>결과 지급: 골드·아이템·석판·결정</summary>
        static void Grant(Profile p, Outcome o, Rng rng, GambleResult res)
        {
            var parts = new List<string>();
            if (o.Gold != null) { var g = rng.Int(o.Gold[0], o.Gold[1]); p.Gold += g; res.Gold += g; parts.Add($"{JsFmt.Num(g)} 골드"); }
            if (o.Crystals != null) { var c = rng.Int(o.Crystals[0], o.Crystals[1]); p.Crystals += c; res.Crystals += c; parts.Add($"심연 파편 {JsFmt.Num(c)}"); }
            if (T(o.Runes))
            {
                for (int i = 0; i < o.Runes; i++) res.Runes.Add(RuneOfTier(rng, o.Tier ?? "lesser"));
                Save.AddRunes(p, res.Runes);
                parts.Add(string.Join(", ", res.Runes.Select(r => $"{GameData.GetRune(r).Name} 석판")));
            }
            if (!string.IsNullOrEmpty(o.Rarity))
            {
                for (int i = 0; i < (o.Count ?? 1); i++) res.Items.Add(Items.GenerateItem(rng, new GenOptions { Rarity = o.Rarity, Depth = GenDepth(p), Unidentified = true }));
                parts.Add(string.Join(", ", res.Items.Select(it => it is EquipItem e ? e.Name : "")));
            }
            res.Text = string.Join(" · ", parts);
        }

        // ---------- 2. 암시장 상인 ----------
        public static double GamblerPrice(Profile p, GamblerPick pick)
        {
            var g = G["gambler"];
            var b = pick.WeaponType != null ? (double)g["price"]["weapon"] : (double)g["price"][pick.Slot];
            var price = JsMath.Round(b * (1 + (double)g["depthMul"] * (GenDepth(p) - 1)));
            var off = pick.WeaponType != null ? WeaponCodex.GambleDiscountPct(p) : 0;   // u0.17.0 무기 도감 50
            return off > 0 ? JsMath.Round(price * (1 - off / 100)) : price;
        }
        public static GambleResult DoGamble(Profile p, GamblerPick pick, Rng rng)
        {
            var price = GamblerPrice(p, pick);
            if (p.Gold < price) return GambleResult.FailWith($"골드가 부족합니다 ({JsFmt.Num(price)})");
            p.Gold -= price;
            var bases = GameData.BASES.Where(b => (pick.WeaponType != null ? b.WeaponType == pick.WeaponType : b.Slot == pick.Slot) && WeaponForms.TierAllowed(b.Tier, GenDepth(p))).ToList();   // u0.17.0 단계는 깊이까지
            var o = RollOutcome(rng, "gambler", p.Pity.Get("gambler", 0), p);
            var res = new GambleResult { Ok = true, Outcome = o, Jackpot = o.Jackpot == true, Text = "" };
            EquipItem it;
            var uniques = GameData.UNIQUES.Where(u => bases.Any(b => b.Id == u.Base) && (u.MinDepth ?? 1) <= GenDepth(p)).ToList();
            if (o.Id == "unique" && uniques.Count > 0)
            {
                var u = rng.Pick(uniques);
                it = Items.CreateItem(u.Base, "unique"); it.UniqueId = u.Id; it.Name = u.Name; it.Quality = Items.RollQuality(rng);
            }
            else if (o.Id == "elite_max" || o.Id == "unique")
            {
                it = Items.CreateItem(rng.Pick(bases).Id, "normal"); it.Quality = "elite"; it.Sockets = Items.MaxSocketsFor(it);
            }
            else it = Items.GenerateItem(rng, new GenOptions { Rarity = o.Rarity, BaseId = rng.Pick(bases).Id, Depth = GenDepth(p), Unidentified = true });
            if (string.IsNullOrEmpty(it.MainSkill) && !string.IsNullOrEmpty(GameData.GetBase(it.BaseId).WeaponType))
                it.MainSkill = rng.Weighted(WeaponForms.MainsOf(GameData.GetBase(it.BaseId)));
            res.Items.Add(it);
            WeaponCodex.Discover(p, it);   // u0.17.0 무기 도감
            res.Text = it.Unid == true ? $"미감정 {(it.Rarity == "rare" ? "레어" : "")} {GameData.GetBase(it.BaseId).Name}" : it.Name;
            SettlePity(p, "gambler", res.Jackpot, $"암시장 상인 — {(!string.IsNullOrEmpty(it.UniqueId) ? it.Name : $"정교한 {GameData.GetBase(it.BaseId).Name} (각인 홈 {it.Sockets})")}");
            return res;
        }

        // ---------- 3. 석판 맞추기 ----------
        /// <summary>같은 등급 석판 3개 → 가장 높은 순번 + 점프 (최대 24). 꽝이면 하급 석판 1개</summary>
        public static GambleResult RollRuneDice(Profile p, List<string> runes, Rng rng)
        {
            if (runes.Count != 3) return GambleResult.FailWith("석판 3개가 필요합니다");
            var tier = GameData.GetRune(runes[0]).Tier;
            if (!runes.All(r => GameData.GetRune(r).Tier == tier)) return GambleResult.FailWith("같은 등급 석판 3개여야 합니다");
            var need = new JsDict<double>();
            foreach (var r in runes) need[r] = need.Get(r, 0) + 1;
            foreach (var k in need.KeysInOrder()) if (p.RuneStorage.Get(k, 0) < need[k]) return GambleResult.FailWith("석판 보관함에 석판이 부족합니다");
            foreach (var r in runes) Save.TakeRune(p, r);
            var o = RollOutcome(rng, "runeDice", p.Pity.Get("runeDice", 0), p);
            var res = new GambleResult { Ok = true, Outcome = o, Jackpot = o.Jackpot == true, Text = "" };
            var top = runes.Select(r => GameData.GetRune(r).Order).Max();
            var result = o.Fail == true ? RuneOfTier(rng, "lesser") : GameData.RUNES.First(r => r.Order == Math.Min(24, top + (o.Jump ?? 1))).Id;
            Save.AddRunes(p, new[] { result });
            res.Runes.Add(result);
            string J() => o.Jump == null ? "undefined" : JsFmt.Num(o.Jump.Value);
            res.Text = o.Fail == true ? $"꽝 — {GameData.GetRune(result).Name} 석판" : $"{GameData.GetRune(result).Name} 석판 (+{J()})";
            SettlePity(p, "runeDice", res.Jackpot, $"석판 맞추기 — {GameData.GetRune(result).Name} 석판 (+{J()})");
            return res;
        }

        // ---------- 4. 저주 각인 ----------
        public static string CanCorrupt(EquipItem item)
        {
            if (item.Supply == true) return "보급품은 도박 대상이 될 수 없습니다";
            if (item.Corrupted == true) return "이미 저주받은 장비입니다";
            if (item.Unid == true) return "먼저 감정해야 합니다";
            return null;
        }
        /// <summary>저주 각인: 잭팟(각인 홈 +1 초과 허용 / 주력 스킬 강화 옵션) · 무변화 · 옵션 재굴림 · 파괴</summary>
        public static GambleResult Corrupt(Profile p, EquipItem item, Rng rng)
        {
            var why = CanCorrupt(item); if (why != null) return GambleResult.FailWith(why);
            var o = RollOutcome(rng, "corruption", p.Pity.Get("corruption", 0), p);
            var res = new GambleResult { Ok = true, Outcome = o, Jackpot = o.Jackpot == true, Text = "" };
            res.Items.Add(item);
            if (o.Id == "jackpot")
            {
                if (item.Rarity == "normal" && string.IsNullOrEmpty(item.Runeword)) { item.Sockets++; res.Text = $"각인 홈 +1 ({item.Sockets}개 — 최대치 초과)"; }
                else
                {
                    var skill = item.MainSkill ?? rng.Pick(GameData.CARDS.Where(c => c.Kind == "num").ToList()).Skill;
                    var card = rng.Pick(GameData.CARDS.Where(c => c.Kind == "num" && c.Skill == skill).ToList());
                    item.SkillMod = new SkillModRoll { Card = card.Id, Stacks = 2 };
                    res.Text = $"스킬 강화 옵션: {card.Text} ×2";
                }
            }
            else if (o.Id == "reroll")
            {
                if (item.Rarity == "magic" || item.Rarity == "rare") { Items.RollAffixes(rng, item, item.Rarity); res.Text = "옵션이 전부 다시 굴려졌다"; }
                else if (!string.IsNullOrEmpty(item.Runeword)) { Runewords.RollRunewordValues(item, rng); res.Text = "고대 주문 수치가 다시 굴려졌다"; }
                else if (item.Rarity == "normal") { item.Sockets = (int)rng.Int(0, Items.MaxSocketsFor(item)); res.Text = $"각인 홈 {item.Sockets}개로 다시 굴려졌다"; }
                else res.Text = "유니크는 흔들리지 않았다";
            }
            else if (o.Id == "destroy") { res.Destroyed = true; res.Text = "파괴되었다"; }
            else res.Text = "아무 일도 일어나지 않았다";
            if (res.Destroyed != true) item.Corrupted = true;
            SettlePity(p, "corruption", res.Jackpot, $"저주 각인 — {item.Name}: {res.Text}");
            return res;
        }

        /// <summary>미감정 장비 감정 (감정사 단계 반영)</summary>
        public static EquipItem Appraise(Profile p, EquipItem item)
        {
            if (item.Unid != true) return item;
            return Items.IdentifyItem(item, Hideout.FacilityEffect(p, "appraiser", "rareMinLines"), Hideout.FacilityEffect(p, "appraiser", "skillModBonus"));
        }
    }
}
