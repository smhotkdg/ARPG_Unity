// hideout.ts — 베이스캠프: 시설 업그레이드 · 보급관 · 수집가 · 후원 재단 의뢰 · 기록 · 박물관
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Game.Core
{
    public class OkResult { public bool Ok; public string Reason; public Item Item; public Reward Reward; }
    public class Reward { public double Gold, Crystals, Fragments; public List<string> Runes = new List<string>(); public List<Item> Items = new List<Item>(); }
    /// <summary>판 결과 요약 (정산 시). outcome: extract | death, via: boss | sealed</summary>
    public class RunReport { public string Outcome, Via; public double Depth, Elites, Value; public bool BowBoss, RunewordWorn; public double? Breakables, RareOpened, Digs; }
    public class FacilityCost { public double Gold, Crystals; }

    public static class Hideout
    {
        // ---------- 시설 ----------
        public static string[] FACILITY_IDS = { "stash", "blacksmith", "appraiser", "altar" };
        public static JObject FACILITIES = (JObject)Db.Raw("facilities")["facilities"];
        public static double FacilityLevel(Profile p, string id) => p.Facilities?.Get(id, 0) ?? 0;
        public static double FacilityEffect(Profile p, string id, string key)
        {
            var a = (JArray)FACILITIES[id]["effects"][key];
            var lv = FacilityLevel(p, id);
            return JsMath.IsInteger(lv) && lv >= 0 && lv < a.Count ? (double)a[(int)lv] : double.NaN;
        }
        public static FacilityCost FacilityUpgradeCost(Profile p, string id)
        {
            var a = (JArray)FACILITIES[id]["costs"];
            var lv = FacilityLevel(p, id);
            if (!(JsMath.IsInteger(lv) && lv >= 0 && lv < a.Count)) return null;
            return new FacilityCost { Gold = (double)a[(int)lv]["gold"], Crystals = (double)a[(int)lv]["crystals"] };
        }
        public static OkResult UpgradeFacility(Profile p, string id)
        {
            var c = FacilityUpgradeCost(p, id);
            if (c == null) return new OkResult { Reason = "최고 단계입니다" };
            if (p.Gold < c.Gold) return new OkResult { Reason = $"골드가 부족합니다 ({JsFmt.Num(c.Gold)})" };
            if (p.Crystals < c.Crystals) return new OkResult { Reason = $"심연 파편이 부족합니다 ({JsFmt.Num(c.Crystals)})" };
            p.Gold -= c.Gold; p.Crystals -= c.Crystals;
            p.Facilities[id] = FacilityLevel(p, id) + 1;
            return new OkResult { Ok = true };
        }

        // ---------- 보급관 ----------
        public static int VendorLevel(Profile p)
        {
            var r = GameData.HIDEOUT.Vendor.Reputation;
            int lv = 0;
            for (int i = 1; i < r.Count; i++) if (p.Vendor.SoldGold >= r[i]) lv = i;
            return lv;
        }
        public static double SellPrice(Item item) => Items.IsSupply(item) ? 0 : Math.Max(1, JsMath.Round((Items.ItemValue(item) * GameData.HIDEOUT.Vendor.SellPct) / 100));
        /// <summary>판매 (호출 측에서 아이템을 빼 둔다). 보급품은 0 골드</summary>
        public static double Sell(Profile p, Item item)
        {
            var g = SellPrice(item);
            p.Gold += g; p.Vendor.SoldGold += g;
            return g;
        }
        static string WeightedIndex<T>(Rng rng, IList<T> list, Func<T, double> w) => rng.Weighted(list.Select((x, j) => (j.ToString(), w(x))));
        /// <summary>재고 갱신 (탈출할 때마다). 평판 레벨마다 생성 깊이 +1</summary>
        public static void RefreshStock(Profile p, Rng rng)
        {
            var lv = VendorLevel(p);
            var depth = 1 + lv + Relic.MuseumEffect(p, "vendorDepthBonus");
            var kinds = GameData.HIDEOUT.Vendor.Stock;
            var outL = new List<StockEntry>();
            for (int i = 0; i < GameData.HIDEOUT.Vendor.StockSize; i++)
            {
                var k = kinds[int.Parse(WeightedIndex(rng, kinds, x => x.Weight))];
                Item item;
                if (k.Kind == "scroll") { outL.Add(new StockEntry { Item = Items.CreateConsumable("identify_scroll"), Price = GameData.HIDEOUT.IdentifyScroll.Price }); continue; }
                if (k.Kind == "magic") item = Items.GenerateItem(rng, new GenOptions { Rarity = "magic", Depth = depth });
                else
                {
                    var it = Items.GenerateItem(rng, new GenOptions { Rarity = "normal", Depth = depth });
                    if (k.Kind == "socketBase")
                    {
                        var max = Items.MaxSocketsFor(it);
                        var rolled = Items.RollSockets(rng, max);
                        it.Sockets = Math.Max(2, Math.Min(max, rolled != 0 ? rolled : 2 + lv / 2));
                        if (lv >= 3 && it.Quality != "elite") it.Quality = "superior";
                    }
                    else it.Sockets = 0;
                    item = it;
                }
                outL.Add(new StockEntry { Item = item, Price = JsMath.Round(Items.ItemValue(item) * (k.Price ?? 3)) });
            }
            p.Vendor.Stock = outL;
        }
        public static OkResult BuyStock(Profile p, int index)
        {
            var e = JsList.At(p.Vendor.Stock, index);
            if (e == null) return new OkResult { Reason = "없는 물건입니다" };
            if (p.Gold < e.Price) return new OkResult { Reason = $"골드가 부족합니다 ({JsFmt.Num(e.Price)})" };
            if (!p.Stash.Add(e.Item)) return new OkResult { Reason = "창고에 공간이 없습니다" };
            if (e.Item is EquipItem eq) eq.Bought = true;
            p.Gold -= e.Price;
            p.Vendor.Stock.RemoveAt(index);
            return new OkResult { Ok = true, Item = e.Item };
        }

        // ---------- 수집가 ----------
        public static string DescribeRequest(CollectorRequest r)
        {
            switch (r.Type)
            {
                case "mainSkill": return $"주력이 '{GameData.GetSkill(r.Skill).Name}'인 {GameData.WEAPON_TYPES[r.WeaponType].Name}";
                case "eliteQuality": return $"정교 품질 {Slots.SLOT_NAMES[r.Slot]}";
                case "runes": return $"{GameData.RUNES.First(x => x.Id == r.Rune).Name} 석판 {JsFmt.Num(r.Count ?? double.NaN)}개";
                case "rareSlot": return $"감정된 레어 {Slots.SLOT_NAMES[r.Slot]}";
                case "bulk": return $"아무 {(r.Rarity == "rare" ? "레어" : "마법")} {Slots.SLOT_NAMES[r.Slot]} {JsFmt.Num(r.Count ?? double.NaN)}개 (처분)";
            }
            return null;
        }
        public static bool RequestMatches(CollectorRequest r, EquipItem item)
        {
            if (Items.IsSupply(item) || item.Bought == true) return false;
            var b = GameData.GetBase(item.BaseId);
            switch (r.Type)
            {
                case "mainSkill": return b.WeaponType == r.WeaponType && item.MainSkill == r.Skill;
                case "eliteQuality": return b.Slot == r.Slot && item.Quality == "elite";
                case "rareSlot": return b.Slot == r.Slot && item.Rarity == "rare" && item.Unid != true;
                default: return false;
            }
        }
        public static CollectorRequest MakeRequest(Rng rng)
        {
            var types = GameData.HIDEOUT.Collector.Types.Select(x => (x.Type, x.Weight, x.Count)).ToList();
            types.Add(("bulk", (double)Salvage.SALVAGE["bulk"]["weight"], null));
            var t = types[int.Parse(WeightedIndex(rng, types, x => x.Weight))];
            if (t.Type == "mainSkill")
            {
                var wt = rng.Pick(GameData.WEAPON_TYPES.KeysInOrder());
                return new CollectorRequest { Type = "mainSkill", WeaponType = wt, Skill = rng.Pick(GameData.WEAPON_TYPES[wt].Mains.KeysInOrder()) };
            }
            if (t.Type == "eliteQuality") return new CollectorRequest { Type = "eliteQuality", Slot = rng.Pick(Slots.BASE_SLOTS) };
            if (t.Type == "bulk") return Salvage.MakeBulkRequest(rng);
            if (t.Type == "runes") return new CollectorRequest { Type = "runes", Rune = rng.Pick(GameData.RUNES.Where(x => x.Tier == "lesser").ToList()).Id, Count = t.Count ?? 3 };
            return new CollectorRequest { Type = "rareSlot", Slot = rng.Pick(Slots.BASE_SLOTS) };
        }
        /// <summary>귀환할 때마다 요청을 채운다</summary>
        public static void FillRequests(Profile p, Rng rng) { while (p.Collector.Count < GameData.HIDEOUT.Collector.Requests) p.Collector.Add(MakeRequest(rng)); }

        static Reward PayReward(Profile p, JObject spec, Rng rng, double goldMul = 1)
        {
            var r = new Reward();
            double N(JToken v) => v is JArray a ? rng.Int((double)a[0], (double)a[1]) : (double)v;
            bool Has(string k) => Save.JsTruthy(spec[k]);
            if (Has("gold")) { r.Gold = JsMath.Round(N(spec["gold"]) * goldMul); p.Gold += r.Gold; }
            if (Has("crystals")) { r.Crystals = N(spec["crystals"]); p.Crystals += r.Crystals; }
            if (Has("runes")) { var n = N(spec["runes"]); for (int i = 0; i < n; i++) r.Runes.Add(rng.Pick(GameData.RUNES.Where(x => x.Tier == "middle").ToList()).Id); Save.AddRunes(p, r.Runes); }
            if (Has("fragments")) r.Fragments = N(spec["fragments"]);
            if (Has("scrap")) p.Materials["scrap"] = p.Materials.Get("scrap", 0) + N(spec["scrap"]);
            if (Has("relic"))   // u0.16.0 수집가 보상: 유물 하나
            {
                var it = Items.CreateRelic(rng, 99);
                if (it != null) { if (p.Stash.Add(it)) r.Items.Add(it); else { p.Gold += Items.ItemValue(it); r.Gold += Items.ItemValue(it); } }
            }
            if (Has("socketBase"))
            {
                var b = WeaponForms.PickBase(rng, 99, true);   // u0.17.0 단계 가중치 (단계가 없으면 예전처럼 균등)
                var it = Items.CreateItem(b.Id, "normal"); it.Quality = "superior"; it.Sockets = Items.MaxSocketsFor(it);
                if (!string.IsNullOrEmpty(b.WeaponType)) it.MainSkill = rng.Weighted(WeaponForms.MainsOf(b));
                if (p.Stash.Add(it)) r.Items.Add(it); else { p.Gold += Items.ItemValue(it); r.Gold += Items.ItemValue(it); }
            }
            return r;
        }
        /// <summary>납품: 장비 요청은 item, 석판 요청은 석판 보관함에서 차감</summary>
        public static OkResult FulfillRequest(Profile p, int index, Rng rng, EquipItem item = null)
        {
            var r = JsList.At(p.Collector, index);
            if (r == null) return new OkResult { Reason = "없는 요청입니다" };
            if (r.Type == "runes")
            {
                if (p.RuneStorage.Get(r.Rune, 0) < (r.Count ?? double.NaN)) return new OkResult { Reason = "석판이 부족합니다" };
                for (int i = 0; i < r.Count; i++) Save.TakeRune(p, r.Rune);
            }
            else if (r.Type == "bulk")
            {
                var c = Salvage.BulkCandidates(p, r);
                if (c.Count < r.Count) return new OkResult { Reason = $"창고에 맞는 장비가 부족합니다 ({c.Count}/{JsFmt.Num(r.Count ?? double.NaN)}, 잠긴 것 제외)" };
                foreach (var it in c) p.Stash.Remove(it.Uid);
            }
            else if (item == null || !RequestMatches(r, item)) return new OkResult { Reason = "요청과 맞지 않는 물건입니다" };
            var spec = r.Type == "bulk" ? (JObject)Salvage.SALVAGE["bulk"]["reward"] : GameData.HIDEOUT.Collector.Types.First(t => t.Type == r.Type).Reward;
            p.Collector.RemoveAt(index);
            return new OkResult { Ok = true, Reward = PayReward(p, spec, rng) };
        }

        // ---------- 후원 재단 의뢰 ----------
        public static string DescribeQuest(Quest q)
        {
            string D(double? v) => v == null ? "undefined" : JsFmt.Num(v.Value);
            switch (q.Type)
            {
                case "extractDepth": return $"지하 {D(q.Depth)}층 이상에서 탈출";
                case "sealedExtract": return "무너진 갱으로 탈출";
                case "elites": return $"한 판에 정예 {D(q.Count)}마리 처치 후 탈출";
                case "bowBoss": return "활로 저주받은 대제사장 처치 후 탈출";
                case "runewordExtract": return $"고대 주문을 낀 채 지하 {D(q.Depth)}층 이상에서 탈출";
                case "breakables": return $"한 판에 파괴 오브젝트 {D(q.Count)}개 부수고 탈출";
                case "rareBreakable": return "드문 오브젝트(빛나는 것)를 열고 탈출";
                case "digs": return $"한 판에 발굴 {D(q.Count)}회 성공 후 탈출";
                default: return q.Type;
            }
        }
        public static Quest MakeQuest(Rng rng)
        {
            var types = GameData.HIDEOUT.Quests.Types;
            var t = types[int.Parse(WeightedIndex(rng, types, x => x.Weight))];
            var q = new Quest { Id = rng.Int(1, 1e9), Type = t.Type, Done = false };
            if (t.Depth != null) q.Depth = t.Depth is JArray a ? rng.Int((double)a[0], (double)a[1]) : t.Depth.Type == JTokenType.Null ? (double?)null : (double)t.Depth;
            if (t.Count != null) q.Count = rng.Int(t.Count[0], t.Count[1]);
            return q;
        }
        public static void FillQuests(Profile p, Rng rng) { while (p.Quests.Count < GameData.HIDEOUT.Quests.Active) p.Quests.Add(MakeQuest(rng)); }
        /// <summary>이번 판으로 완료된 의뢰를 표시하고 목록 반환</summary>
        public static List<Quest> EvaluateQuests(Profile p, RunReport rep)
        {
            if (rep.Outcome != "extract") return new List<Quest>();
            var done = new List<Quest>();
            foreach (var q in p.Quests)
            {
                if (q.Done) continue;
                var ok =
                    (q.Type == "extractDepth" && rep.Depth >= (q.Depth ?? 1)) ||
                    (q.Type == "sealedExtract" && rep.Via == "sealed") ||
                    (q.Type == "elites" && rep.Elites >= (q.Count ?? 99)) ||
                    (q.Type == "bowBoss" && rep.BowBoss) ||
                    (q.Type == "runewordExtract" && rep.RunewordWorn && rep.Depth >= (q.Depth ?? 1)) ||
                    (q.Type == "breakables" && (rep.Breakables ?? 0) >= (q.Count ?? 99)) ||
                    (q.Type == "rareBreakable" && (rep.RareOpened ?? 0) >= 1) ||
                    (q.Type == "digs" && (rep.Digs ?? 0) >= (q.Count ?? 99));
                if (ok) { q.Done = true; done.Add(q); }
            }
            return done;
        }
        public static OkResult ClaimQuest(Profile p, int index, Rng rng)
        {
            var q = JsList.At(p.Quests, index);
            if (q == null || !q.Done) return new OkResult { Reason = "아직 완료되지 않았습니다" };
            var spec = GameData.HIDEOUT.Quests.Types.First(t => t.Type == q.Type).Reward;
            p.Quests[index] = MakeQuest(rng);
            return new OkResult { Ok = true, Reward = PayReward(p, spec, rng, Relic.MuseumEffect(p, "questRewardMul")) };
        }
        /// <summary>방문당 1회 교체 (출발하면 초기화)</summary>
        public static bool RerollQuest(Profile p, int index, Rng rng)
        {
            var q = JsList.At(p.Quests, index);
            if (p.QuestRerollUsed >= GameData.HIDEOUT.Quests.RerollsPerVisit || q == null || q.Done) return false;
            p.Quests[index] = MakeQuest(rng);
            p.QuestRerollUsed++;
            return true;
        }

        // ---------- 기록 · 박물관 ----------
        /// <summary>신기록 갱신. 반환: 새로 갱신된 항목</summary>
        public static List<string> UpdateRecords(Profile p, RunReport rep)
        {
            var o = new List<string>();
            if (rep.Outcome == "extract" && rep.Value > p.Records.BestExtractValue) { p.Records.BestExtractValue = rep.Value; o.Add("최고 가치 탈출"); }
            if (rep.Depth > p.Records.BestDepthRecorded) { p.Records.BestDepthRecorded = rep.Depth; o.Add("최고 층"); }
            return o;
        }
        public static bool Exhibit(Profile p, Item item)
        {
            if (Items.IsSupply(item)) return false;
            if (p.Gallery.Count >= Relic.MuseumEffect(p, "displaySlots")) return false;
            p.Gallery.Add(item);
            return true;
        }
        public static bool Unexhibit(Profile p, int index)
        {
            var it = JsList.At(p.Gallery, index);
            if (it == null || !p.Stash.Add(it)) return false;
            p.Gallery.RemoveAt(index);
            return true;
        }
    }
}
