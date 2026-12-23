// salvage.ts — v0.11.0 장비 정리: 판매·분해·버리기·잠금, 일괄 정리, 고물상 수레, 임시 보관함, 재료 비용
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class SalvagePreviewResult { public JsDict<double[]> Mats = new JsDict<double[]>(); public double Runes; }
    public class SalvageResult { public JsDict<double> Mats = new JsDict<double>(); public List<string> Runes = new List<string>(); }
    public class BulkFilter { public string MaxRarity, MaxQuality; public bool UnrelatedOnly, NoSocketsOnly; }
    public class BulkTargetsResult { public List<EquipItem> Targets = new List<EquipItem>(); public JsDict<double> Excluded = new JsDict<double>(); }
    public class BulkApplyResult { public double Count, Gold; public JsDict<double> Mats; public List<string> Runes = new List<string>(); }

    public static class Salvage
    {
        public static JObject SALVAGE = Db.Raw("salvage");
        public static string[] MATERIAL_IDS = { "scrap", "parts", "essence" };
        public static string MaterialName(string m) => (string)SALVAGE["materials"][m]["name"];
        public static JsDict<double> EmptyMaterials() => new JsDict<double> { ["scrap"] = 0, ["parts"] = 0, ["essence"] = 0 };
        static bool T(double v) => v != 0 && !double.IsNaN(v);
        public static string FormatMaterials(JsDict<double> c) => string.Join(" · ", MATERIAL_IDS.Where(m => c.ContainsKey(m) && T(c[m])).Select(m => $"{MaterialName(m)} {JsFmt.Num(c[m])}"));

        static string TierKey(EquipItem it) => !string.IsNullOrEmpty(it.Runeword) ? "runeword" : it.Rarity == "unique" || it.Rarity == "set" ? "unique" : it.Rarity;

        /// <summary>분해 미리보기 (재료는 범위, 석판은 회수 개수)</summary>
        public static SalvagePreviewResult SalvagePreview(Item it0)
        {
            if (!(it0 is EquipItem it) || it.Supply == true) return null;
            var y = (JObject)SALVAGE["yield"][TierKey(it)];
            var o = new SalvagePreviewResult();
            foreach (var m in MATERIAL_IDS) if (y[m] is JArray a) o.Mats[m] = new[] { (double)a[0], (double)a[1] };
            var qb = SALVAGE["qualityBonus"][it.Quality ?? "normal"]?.Value<double>() ?? 0;
            var main = y.Properties().First().Name;
            if (T(qb) && o.Mats.ContainsKey(main)) o.Mats[main] = new[] { o.Mats[main][0] + qb, o.Mats[main][1] + qb };
            o.Runes = it.Socketed.Count > 0 ? Blacksmith.DismantleRecoverCount(it.Socketed.Count) : 0;
            return o;
        }

        /// <summary>분해: 재료 획득 + 박힌 석판 절반 회수 (호출 측이 아이템을 보관함에서 빼 둔다)</summary>
        public static SalvageResult DoSalvage(Profile p, Item it0, Rng rng)
        {
            var pv = SalvagePreview(it0);
            if (pv == null || !(it0 is EquipItem it)) return null;
            var res = new SalvageResult();
            foreach (var m in MATERIAL_IDS) if (pv.Mats.ContainsKey(m)) { var r = pv.Mats[m]; var n = rng.Int(r[0], r[1]); res.Mats[m] = n; p.Materials[m] = p.Materials.Get(m, 0) + n; }
            res.Runes = T(pv.Runes) ? JsList.Slice(rng.Shuffle(new List<string>(it.Socketed)), 0, (int)pv.Runes) : new List<string>();
            Save.AddRunes(p, res.Runes);
            return res;
        }

        /// <summary>잠금 토글</summary>
        public static bool ToggleLock(Item it) { it.Locked = !(it.Locked == true); return it.Locked == true; }

        /// <summary>아이템이 지금 반입 장비 빌드와 연결되는가</summary>
        public static bool RelatedToBuild(Profile p, Item it0)
        {
            if (!(it0 is EquipItem it)) return true;
            var main = p.Loadout.Get("weapon") != null ? Weapons.MainSkillOf(p.Loadout) : null;
            if (string.IsNullOrEmpty(main)) return false;
            if (!string.IsNullOrEmpty(it.MainSkill) && it.MainSkill == main) return true;
            if (it.SkillMod != null && it.SkillMod.Card.StartsWith(main + ".", StringComparison.Ordinal)) return true;
            return false;
        }

        static string[] RARITY_ORDER = { "normal", "magic", "rare", "unique" };
        static string[] QUALITY_ORDER = { "crude", "normal", "superior", "elite" };

        /// <summary>일괄 정리 대상: 창고의 장비 중 조건에 맞는 것 (잠김·고대 주문·유니크·수집가 요청은 제외하고 이유를 센다)</summary>
        public static BulkTargetsResult BulkTargets(Profile p, BulkFilter f)
        {
            var o = new BulkTargetsResult();
            void Ex(string r) => o.Excluded[r] = o.Excluded.Get(r, 0) + 1;
            foreach (var it0 in p.Stash.AllItems())
            {
                if (!(it0 is EquipItem it) || it.Supply == true) continue;
                if (Array.IndexOf(RARITY_ORDER, it.Rarity) > Array.IndexOf(RARITY_ORDER, f.MaxRarity) && string.IsNullOrEmpty(it.Runeword)) continue;
                if (f.MaxQuality != "any" && Array.IndexOf(QUALITY_ORDER, it.Quality ?? "normal") > Array.IndexOf(QUALITY_ORDER, f.MaxQuality)) continue;
                if (f.UnrelatedOnly && RelatedToBuild(p, it)) continue;
                if (f.NoSocketsOnly && it.Sockets > 0) { Ex("각인 홈"); continue; }
                if (it.Locked == true) { Ex("잠금"); continue; }
                if (!string.IsNullOrEmpty(it.Runeword) || it.Rarity == "unique" || it.Rarity == "set") { Ex("고대 주문·유니크"); continue; }
                if (p.Collector.Any(r => r.Type != "runes" && r.Type != "bulk" && Hideout.RequestMatches(r, it)) || p.Collector.Any(r => r.Type == "bulk" && BulkMatches(r, it))) { Ex("수집가 요청"); continue; }
                o.Targets.Add(it);
            }
            return o;
        }

        /// <summary>일괄 처리: 판매(sell) 또는 분해(salvage)</summary>
        public static BulkApplyResult BulkApply(Profile p, List<EquipItem> items, string mode, Rng rng)
        {
            var o = new BulkApplyResult { Count = items.Count, Mats = EmptyMaterials() };
            foreach (var it in items)
            {
                if (p.Stash.Get(it.Uid) == null || it.Locked == true) continue;
                p.Stash.Remove(it.Uid);
                if (mode == "sell") o.Gold += Hideout.Sell(p, it);
                else { var r = DoSalvage(p, it, rng); if (r != null) { foreach (var m in MATERIAL_IDS) o.Mats[m] += r.Mats.Get(m, 0); o.Runes.AddRange(r.Runes); } }
            }
            return o;
        }

        // ---------- 처분형 수집가 요청 ----------
        public static CollectorRequest MakeBulkRequest(Rng rng)
        {
            var b = SALVAGE["bulk"];
            var slot = rng.Pick(Slots.BASE_SLOTS);
            var rarity = rng.Pick(((JArray)b["rarities"]).Select(x => (string)x).ToList());
            var count = rng.Int((double)b["count"][0], (double)b["count"][1]);
            return new CollectorRequest { Type = "bulk", Slot = slot, Rarity = rarity, Count = count };
        }
        public static bool BulkMatches(CollectorRequest r, EquipItem it) =>
            it.Supply != true && it.Bought != true && GameData.GetBase(it.BaseId).Slot == r.Slot && it.Rarity == r.Rarity && string.IsNullOrEmpty(it.Runeword) && it.Locked != true;
        /// <summary>창고에서 맞는 것을 값이 낮은 순으로 골라 납품 (잠긴 것 제외)</summary>
        public static List<EquipItem> BulkCandidates(Profile p, CollectorRequest r) =>
            JsList.Slice(JsSort.Sort(p.Stash.AllItems().OfType<EquipItem>().Where(x => BulkMatches(r, x)).ToList(), (a, b) => Hideout.SellPrice(a) - Hideout.SellPrice(b)), 0, (int)(r.Count ?? 0));

        // ---------- 고물상 수레 ----------
        public static bool MaybeJunkCart(Profile p, Rng rng)
        {
            var jc = SALVAGE["junkCart"];
            if (p.Stats.Extracts <= 0 || p.Stats.Extracts % (double)jc["everyExtracts"] != 0) return false;
            var offers = new List<JunkOffer>();
            for (int i = 0; i < (double)jc["offers"]; i++)
            {
                var slot = rng.Pick(Slots.BASE_SLOTS);
                var rarity = rng.Pick(new[] { "normal", "magic", "rare" });
                offers.Add(new JunkOffer { Slot = slot, Rarity = rarity, Left = (double)jc["buysPerOffer"] });
            }
            p.JunkCart = new JunkCart { Offers = offers, ArrivedAt = p.Stats.Extracts };
            return true;
        }
        public static double JunkPrice(Item it) => JsMath.Round(Hideout.SellPrice(it) * (double)SALVAGE["junkCart"]["premium"]);
        public static bool JunkMatch(JunkOffer o, Item it0) => it0 is EquipItem it && it.Supply != true && it.Locked != true && string.IsNullOrEmpty(it.Runeword) && GameData.GetBase(it.BaseId).Slot == o.Slot && it.Rarity == o.Rarity;
        public static double? SellToCart(Profile p, int offerIndex, EquipItem it)
        {
            var o = p.JunkCart != null ? JsList.At(p.JunkCart.Offers, offerIndex) : null;
            if (o == null || o.Left <= 0 || !JunkMatch(o, it) || p.Stash.Get(it.Uid) == null) return null;
            p.Stash.Remove(it.Uid);
            var g = JunkPrice(it); p.Gold += g; o.Left--;
            return g;
        }

        // ---------- 재료로 정비 작업대 비용 내기 ----------
        public static bool HasMaterials(Profile p, JsDict<double> c) => MATERIAL_IDS.All(m => p.Materials.Get(m, 0) >= c.Get(m, 0));
        public static bool PayMaterials(Profile p, JsDict<double> c)
        {
            if (!HasMaterials(p, c)) return false;
            foreach (var m in MATERIAL_IDS) p.Materials[m] = p.Materials.Get(m, 0) - c.Get(m, 0);
            return true;
        }
        static JsDict<double> Mats(JToken t) { var d = new JsDict<double>(); if (t is JObject o) foreach (var pr in o.Properties()) d[pr.Name] = (double)pr.Value; return d; }
        static JsDict<double> Add(JsDict<double> a, JsDict<double> b, double k = 1)
        {
            var o = a.Clone();
            foreach (var m in MATERIAL_IDS) if (T(b.Get(m, 0))) o[m] = o.Get(m, 0) + b[m] * k;
            return o;
        }
        /// <summary>action: socketPunch | qualityUpgrade | mainReroll | dismantle</summary>
        public static JsDict<double> AltCost(string action, EquipItem it)
        {
            var a = SALVAGE["smithAlt"];
            if (action == "socketPunch") { var c = Add(new JsDict<double>(), Mats(a["socketPunch"]["perSocket"]), it.Sockets + 1); if (it.Sockets >= 1) c = Add(c, Mats(a["socketPunch"]["fromSocket2"])); return c; }
            if (action == "qualityUpgrade") { var q = a["qualityUpgrade"][it.Quality ?? "normal"]; return q == null ? null : Mats(q); }
            if (action == "mainReroll") return Add(Mats(a["mainReroll"]["base"]), Mats(a["mainReroll"]["perReroll"]), it.MainRerolls ?? 0);
            return Mats(a["dismantle"]);
        }

        // ---------- 임시 보관함 ----------
        public static bool OverflowBlocksDeparture(Profile p) => (bool)SALVAGE["overflowBlocksDeparture"] && p.Overflow.Count > 0;
        public static bool OverflowToStash(Profile p, int index)
        {
            var it = JsList.At(p.Overflow, index);
            if (it == null || !p.Stash.Add(it)) return false;
            p.Overflow.RemoveAt(index);
            return true;
        }
    }
}
