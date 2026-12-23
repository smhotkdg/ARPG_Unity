// items.ts — 아이템 생성 · 드랍 테이블 · 가치 · 직렬화
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class GenOptions
    {
        public string Rarity, BaseId, MinRarity, Quality;
        public double? Depth, MagicFind, UniqueFind;
        public List<string> SmartSkills;
        /// <summary>레어를 미감정으로 (드랍·암시장 상인). 감정은 IdentifyItem</summary>
        public bool Unidentified;
        /// <summary>u0.17.0 보스 드랍 (무기 T4가 깊이와 상관없이 나온다)</summary>
        public bool Boss;
    }
    public class SkillModResult { public string Card; public double Stacks; public bool Smart; }

    /// <summary>드랍 1개: type = item | rune | gold | fragment | globe | consumable | crystal</summary>
    public class Drop
    {
        public string Type;
        public Item Item;
        public double? Amount;
        public static Drop Of(string type, Item item = null, double? amount = null) => new Drop { Type = type, Item = item, Amount = amount };
    }
    public class DropContext
    {
        public double? MagicFind, GoldFind, Depth, UniqueFind, ItemQuantity;
        public List<string> SmartSkills;
        public bool Unidentified;
    }

    public static class Items
    {
        [KeepOnReload, ResetOnPlay(1)] static int uidCounter = 1;
        public static int NextUid() => uidCounter++;
        /// <summary>테스트용: uid 카운터 되돌리기</summary>
        public static void ResetUid(int next = 1) => uidCounter = next;
        public static string[] RARITIES = { "normal", "magic", "rare", "set", "unique" };   // u0.21.0 set (가중치가 0이면 빠진다)

        public static JObject GAMBLE = Db.Raw("gamble");

        public static EquipItem CreateItem(string baseId, string rarity = "normal", int sockets = 0)
        {
            var b = GameData.GetBase(baseId);
            return new EquipItem { Uid = NextUid(), BaseId = baseId, Rarity = rarity, Name = b.Name, Sockets = sockets };
        }
        public static RuneItem CreateRune(string runeId) => new RuneItem { Uid = NextUid(), RuneId = runeId };
        public static ConsumableItem CreateConsumable(string cid, double? tier = null)
        {
            var it = new ConsumableItem { Uid = NextUid(), Cid = cid };
            if (tier != null && tier.Value != 0 && !double.IsNaN(tier.Value)) it.Tier = (int)tier.Value;
            return it;
        }

        /// <summary>등급 가중치 — 깊이별 표. 매직 발견은 마법 이상, 유니크 발견은 유니크 가중치에 곱해진다</summary>
        public static JsDict<double> RarityWeights(double depth = 1, double magicFind = 0, double uniqueFind = 0)
        {
            var b = GameData.GetDepth(depth).Rarity;
            var mf = 1 + Math.Max(0, magicFind) / 100;
            var uf = 1 + Math.Max(0, uniqueFind) / 100;
            var o = new JsDict<double> { ["normal"] = b.Get("normal"), ["magic"] = b.Get("magic") * mf, ["rare"] = b.Get("rare") * mf, ["unique"] = b.Get("unique") * mf * uf };
            // u0.21.0 세트: 데이터에 가중치가 있고 이 깊이에 조각이 있을 때만 (골든 고정 데이터에는 없다 → 결과·RNG 그대로)
            var sw = b.Get("set", 0) * mf;
            if (sw > 0 && Sets.Pool(depth).Count > 0) o["set"] = sw;
            return o;
        }
        public static string RollRarity(Rng rng, double depth = 1, double magicFind = 0, string min = "normal", double uniqueFind = 0)
        {
            var w = RarityWeights(depth, magicFind, uniqueFind);
            var minIdx = Array.IndexOf(RARITIES, min ?? "normal");
            var entries = RARITIES.Where((r, i) => i >= minIdx && w.ContainsKey(r)).Select(r => new KeyValuePair<string, double>(r, w[r]));
            return rng.Weighted(entries);
        }

        /// <summary>일반 아이템 각인 홈 수: chance 확률로 min~maxSockets (베이스 최대치 이내)</summary>
        public static int RollSockets(Rng rng, double maxSockets)
        {
            var s = GameData.DROPTABLES.Socket;
            if (maxSockets < s.Min || !rng.Chance(s.Chance)) return 0;
            return (int)rng.Int(s.Min, maxSockets);
        }

        static List<AffixDef> PickAffixes(Rng rng, string baseId, double count, double maxPerType)
        {
            var s = GameData.GetBase(baseId).Slot;
            var pool = GameData.AFFIXES.Where(a => a.Slots == null || a.Slots.Contains(s)).ToList();
            var best = new List<AffixDef>();
            for (int attempt = 0; attempt < 8 && best.Count < count; attempt++)
            {
                var chosen = new List<AffixDef>();
                foreach (var a in rng.Shuffle(new List<AffixDef>(pool)))
                {
                    if (chosen.Count >= count) break;
                    if (chosen.Count(c => c.Type == a.Type) >= maxPerType) continue;
                    if (chosen.Any(c => c.Stat == a.Stat)) continue;
                    chosen.Add(a);
                }
                if (chosen.Count > best.Count) best = chosen;
            }
            return best;
        }

        /// <summary>스킬 전용 옵션 굴림: smartChance 확률로 현재 주력·보유 스킬의 수치형 카드, 아니면 전체 수치형 카드에서</summary>
        public static SkillModResult RollSkillMod(Rng rng, List<string> smartSkills = null)
        {
            smartSkills ??= new List<string>();
            var nums = GameData.CARDS.Where(c => c.Kind == "num" && GameData.GetSkill(c.Skill).Hidden != true).ToList();
            var smartPool = nums.Where(c => smartSkills.Contains(c.Skill)).ToList();
            var smart = smartPool.Count > 0 && rng.Chance(GameData.SKILL_MOD.SmartChance);
            var c = rng.Pick(smart ? smartPool : nums);
            return new SkillModResult { Card = c.Id, Stacks = rng.Int(GameData.SKILL_MOD.Stacks[0], GameData.SKILL_MOD.Stacks[1]), Smart = smart };
        }
        static void AssignMainSkill(Rng rng, EquipItem it)
        {
            var t = GameData.GetBase(it.BaseId).WeaponType;
            if (!string.IsNullOrEmpty(t)) it.MainSkill = Weapons.RollMainSkill(rng, t, null, it.BaseId);
        }

        /// <summary>베이스 품질 굴림 (items.json qualities 가중치)</summary>
        public static string RollQuality(Rng rng)
        {
            var w = new JsDict<double>();
            foreach (var q in GameData.QUALITIES) w[q.Id] = q.Chance;
            return rng.Weighted(w);
        }
        /// <summary>이 아이템의 최대 각인 홈 (베이스 + 품질 보너스)</summary>
        public static int MaxSocketsFor(EquipItem item) => (int)(GameData.GetBase(item.BaseId).MaxSockets + GameData.GetQuality(item.Quality).SocketBonus);

        /// <summary>이 깊이에서 나올 수 있는 유니크 (minDepth 이상만)</summary>
        public static List<UniqueDef> UniquePool(double depth = 1) => GameData.UNIQUES.Where(u => (u.MinDepth ?? 1) <= depth && u.Relic != true).ToList();
        /// <summary>u0.16.0 유물 (연쇄 무기·반지) — 일반 유니크 풀에서는 빠진다</summary>
        public static List<UniqueDef> RelicPool(double depth = 1) => GameData.UNIQUES.Where(u => u.Relic == true && (u.MinDepth ?? 1) <= depth).ToList();
        public static bool IsRelic(EquipItem it) => it?.UniqueId != null && GameData.UNIQUES.Any(u => u.Id == it.UniqueId && u.Relic == true);
        /// <summary>유물 하나 만들기 (등급 = unique, 표시 = 유물)</summary>
        public static EquipItem CreateRelic(Rng rng, double depth, string id = null)
        {
            var pool = RelicPool(depth); if (pool.Count == 0) return null;
            var u = id != null ? pool.FirstOrDefault(x => x.Id == id) ?? GameData.GetUnique(id) : rng.Pick(pool);
            var it = CreateItem(u.Base, "unique");
            it.UniqueId = u.Id; it.Name = u.Name; it.Quality = RollQuality(rng);
            AssignMainSkill(rng, it);
            return it;
        }

        public static EquipItem GenerateItem(Rng rng, GenOptions opts = null)
        {
            opts ??= new GenOptions();
            var depth = opts.Depth ?? 1;
            var rarity = opts.Rarity ?? RollRarity(rng, depth, opts.MagicFind ?? 0, opts.MinRarity ?? "normal", opts.UniqueFind ?? 0);
            var quality = opts.Quality ?? RollQuality(rng);
            if (rarity == "set")
            {
                var sp = rng.Pick(Sets.Pool(depth));
                var st = Sets.CreatePiece(rng, sp, quality);
                AssignMainSkill(rng, st);
                RollAncient(rng, st, depth);
                return st;
            }
            if (rarity == "unique")
            {
                var u = rng.Pick(UniquePool(depth));
                var it0 = CreateItem(u.Base, "unique");
                it0.UniqueId = u.Id; it0.Name = u.Name; it0.Quality = quality;
                AssignMainSkill(rng, it0);
                RollUnique(rng, it0, depth);
                return it0;
            }
            var b = opts.BaseId != null ? GameData.GetBase(opts.BaseId) : WeaponForms.PickBase(rng, depth, opts.Boss);
            var it = CreateItem(b.Id, rarity);
            it.Quality = quality;
            if (depth > 1 && GameData.GetDepth(depth).AffixMul is double amv && amv > 1) it.Ilvl = depth;   // u0.21.0
            AssignMainSkill(rng, it);
            if (rarity == "normal")
            {
                it.Sockets = RollSockets(rng, Math.Min(MaxSocketsFor(it), GameData.GetDepth(depth).MaxSockets));
                return it;
            }
            if (rarity == "rare")
            {
                // 레어: 옵션은 시드로 정해 두고 감정할 때 공개 (같은 시드 = 같은 결과)
                it.Seed = rng.Int(1, Math.Pow(2, 31) - 2);
                it.HintSkills = opts.SmartSkills;
                if (opts.Unidentified) { it.Unid = true; it.Name = $"미감정 레어 {b.Name}"; return it; }
                IdentifyItem(it);
                return it;
            }
            RollAffixes(rng, it, rarity, 0);
            return it;
        }

        // ---------- u0.21.0 같은 이름, 다른 수치 ----------
        /// <summary>굴림·고대의가 켜져 있는가 (sets.json ancient — 골든 고정 데이터에는 없어 RNG를 쓰지 않는다)</summary>
        public static bool RollsOn => Db.TryRaw("sets")?["ancient"] != null;
        /// <summary>유니크 효과 하나가 굴림 대상인가: 발동·변환·부여가 아니고 3 이상인 수치</summary>
        static bool Rollable(Effect e) => e.Proc == null && e.Convert == null && e.Grant == null && Math.Abs(e.Value) >= 3;
        static double Spread => (double?)Db.TryRaw("sets")?["ancient"]?["uniqueSpread"] ?? 0.15;
        /// <summary>유니크 효과 굴림(±spread)과 고대의 판정</summary>
        public static void RollUnique(Rng rng, EquipItem it, double depth)
        {
            if (!RollsOn || string.IsNullOrEmpty(it.UniqueId)) return;
            it.URolls = GameData.GetUnique(it.UniqueId).Effects.Select(e => Rollable(e) ? Math.Round(rng.Next(), 3) : 0.5).ToList();
            RollAncient(rng, it, depth);
        }
        static void RollAncient(Rng rng, EquipItem it, double depth)
        {
            if (!RollsOn) return;
            if (rng.Chance(Ancient.Chance(depth))) { it.Ancient = true; it.Name = "고대의 " + it.Name; }
        }
        /// <summary>유니크 효과: 굴림(URolls 0~1 → 기준값 × (1 − spread ~ 1 + spread)) × 고대의 배율. 굴림이 없으면(옛 세이브) 기준값 그대로</summary>
        public static List<Effect> UniqueEffects(EquipItem it)
        {
            var defs = GameData.GetUnique(it.UniqueId).Effects;
            if (it.URolls == null && it.Ancient != true) return defs;
            var sp = Spread; var mul = it.Ancient == true ? Ancient.Mul : 1;
            var outL = new List<Effect>();
            for (int i = 0; i < defs.Count; i++)
            {
                var e = defs[i];
                if (!Rollable(e)) { outL.Add(e); continue; }
                var r = it.URolls != null && i < it.URolls.Count ? it.URolls[i] : 0.5;
                var c = new Effect(e.Stat, JsMath.Round(e.Value * (1 - sp + 2 * sp * r) * mul));
                outL.Add(c);
            }
            return outL;
        }
        /// <summary>유니크 효과 하나의 가능한 범위 (툴팁)</summary>
        public static (double lo, double hi)? UniqueRange(EquipItem it, int i)
        {
            if (it.URolls == null) return null;
            var e = GameData.GetUnique(it.UniqueId).Effects[i]; if (!Rollable(e)) return null;
            var sp = Spread; var mul = it.Ancient == true ? Ancient.Mul : 1;
            return (JsMath.Round(e.Value * (1 - sp) * mul), JsMath.Round(e.Value * (1 + sp) * mul));
        }

        /// <summary>마법·레어 옵션 굴림 (기존 옵션은 지운다). minLines: 레어 최소 줄 수(감정사)</summary>
        public static void RollAffixes(Rng rng, EquipItem it, string rarity, double minLines = 0, double skillModBonus = 0)
        {
            var b = GameData.GetBase(it.BaseId);
            var range = GameData.DROPTABLES.AffixCount[rarity];
            double lo = range[0], hi = range[1];
            var n = rng.Int(Math.Min(hi, Math.Max(lo, minLines)), hi);
            var affs = PickAffixes(rng, b.Id, n, rarity == "magic" ? 1 : 3);
            // u0.21.0 깊은 층 장비는 옵션 상한이 올라간다 (굴림 횟수는 같다 — 범위만 넓어짐)
            var am = it.Ilvl != null ? GameData.GetDepth(it.Ilvl.Value).AffixMul ?? 1 : 1;
            it.Affixes = affs.Select(a => new AffixRoll { AffixId = a.Id, Stat = a.Stat, Value = rng.Int(a.Min, am > 1 && a.Max >= 3 ? Math.Round(a.Max * am) : a.Max) }).ToList();
            it.SkillMod = null; it.SkillMod2 = null;
            var sm = GameData.SKILL_MOD;
            if (sm.Rarities.Contains(rarity) && rng.Chance(Math.Min(1, sm.Chance + skillModBonus)))
            {
                var r1 = RollSkillMod(rng, it.HintSkills);
                it.SkillMod = new SkillModRoll { Card = r1.Card, Stacks = r1.Stacks };
                // v0.12.0 반지의 정체성: 스킬 전용 옵션 2줄까지 (같은 확률로 한 번 더)
                if (b.Slot == "ring" && sm.RingLines == 2 && rng.Chance(Math.Min(1, sm.Chance + skillModBonus)))
                {
                    var s2 = RollSkillMod(rng, it.HintSkills);
                    if (s2.Card != r1.Card) it.SkillMod2 = new SkillModRoll { Card = s2.Card, Stacks = s2.Stacks };
                }
            }
            if (rarity == "magic")
            {
                var pre = affs.FirstOrDefault(a => a.Type == "prefix"); var suf = affs.FirstOrDefault(a => a.Type == "suffix");
                it.Name = string.Join(" ", new[] { suf?.Name, pre?.Name, b.Name }.Where(x => !string.IsNullOrEmpty(x)));
            }
            else
            {
                it.Name = $"{rng.Pick(GameData.RARE_NAMES.First)}의 {rng.Pick(GameData.RARE_NAMES.Second)}";
            }
        }

        /// <summary>감정: 시드로 레어 옵션을 결정적으로 굴린다 (감정사 단계에 따라 최소 줄 수·스킬 옵션 확률 상승)</summary>
        public static EquipItem IdentifyItem(EquipItem it, double minLines = 0, double skillModBonus = 0)
        {
            var r = new Rng(it.Seed ?? 1);
            RollAffixes(r, it, "rare", minLines, skillModBonus);
            it.Unid = false;
            return it;
        }
        /// <summary>감정 결과의 '좋음' 판정 (연출 강도용)</summary>
        public static string IdentifyQuality(EquipItem it)
        {
            var maxed = it.Affixes.Count(a => { var d = GameData.AFFIXES.FirstOrDefault(x => x.Id == a.AffixId); return d != null && a.Value >= d.Max; });
            if (it.Affixes.Count >= 6 || maxed >= 2 || (it.SkillMod != null && it.SkillMod.Stacks >= 2)) return "great";
            if (it.SkillMod != null || maxed >= 1 || it.Affixes.Count >= 5) return "good";
            return "normal";
        }

        /// <summary>효과가 구현된 석판인가 (드랍·합성 풀 기준)</summary>
        public static bool RuneImplemented(string id) { var r = GameData.GetRune(id); return r.Weapon.Count > 0 || r.Armor.Count > 0; }

        /// <summary>깊이별 석판 등급 가중치 중, 효과가 구현된 석판이 하나라도 있는 등급만</summary>
        public static JsDict<double> RuneTierWeights(double depth = 1)
        {
            var outD = new JsDict<double>();
            foreach (var kv in GameData.GetDepth(depth).RuneTierWeights)
                if (kv.Value > 0 && GameData.RUNES.Any(r => r.Tier == kv.Key && RuneImplemented(r.Id))) outD[kv.Key] = kv.Value;
            return outD;
        }
        /// <summary>봉인된 석관 등급 (깊이별 가중치, 마지막 행이 더 깊은 곳에도)</summary>
        public static int RollChestTier(Rng rng, double depth = 1)
        {
            var rows = (JArray)GAMBLE["sealedChest"]["tierByDepth"];
            var row = (JObject)rows[(int)Math.Min(depth, rows.Count) - 1];
            return (int)double.Parse(rng.Weighted(JWeights(row)), System.Globalization.CultureInfo.InvariantCulture);
        }
        /// <summary>JSON 객체 { 키: 가중치 } → JS 키 순서의 가중치 목록</summary>
        public static JsDict<double> JWeights(JObject o)
        {
            var d = new JsDict<double>();
            foreach (var p in o.Properties()) d[p.Name] = p.Value.Type == JTokenType.Null ? double.NaN : (double)p.Value;
            return d;
        }
        /// <summary>깊이에 맞는 석판 1개: 등급을 먼저 고르고, 등급 안에서 runeWeights(없으면 1)로</summary>
        public static string RollRune(Rng rng, double depth = 1)
        {
            var tier = rng.Weighted(RuneTierWeights(depth));
            var pool = GameData.RUNES.Where(r => r.Tier == tier && RuneImplemented(r.Id));
            var w = new JsDict<double>();
            foreach (var r in pool) w[r.Id] = GameData.DROPTABLES.RuneWeights.ContainsKey(r.Id) ? GameData.DROPTABLES.RuneWeights[r.Id] : 1;
            return rng.Weighted(w);
        }

        public static List<Drop> RollDrops(Rng rng, string category, DropContext ctx = null)
        {
            ctx ??= new DropContext();
            var c = GameData.DROPTABLES.Categories[category];
            var depth = ctx.Depth ?? 1;
            var dc = GameData.GetDepth(depth);
            var outL = new List<Drop>();
            EquipItem Gen(string minRarity = null) => GenerateItem(rng, new GenOptions { Depth = depth, MagicFind = ctx.MagicFind, UniqueFind = ctx.UniqueFind, MinRarity = minRarity, SmartSkills = ctx.SmartSkills, Unidentified = ctx.Unidentified, Boss = category == "boss" });
            if (rng.Chance(c.ItemChance))
                for (int i = 0; i < c.ItemCount; i++) outL.Add(Drop.Of("item", Gen(i == 0 ? c.MinRarity : null)));
            // 아이템 수량: 추가 아이템 1개 확률 = 기본 아이템 확률 × 수량%
            if ((ctx.ItemQuantity ?? 0) > 0 && rng.Chance(Math.Min(1, c.ItemChance * (ctx.ItemQuantity.Value / 100)))) outL.Add(Drop.Of("item", Gen()));
            if (c.GuaranteedRunes != null) foreach (var r in c.GuaranteedRunes) outL.Add(Drop.Of("rune", CreateRune(r)));
            if (c.ExtraLesserRunes != null && c.ExtraLesserRunes.Value != 0) { for (int i = 0; i < c.ExtraLesserRunes; i++) outL.Add(Drop.Of("rune", CreateRune(RollRune(rng, depth)))); }
            else if (rng.Chance(c.RuneChance)) outL.Add(Drop.Of("rune", CreateRune(RollRune(rng, depth))));
            if (rng.Chance(c.GoldChance))
            {
                var amount = JsMath.Round(rng.Int(c.Gold[0], c.Gold[1]) * dc.GoldMul * (1 + (ctx.GoldFind ?? 0) / 100));
                outL.Add(Drop.Of("gold", amount: amount));
            }
            if (c.FragmentChance > 0 && rng.Chance(Math.Min(1, c.FragmentChance * dc.FragmentMul))) outL.Add(Drop.Of("fragment"));
            if (c.HealthGlobeChance != null && c.HealthGlobeChance.Value != 0 && rng.Chance(c.HealthGlobeChance.Value * dc.HealthGlobeMul)) outL.Add(Drop.Of("globe"));
            // v0.7.0: 현장 감정 키트 · 봉인된 석관 · 심연 파편
            if (rng.Chance(GameData.HIDEOUT.IdentifyScroll.DropChance.Get(category, 0))) outL.Add(Drop.Of("consumable", CreateConsumable("identify_scroll")));
            var chestChance = GAMBLE["sealedChest"]["dropChance"][category]?.Value<double>() ?? 0;
            if (chestChance != 0 && rng.Chance(chestChance)) outL.Add(Drop.Of("consumable", CreateConsumable("sealed_chest", RollChestTier(rng, depth))));
            if (rng.Chance(Relic.RelicDropChance(category, depth))) outL.Add(Drop.Of("consumable", Relic.CreateRelic(rng, depth)));
            var cr = GameData.HIDEOUT.Crystals;
            var deep = Math.Max(0, depth - 3) * cr.PerDepth;
            if (category == "boss" && depth >= cr.BossMinDepth) outL.Add(Drop.Of("crystal", amount: JsMath.Round(rng.Int(cr.BossAmount[0], cr.BossAmount[1]) + deep)));
            if (category == "elite" && depth >= cr.EliteMinDepth && rng.Chance(cr.EliteChance)) outL.Add(Drop.Of("crystal", amount: JsMath.Round(rng.Int(cr.EliteAmount[0], cr.EliteAmount[1]) + deep)));
            return outL;
        }

        public static EconomyCfg.ConsumableDef ConsumableDef(string cid) => GameData.ECONOMY.Consumables.Get(cid);

        // ---------- 유물 (u0.9.0 U4b 수정 2) ----------
        // TS는 relic.ts를 import해야 items.ts의 유물 이름·가치·드랍 훅이 켜졌다(숨은 의존: import 순서·누락에 따라 결과가 바뀜).
        // Unity는 훅을 없애고 Relic을 직접 부른다. 게임 본편은 원래 항상 켜진 상태였으므로 결과는 같다.
        static string RelicName(ConsumableItem c) => Relic.RelicName(c);
        static double RelicValue(ConsumableItem it) => it.Relic.Stage >= 3 && Relic.FinalJackpot(it) ? Relic.RELIC.JackpotValue : Relic.BlackMarketPrice(it);

        /// <summary>아이템 표시 색 키</summary>
        public static string ItemColorKey(Item item)
        {
            if (item is RuneItem) return "rune";
            if (item is ConsumableItem) return "consumable";
            var e = (EquipItem)item;
            if (!string.IsNullOrEmpty(e.Runeword)) return "runeword";
            if (e.Rarity == "normal") return e.Sockets > 0 ? "socket" : "normal";
            if (e.Rarity == "unique" && IsRelic(e)) return "relic";   // u0.16.0
            if (e.Rarity == "set") return "set";   // u0.21.0
            return e.Rarity;
        }

        public static (int w, int h) ItemSize(Item item)
        {
            if (item is RuneItem) return (1, 1);
            if (item is ConsumableItem c) { if (c.Relic != null) return (c.Relic.Size, c.Relic.Size); var d = ConsumableDef(c.Cid); return (d.W, d.H); }
            var b = GameData.GetBase(((EquipItem)item).BaseId);
            return (b.W, b.H);
        }

        /// <summary>v0.17.0 기본 보급품인가</summary>
        public static bool IsSupply(Item item) => item is EquipItem e && e.Supply == true;
        public const string SUPPLY_REASON = "보급품 — 가치 없음 · 판매·분해·납품·기증 불가";
        static Dictionary<string, string> SupplyMsgs = new Dictionary<string, string>
        {
            ["sell"] = "보급품은 팔 수 없습니다 (가치 없음)", ["salvage"] = "보급품은 분해할 수 없습니다", ["deliver"] = "보급품은 납품할 수 없습니다",
            ["donate"] = "보급품은 기증할 수 없습니다", ["gamble"] = "보급품은 도박 대상이 될 수 없습니다", ["socket"] = "보급품에는 석판을 박을 수 없습니다 (석판 낭비 방지)",
            ["stash"] = "보급품은 창고에 둘 수 없습니다 (반입 장비 칸·원정 가방에만)", ["smith"] = "보급품은 대장간에서 다룰 수 없습니다",
        };
        /// <summary>보급품이면 막는 이유</summary>
        public static string SupplyBlock(Item item, string what) => !IsSupply(item) ? null : SupplyMsgs.TryGetValue(what, out var m) ? m : null;

        /// <summary>v0.17.0 옛 세이브의 기본 보급품 판별</summary>
        public static bool LooksLikeSupply(Item it)
        {
            if (!(it is EquipItem e) || e.Supply == true) return false;
            return GameData.ECONOMY.BasicKit.Contains(e.BaseId) && e.Rarity == "normal" && (e.Quality == "crude" || e.Quality == "normal" || string.IsNullOrEmpty(e.Quality))
                && e.Affixes.Count == 0 && e.Sockets == 0 && e.Socketed.Count == 0 && e.SkillMod == null && e.Unid != true && string.IsNullOrEmpty(e.Runeword) && e.Corrupted != true && string.IsNullOrEmpty(e.UniqueId);
        }

        public static string ItemDisplayName(Item item)
        {
            if (item is RuneItem r) return $"{GameData.RUNES.First(x => x.Id == r.RuneId).Name} 석판";
            if (item is ConsumableItem c) return c.Relic != null ? RelicName(c) : c.Tier != null && c.Tier != 0 ? $"{ConsumableDef(c.Cid).Name} ({c.Tier}등급)" : ConsumableDef(c.Cid).Name;
            var e = (EquipItem)item;
            var q = GameData.GetQuality(e.Quality).Name;
            var base0 = !string.IsNullOrEmpty(q) ? $"{q} {e.Name}" : e.Name;
            var b = e.Supply == true ? $"보급품 {base0}" : base0;
            return !string.IsNullOrEmpty(e.MainSkill) ? $"{b} [{GameData.GetSkill(e.MainSkill).Name}]" : b;
        }

        public static JsDict<string> RARITY_NAMES = new JsDict<string> { ["normal"] = "일반", ["magic"] = "마법", ["rare"] = "레어", ["unique"] = "유니크", ["set"] = "세트", ["relic"] = "유물", ["runeword"] = "고대 주문", ["socket"] = "각인 홈", ["rune"] = "석판" };

        // ---------- 가치 (골드 환산) ----------
        public static double RuneValue(string runeId)
        {
            var v = GameData.ECONOMY.ItemValue;
            return JsMath.Round(v.RuneBase * Math.Pow(v.RuneGrowth, GameData.GetRune(runeId).Order - 1));
        }
        static double QMul(string q) { var m = GameData.ECONOMY.ItemValue.QualityMul; return m != null && m.ContainsKey(q ?? "normal") ? m[q ?? "normal"] : 1; }
        /// <summary>아이템 추정 가치</summary>
        public static double ItemValue(Item item)
        {
            if (item is RuneItem r) return RuneValue(r.RuneId);
            if (item is ConsumableItem c)
            {
                if (c.Relic != null) return RelicValue(c);
                var d = ConsumableDef(c.Cid);
                if (d.ValueByTier != null) return d.ValueByTier.Get(JsFmt.Num(c.Tier ?? 1), double.NaN);
                return d.Value ?? 10;
            }
            var e = (EquipItem)item;
            if (e.Supply == true) return 0;
            var v = GameData.ECONOMY.ItemValue;
            if (e.Unid == true) return JsMath.Round(v.Rarity[ "rare"] * 1.6 * QMul(e.Quality));
            var total = (v.Rarity[e.Rarity] + e.Sockets * v.PerSocket) * QMul(e.Quality);
            foreach (var s in e.Socketed) total += RuneValue(s);
            if (!string.IsNullOrEmpty(e.Runeword)) total += v.RunewordBonus;
            if (e.SkillMod != null) total += 25 * e.SkillMod.Stacks;
            if (e.SkillMod2 != null) total += 25 * e.SkillMod2.Stacks;
            return JsMath.Round(total);
        }

        // ---------- 직렬화 (세이브) ----------
        /// <summary>저장용 아이템: uid 제외 (불러올 때 새 uid를 부여해 충돌 방지)</summary>
        public static JObject SerializeItem(Item item)
        {
            var j = (JObject)Json.From(item);
            j.Remove("uid");
            return j;
        }
        public static Item DeserializeItem(JToken s)
        {
            var copy = Json.To<Item>(s);
            copy.Uid = NextUid();
            return copy;
        }
    }
}
