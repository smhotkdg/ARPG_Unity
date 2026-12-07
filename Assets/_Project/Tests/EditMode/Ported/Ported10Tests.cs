// 웹 tests/*.test.ts 이식 (10): hideout
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests.Ported
{
    /// <summary>tests/hideout.test.ts</summary>
    public class HideoutTests
    {
        const int N = 100_000;
        [SetUp] public void Init() => T.Reset();
        static Profile Rich() { var p = Save.DefaultProfile(); p.Gold = 1e9; p.Crystals = 1e6; return p; }
        static List<string> L(params string[] xs) => xs.ToList();

        [TestCase("sealedChest", 1)]
        [TestCase("sealedChest", 3)]
        [TestCase("gambler", 1)]
        [TestCase("runeDice", 1)]
        [TestCase("corruption", 1)]
        public void 도박_확률_분포(string kind, int tier)
        {
            var rng = new Rng(kind.Length * 31 + tier);
            var table = Gamble.OutcomeTable(kind, 0, null, tier);
            var counts = new Dictionary<string, int>();
            for (int i = 0; i < N; i++) { var o = Gamble.RollOutcome(rng, kind, 0, null, tier); counts[o.Id] = (counts.TryGetValue(o.Id, out var v) ? v : 0) + 1; }
            foreach (var r in table) Assert.LessOrEqual(Math.Abs((counts.TryGetValue(r.O.Id, out var c) ? c : 0) / (double)N * 100 - r.Pct), 1, r.O.Id);
            T.Close(100, table.Sum(x => x.Pct), 6);
        }
        [Test] public void 천장_단계적_상승과_상한()
        {
            var pity = Gamble.PityOf("gambler");
            Assert.AreEqual(0, Gamble.PityBonus("gambler", pity.Start - 1));
            Assert.AreEqual(pity.Step, Gamble.PityBonus("gambler", pity.Start));
            Assert.AreEqual(pity.Step * 3, Gamble.PityBonus("gambler", pity.Start + 2));
            Assert.AreEqual(pity.MaxBonus, Gamble.PityBonus("gambler", 10_000));
            double Jp(double m) => Gamble.OutcomeTable("gambler", m).Where(x => x.O.Jackpot == true).Sum(x => x.Pct);
            Assert.Greater(Jp(pity.Start + 3), Jp(0));
        }
        [Test] public void 잭팟이_나오면_초기화_기록()
        {
            var p = Rich(); var rng = new Rng(3); int jackpots = 0;
            for (int i = 0; i < 400; i++)
            {
                var before = p.Pity.Get("runeDice", 0);
                Save.AddRunes(p, L("scarab", "scarab", "scarab"));
                var r = Gamble.RollRuneDice(p, L("scarab", "scarab", "scarab"), rng);
                if (!r.Ok) Assert.Fail(r.Reason);
                if (r.Jackpot) { jackpots++; Assert.AreEqual(0, p.Pity["runeDice"]); }
                else Assert.AreEqual(before + 1, p.Pity["runeDice"]);
            }
            Assert.Greater(jackpots, 0);
            Assert.AreEqual(Math.Min(10, jackpots), p.Records.Jackpots.Count);
        }
        [Test] public void 룬_제단_3단계는_천장을_줄인다()
        {
            var p = Rich();
            Assert.AreEqual(10, Gamble.PityOf("runeDice", p).Start);
            for (int i = 0; i < 3; i++) Hideout.UpgradeFacility(p, "altar");
            Assert.AreEqual(6, Gamble.PityOf("runeDice", p).Start);
        }
        [Test] public void 봉인_상자_개봉()
        {
            var p = Rich();
            Assert.IsTrue(Gamble.OpenChest(p, Items.CreateConsumable("sealed_chest", 2), new Rng(5)).Ok);
            Assert.Less(p.Gold, 1e9);
        }
        [Test] public void 도박상_고른_부위_레어는_미감정()
        {
            var p = Rich(); var rng = new Rng(6);
            for (int i = 0; i < 300; i++)
            {
                var r = Gamble.DoGamble(p, i % 2 == 1 ? new GamblerPick { Slot = "helm" } : new GamblerPick { WeaponType = "firearm" }, rng);
                if (!r.Ok) Assert.Fail(r.Reason);
                var it = r.Items[0] as EquipItem; Assert.IsNotNull(it, "equip expected");
                var b = GameData.GetBase(it.BaseId);
                Assert.IsTrue(i % 2 == 1 ? b.Slot == "helm" : b.WeaponType == "firearm", it.BaseId);
                if (it.Rarity == "rare") Assert.AreEqual(true, it.Unid);
            }
        }
        [Test] public void 룬_주사위_같은_등급_3개만()
        {
            var p = Rich(); var rng = new Rng(7);
            Save.AddRunes(p, L("scarab", "moon", "bull"));
            Assert.IsFalse(Gamble.RollRuneDice(p, L("scarab", "moon", "bull"), rng).Ok);
            Save.AddRunes(p, L("flame", "scales", "ankh"));
            var r = Gamble.RollRuneDice(p, L("flame", "scales", "ankh"), rng);
            if (!r.Ok) Assert.Fail(r.Reason);
            Assert.AreEqual(0, p.RuneStorage.Get("flame", 0));
            Assert.AreEqual(1, r.Runes.Count);
        }
        [Test] public void 타락_결과와_재타락_대장간_불가()
        {
            var p = Rich(); var rng = new Rng(11); var seen = new HashSet<string>();
            for (int i = 0; i < 400; i++)
            {
                var it = Items.CreateItem("leather_vest", "normal", 1);
                var r = Gamble.Corrupt(p, it, rng);
                if (!r.Ok) Assert.Fail(r.Reason);
                seen.Add(r.Outcome.Id);
                if (r.Destroyed == true) { Assert.AreNotEqual(true, it.Corrupted); continue; }
                Assert.AreEqual(true, it.Corrupted);
                Assert.IsNotNull(Gamble.CanCorrupt(it));
                Assert.IsFalse(Gamble.Corrupt(p, it, rng).Ok);
                Assert.IsNotNull(Blacksmith.CanPunch(it));
                Assert.IsFalse(Blacksmith.PunchSocket(p, it).Ok);
                if (r.Outcome.Id == "jackpot") Assert.AreEqual(2, it.Sockets);
            }
            CollectionAssert.AreEqual(new[] { "destroy", "jackpot", "nothing", "reroll" }, seen.OrderBy(x => x, StringComparer.Ordinal));
        }
        [Test] public void 타락_잭팟_주력_스킬_옵션()
        {
            var p = Rich(); var rng = new Rng(13); bool done = false;
            for (int i = 0; i < 500 && !done; i++)
            {
                var w = Items.GenerateItem(rng, new GenOptions { Rarity = "magic", BaseId = "rusty_cleaver" });
                var r = Gamble.Corrupt(p, w, rng);
                if (r.Ok && r.Jackpot) { Assert.IsTrue(w.SkillMod?.Card.StartsWith(w.MainSkill) == true); done = true; }
            }
            Assert.IsTrue(done);
        }
        [Test] public void 사망_가방_상자_결정은_잃고_안전_주머니는_지킨다()
        {
            var p = Save.DefaultProfile();
            var bag = new Inventory(10, 6); var safe = new Inventory(GameData.ECONOMY.SafePouch.Cols, GameData.ECONOMY.SafePouch.Rows);
            bag.Add(Items.CreateConsumable("sealed_chest", 2)); safe.Add(Items.CreateConsumable("sealed_chest", 3));
            var s = Extraction.SettleDeath(p, new RunHaul { Equipment = Save.EmptyEquipment(), Bag = bag, Safe = safe, Gold = 50, Crystals = 4 });
            var chests = p.Stash.AllItems().OfType<ConsumableItem>().ToList();
            Assert.AreEqual(1, chests.Count);
            Assert.AreEqual(3, chests[0].Tier);
            Assert.AreEqual(0, p.Crystals);
            Assert.AreEqual(4, s.CrystalsLost);
        }
        [Test] public void 탈출_결정은_계정_상자_미감정은_창고()
        {
            var p = Save.DefaultProfile();
            var bag = new Inventory(10, 6);
            bag.Add(Items.CreateConsumable("sealed_chest", 1));
            bag.Add(Items.GenerateItem(new Rng(1), new GenOptions { Rarity = "rare", Unidentified = true }));
            Extraction.SettleExtract(p, new RunHaul { Equipment = Save.EmptyEquipment(), Bag = bag, Safe = new Inventory(2, 2), Gold = 0, Crystals = 3 });
            Assert.AreEqual(3, p.Crystals);
            Assert.IsTrue(p.Stash.AllItems().Any(x => x is EquipItem e && e.Unid == true));
        }
        [Test] public void 결정_드랍_조건()
        {
            var rng = new Rng(17);
            bool Has(string cat, int depth) { for (int i = 0; i < 300; i++) if (Items.RollDrops(rng, cat, new DropContext { Depth = depth }).Any(d => d.Type == "crystal")) return true; return false; }
            Assert.IsFalse(Has("boss", 1)); Assert.IsTrue(Has("boss", 2));
            Assert.IsFalse(Has("elite", 2)); Assert.IsTrue(Has("elite", 3));
        }
        [Test] public void 레어_미감정_감정은_결정적()
        {
            var rng = new Rng(19);
            for (int i = 0; i < 200; i++)
            {
                var it = Items.GenerateItem(rng, new GenOptions { Rarity = "rare", Unidentified = true });
                Assert.AreEqual(true, it.Unid); Assert.AreEqual(0, it.Affixes.Count); Assert.IsNull(it.SkillMod);
                var a = (EquipItem)Items.DeserializeItem(Items.SerializeItem(it)); var b = (EquipItem)Items.DeserializeItem(Items.SerializeItem(it));
                Items.IdentifyItem(a); Items.IdentifyItem(b);
                T.Eq(b.Affixes, a.Affixes); Assert.AreEqual(b.Name, a.Name); T.Eq(b.SkillMod, a.SkillMod);
                Assert.AreEqual(false, a.Unid);
            }
        }
        [Test] public void 감정소_단계_레어_최소_줄_수()
        {
            var p = Rich(); var rng = new Rng(23);
            for (int i = 0; i < 3; i++) Hideout.UpgradeFacility(p, "appraiser");
            Assert.AreEqual(5, Hideout.FacilityEffect(p, "appraiser", "rareMinLines"));
            for (int i = 0; i < 300; i++)
            {
                var it = Items.GenerateItem(rng, new GenOptions { Rarity = "rare", Unidentified = true });
                Gamble.Appraise(p, it);
                Assert.GreaterOrEqual(it.Affixes.Count, 5);
            }
        }
        [Test] public void 시설_업그레이드_비용과_최대_단계()
        {
            var p = Rich();
            var c = Hideout.FACILITIES["stash"]["costs"][0];
            Assert.IsTrue(Hideout.UpgradeFacility(p, "stash").Ok);
            Assert.AreEqual(1e9 - (double)c["gold"], p.Gold); Assert.AreEqual(1e6 - (double)c["crystals"], p.Crystals);
            Hideout.UpgradeFacility(p, "stash"); Hideout.UpgradeFacility(p, "stash");
            Assert.IsFalse(Hideout.UpgradeFacility(p, "stash").Ok);
            var poor = Save.DefaultProfile(); poor.Gold = 1e6;
            Assert.IsFalse(Hideout.UpgradeFacility(poor, "stash").Ok);
        }
        [Test] public void 시설_효과()
        {
            var p = Rich();
            var rows = p.Stash.Rows;
            Hideout.UpgradeFacility(p, "stash"); Resonance.ApplyMilestones(p);
            Assert.AreEqual(rows + 2, p.Stash.Rows);
            var it = Items.CreateItem("rusty_machete", "normal", 0);
            var before = Blacksmith.SocketPunchCost(it, p);
            Hideout.UpgradeFacility(p, "blacksmith");
            Assert.Less(Blacksmith.SocketPunchCost(it, p), before);
            Hideout.UpgradeFacility(p, "altar"); Hideout.UpgradeFacility(p, "altar");
            Save.AddRunes(p, L("scarab", "scarab"));
            var g = p.Gold;
            // TS는 { chance: () => false } 스텁 — C# Rng는 봉인 클래스라 첫 값이 0.99 이상인 시드로 같은 효과를 낸다
            int seed = 1; while (new Rng(seed).Next() < 0.99) seed++;
            Assert.AreEqual("bull", Save.Synthesize(p, "scarab", new Rng(seed)));
            Assert.AreEqual(0, p.RuneStorage.Get("scarab", 0));
            Assert.AreEqual(120, g - p.Gold);
        }
        [Test] public void 판매_가격과_평판_재고_6칸()
        {
            var p = Save.DefaultProfile(); var rng = new Rng(29);
            var it = Items.GenerateItem(rng, new GenOptions { Rarity = "magic" });
            var g = Hideout.Sell(p, it);
            Assert.AreEqual(Hideout.SellPrice(it), g);
            Assert.AreEqual(g, p.Vendor.SoldGold);
            Hideout.RefreshStock(p, rng);
            Assert.AreEqual(6, p.Vendor.Stock.Count);
        }
        [Test] public void 수집가_납품()
        {
            var p = Save.DefaultProfile(); var rng = new Rng(31);
            var req = new CollectorRequest { Type = "eliteQuality", Slot = "armor" };
            p.Collector = new List<CollectorRequest> { req, new CollectorRequest { Type = "runes", Rune = "flame", Count = 3 } };
            var wrong = Items.CreateItem("leather_vest"); wrong.Quality = "normal";
            var right = Items.CreateItem("leather_vest"); right.Quality = "elite";
            Assert.IsFalse(Hideout.RequestMatches(req, wrong));
            Assert.IsFalse(Hideout.FulfillRequest(p, 0, rng, wrong).Ok);
            Assert.IsTrue(Hideout.FulfillRequest(p, 0, rng, right).Ok);
            Assert.Greater(p.Gold, 0);
            Assert.IsFalse(Hideout.FulfillRequest(p, 0, rng).Ok);
            Save.AddRunes(p, L("flame", "flame", "flame"));
            Assert.IsTrue(Hideout.FulfillRequest(p, 0, rng).Ok);
            Assert.AreEqual(0, p.RuneStorage.Get("flame", 0));
        }
        [Test] public void 의뢰_완료_판정과_보상()
        {
            var p = Save.DefaultProfile(); var rng = new Rng(37);
            p.Quests = new List<Quest> { new Quest { Id = 1, Type = "extractDepth", Depth = 2 }, new Quest { Id = 2, Type = "sealedExtract" }, new Quest { Id = 3, Type = "elites", Count = 10 } };
            RunReport Rep(string outcome = "extract", string via = "boss", double depth = 2, double elites = 4) => new RunReport { Outcome = outcome, Via = via, Depth = depth, Elites = elites, BowBoss = false, RunewordWorn = false, Value = 100 };
            Assert.AreEqual(0, Hideout.EvaluateQuests(p, Rep(outcome: "death")).Count);
            T.Eq(new[] { 1 }, Hideout.EvaluateQuests(p, Rep()).Select(q => q.Id).ToArray());
            T.Eq(new[] { 2, 3 }, Hideout.EvaluateQuests(p, Rep(via: "sealed", depth: 1, elites: 12)).Select(q => q.Id).ToArray());
            var g = p.Gold;
            Assert.IsTrue(Hideout.ClaimQuest(p, 0, rng).Ok);
            Assert.Greater(p.Gold, g);
            Assert.AreEqual(3, p.Quests.Count);
            Assert.IsFalse(p.Quests[0].Done);
            Hideout.FillQuests(p, rng);
            Assert.AreEqual(3, p.Quests.Count);
        }
    }
}
