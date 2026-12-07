// 웹 tests/*.test.ts 이식 (9): economy-exploit
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests.Ported
{
    /// <summary>tests/economy-exploit.test.ts — 표는 TestContext로 출력</summary>
    public class EconomyExploitTests
    {
        [SetUp] public void Init() => T.Reset();
        static readonly List<(string path, string inn, string outp, bool ok)> rows = new List<(string, string, string, bool)>();
        static void Row(string path, object inn, object outp, bool ok) { lock (rows) rows.Add((path, Convert.ToString(inn, System.Globalization.CultureInfo.InvariantCulture), Convert.ToString(outp, System.Globalization.CultureInfo.InvariantCulture), ok)); }
        static EquipItem CloneEq(EquipItem it) { var c = (EquipItem)Items.DeserializeItem(Items.SerializeItem(it)); c.Uid = it.Uid; return c; }
        static double Salv(params string[] path) { JToken t = Salvage.SALVAGE; foreach (var k in path) t = t[k]; return (double)t; }

        [Test] public void 지급품은_보급품_표시_이름_가치_0()
        {
            var p = Save.DefaultProfile();
            Assert.AreEqual(3, Extraction.GrantBasicKit(p));
            var kit = Slots.SLOTS.Select(s => p.Loadout.Get(s)).Where(x => x != null).ToList();
            Assert.AreEqual(3, kit.Count);
            foreach (var it in kit)
            {
                Assert.IsTrue(Items.IsSupply(it));
                Assert.IsTrue(Items.ItemDisplayName(it).StartsWith("보급품 "));
                Assert.AreEqual(0, Items.ItemValue(it));
                Assert.AreEqual(0, Hideout.SellPrice(it));
                Assert.IsNull(Salvage.SalvagePreview(it));
                StringAssert.Contains("보급품", Relic.CanDonate(it));
                StringAssert.Contains("보급품", Gamble.CanCorrupt(it));
                StringAssert.Contains("보급품", Blacksmith.CanPunch(it));
                Assert.IsFalse(Save.StoreItem(p, it));
                Assert.IsFalse(Salvage.JunkMatch(new JunkOffer { Slot = "weapon", Rarity = "normal", Left = 2 }, it));
            }
            var w = kit.First(x => x.BaseId == "rusty_machete"); w.Sockets = 1;
            Assert.IsFalse(Runewords.SocketRune(w, "flame").Ok);
        }
        [Test] public void 빈_칸에만_지급()
        {
            var p = Save.DefaultProfile();
            Extraction.GrantBasicKit(p);
            for (int i = 0; i < 50; i++) Assert.AreEqual(0, Extraction.GrantBasicKit(p));
            Assert.AreEqual(0, p.Stash.Entries.Count);
        }
        [Test] public void 받기_팔기_100번_반복해도_골드_0()
        {
            var p = Save.DefaultProfile();
            for (int i = 0; i < 100; i++)
            {
                Extraction.GrantBasicKit(p);
                foreach (var s in Slots.SLOTS) { var it = p.Loadout.Get(s); if (it != null) { Hideout.Sell(p, it); p.Loadout[s] = null; } }
            }
            Assert.AreEqual(0, p.Gold);
            Row("기본 보급 받기 → 판매 (100회)", 0, p.Gold, p.Gold == 0);
        }
        [Test] public void 탈출_보급품_처리()
        {
            var p = Save.DefaultProfile();
            Extraction.GrantBasicKit(p);
            var dep = Extraction.DepartLoadout(p);
            var bag = new Inventory(10, 4); var safe = new Inventory(2, 2);
            var extra = Items.CreateItem("rusty_machete", "normal"); extra.Supply = true; bag.Add(extra);
            var h = new RunHaul { Equipment = dep.Equipment, Bag = bag, Safe = safe, Gold = 0 };
            Assert.AreEqual(0, Extraction.SummarizeHaul(h).Value);
            var s = Extraction.SettleExtract(p, h);
            CollectionAssert.Contains(s.ReturnedSupply, extra);
            CollectionAssert.DoesNotContain(p.Stash.AllItems(), extra);
            Assert.AreEqual(3, Slots.SLOTS.Count(sl => p.Loadout.Get(sl)?.Supply == true));
        }
        [Test] public void 마이그레이션_옛_기본_보급_장비에_표시()
        {
            var p = Save.DefaultProfile();
            var oldKit = Items.CreateItem("rusty_machete", "normal");
            var crude = Items.CreateItem("khaki_coveralls", "normal"); crude.Quality = "crude";
            var found = Items.CreateItem("rusty_machete", "normal"); found.Sockets = 2;
            var magic = Items.GenerateItem(new Rng(3), new GenOptions { Rarity = "magic", BaseId = "leather_shield" });
            p.Loadout["weapon"] = oldKit; p.Stash.Add(crude); p.Stash.Add(found); p.Stash.Add(magic);
            Assert.IsTrue(Items.LooksLikeSupply(oldKit) && Items.LooksLikeSupply(crude));
            Assert.IsFalse(Items.LooksLikeSupply(found) || Items.LooksLikeSupply(magic));
            var saved = Save.ToSaved(p); saved.Remove("supplyMigrated");
            var q = Save.FromSaved(saved);
            Assert.AreEqual(true, q.Loadout.Weapon?.Supply);
            var st = q.Stash.AllItems().Cast<EquipItem>().ToList();
            Assert.AreEqual(true, st.First(x => x.BaseId == "khaki_coveralls").Supply);
            Assert.AreNotEqual(true, st.First(x => x.BaseId == "rusty_machete").Supply);
            Assert.AreNotEqual(true, st.First(x => x.BaseId == "leather_shield").Supply);
            var q2 = Save.FromSaved(Save.ToSaved(q));
            q2.Stash.Add(Items.CreateItem("rusty_machete", "normal"));
            var q3 = Save.FromSaved(Save.ToSaved(q2));
            Assert.IsTrue(q3.Stash.AllItems().Cast<EquipItem>().Where(x => x.BaseId == "rusty_machete" && x.Sockets == 0).All(x => x.Supply != true));
        }

        static List<StockEntry> StockSamples()
        {
            var o = new List<StockEntry>();
            for (int seed = 1; seed <= 60; seed++) foreach (var lv in new[] { 0, 2, 4 })
                {
                    var p = Save.DefaultProfile(); p.Vendor.SoldGold = JsList.At(GameData.HIDEOUT.Vendor.Reputation, lv, 0);
                    Hideout.RefreshStock(p, new Rng(seed)); o.AddRange(p.Vendor.Stock);
                }
            return o;
        }
        [Test] public void 보급관_구매_판매_고물상_항상_손해()
        {
            double worstSell = 0, worstJunk = 0;
            foreach (var e in StockSamples())
            {
                Assert.Less(Hideout.SellPrice(e.Item), e.Price);
                Assert.Less(Salvage.JunkPrice(e.Item), e.Price);
                worstSell = Math.Max(worstSell, Hideout.SellPrice(e.Item) / e.Price); worstJunk = Math.Max(worstJunk, Salvage.JunkPrice(e.Item) / e.Price);
            }
            Row("보급관 구매 → 판매", "가격 100%", $"최대 {JsFmt.Fixed(worstSell * 100, 0)}%", worstSell < 1);
            Row("보급관 구매 → 고물상 수레(웃돈 ×1.8)", "가격 100%", $"최대 {JsFmt.Fixed(worstJunk * 100, 0)}%", worstJunk < 1);
        }
        [Test] public void 산_장비는_납품_불가()
        {
            var p = Save.DefaultProfile(); p.Gold = 1e6;
            Hideout.RefreshStock(p, new Rng(7));
            var idx = p.Vendor.Stock.FindIndex(e => e.Item is EquipItem);
            var r = Hideout.BuyStock(p, idx); Assert.IsTrue(r.Ok);
            var it = (EquipItem)r.Item;
            Assert.AreEqual(true, it.Bought);
            var req = it.MainSkill != null ? new CollectorRequest { Type = "mainSkill", WeaponType = "machete", Skill = it.MainSkill } : new CollectorRequest { Type = "rareSlot", Slot = "helm" };
            Assert.IsFalse(Hideout.RequestMatches(req, it));
            var mag = CloneEq(it); mag.Rarity = "magic";
            Assert.IsFalse(Salvage.BulkMatches(new CollectorRequest { Type = "bulk", Slot = "weapon", Rarity = "magic", Count = 2 }, mag));
            p.Collector = new List<CollectorRequest> { new CollectorRequest { Type = "bulk", Slot = "weapon", Rarity = "magic", Count = 1 } };
            var bm = CloneEq(it); bm.Rarity = "magic"; bm.Uid = 99999; p.Stash.Add(bm);
            Assert.AreEqual(0, Salvage.BulkCandidates(p, p.Collector[0]).Count);
            Assert.IsFalse(Hideout.FulfillRequest(p, 0, new Rng(1)).Ok);
            Row("보급관 구매 → 수집가·처분형 납품", "무기 10골드~", "납품 불가 (수정 전 보상 250~800)", true);
        }
        [Test] public void 분해_재료로_품질_올리기_판매_순환_없음()
        {
            double cheapestScrap = double.PositiveInfinity;
            foreach (var e in StockSamples())
            {
                if (!(e.Item is EquipItem eq) || eq.Rarity != "normal") continue;
                var pv = Salvage.SalvagePreview(eq); var hi = pv?.Mats.Get("scrap")?[1] ?? 0;
                if (hi > 0) cheapestScrap = Math.Min(cheapestScrap, e.Price / hi);
            }
            double worst = 0;
            foreach (var e in StockSamples())
            {
                if (!(e.Item is EquipItem src)) continue;
                var it = CloneEq(src); double scrap = 0;
                if (it.Quality == "crude") { it.Quality = "normal"; scrap += Salv("smithAlt", "qualityUpgrade", "crude", "scrap"); }
                if (it.Rarity == "normal") { scrap += Salv("smithAlt", "socketPunch", "perSocket", "scrap"); it.Sockets += 1; }
                var cost = e.Price + scrap * cheapestScrap;
                Assert.Less(Hideout.SellPrice(it), cost);
                worst = Math.Max(worst, Hideout.SellPrice(it) / cost);
            }
            Row("상인 구매 → (분해 고철로) 품질·각인 홈 → 판매", "구매가 + 고철 값", $"최대 {JsFmt.Fixed(worst * 100, 0)}%", worst < 1);
            var best = Items.CreateItem("expedition_cleaver", "unique"); best.Quality = "crude";
            var before = Hideout.SellPrice(best); best.Quality = "normal"; var gain = Hideout.SellPrice(best) - before;
            Row("(참고) 주운 조잡한 유니크를 고철 6개로 보통 품질 → 판매", $"고철 6개 ≈ {JsMath.Round(6 * cheapestScrap)}골드", $"+{gain} (아이템당 1회, 순환 아님)", true);
        }
        [Test] public void 골드로_대장간_판매_비용이_더_크다()
        {
            var it = Items.CreateItem("expedition_cleaver", "normal"); it.Sockets = 0;
            var pc = Blacksmith.SocketPunchCost(it); var before = Hideout.SellPrice(it); it.Sockets = 1; var g1 = Hideout.SellPrice(it) - before;
            Assert.Less(g1, pc);
            var u = Items.CreateItem("expedition_cleaver", "unique"); u.Sockets = 6; u.Quality = "superior";
            var qi = Blacksmith.QualityUpgradeInfo(u); var b2 = Hideout.SellPrice(u); u.Quality = "elite"; var g2 = Hideout.SellPrice(u) - b2;
            Assert.Less(g2, qi.Cost);
            Row("골드로 각인 홈 파기 → 판매", pc, $"+{g1}", g1 < pc);
            Row("골드로 품질 올리기(상급→정예, 성공 시) → 판매", qi.Cost, $"+{g2}", g2 < qi.Cost);
        }
        [Test] public void 도박상_판매_어떤_결과도_가격보다_싸다()
        {
            var p = Save.DefaultProfile(); double worst = 0;
            foreach (var slot in new[] { "weapon", "helm", "armor", "shield", "gloves", "amulet", "ring", "belt", "boots" })
            {
                var price = Gamble.GamblerPrice(p, new GamblerPick { Slot = slot });
                var top = Items.CreateItem("expedition_cleaver", "unique"); top.Quality = "elite"; top.Sockets = 6;
                worst = Math.Max(worst, Hideout.SellPrice(top) / price);
                Assert.Less(Hideout.SellPrice(top), price);
            }
            Row("도박상 구매 → 판매 (최고 결과 가정)", "가격 100%", $"최대 {JsFmt.Fixed(worst * 100, 0)}%", worst < 1);
        }
        [Test] public void 현장_감정_키트_구매_판매()
        {
            var sc = Items.CreateConsumable("identify_scroll");
            Assert.Less(Hideout.SellPrice(sc), GameData.HIDEOUT.IdentifyScroll.Price);
            Row("현장 감정 키트 구매 → 판매", GameData.HIDEOUT.IdentifyScroll.Price, Hideout.SellPrice(sc), true);
        }
        [Test] public void 안전_주머니_창고_가득_환급은_구매가보다_작다()
        {
            var p = Save.DefaultProfile(); p.Gold = 1e6;
            Hideout.RefreshStock(p, new Rng(11));
            var i = p.Vendor.Stock.FindIndex(e => e.Item is EquipItem);
            var price = p.Vendor.Stock[i].Price;
            var it = (EquipItem)Hideout.BuyStock(p, i).Item; p.Stash.Remove(it.Uid);
            p.Stash = new Inventory(1, 1); p.Stash.Add(Items.CreateConsumable("identify_scroll"));
            p.SafePouch = new Inventory(4, 4); Assert.IsTrue(p.SafePouch.Add(it)); Extraction.GrantBasicKit(p);
            var g0 = p.Gold; Extraction.DepartLoadout(p);
            var refund = p.Gold - g0;
            Assert.Less(refund, price);
            Row("상인 구매 → 안전 주머니 → 창고 가득 환급", price, refund, refund < price);
        }
        [Test] public void 표_출력()
        {
            lock (rows)
            {
                foreach (var r in rows) { var line = $"{r.path} | {r.inn} | {r.outp} | {(r.ok ? "순환 없음" : "★ 이득 순환")}"; try { TestContext.WriteLine(line); } catch (Exception) { Console.WriteLine(line); } }
                Assert.IsTrue(rows.All(r => r.ok));
            }
        }
    }
}
