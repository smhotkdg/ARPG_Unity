// 웹 tests/*.test.ts 이식 (7): blacksmith · extraction
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests.Ported
{
    /// <summary>tests/blacksmith.test.ts</summary>
    public class BlacksmithTests
    {
        const int N = 100_000;
        [SetUp] public void Init() => T.Reset();
        static double B(params string[] path) { JToken t = Blacksmith.BLACKSMITH; foreach (var k in path) t = t[k]; return (double)t; }
        static EquipItem RwItem(string id, string quality = "normal")
        {
            var rw = GameData.GetRuneword(id);
            var b = GameData.BASES.First(x => x.Slot == rw.Slot && x.MaxSockets + GameData.GetQuality(quality).SocketBonus >= rw.Sockets);
            var it = Items.CreateItem(b.Id, "normal", rw.Sockets);
            it.Quality = quality;
            foreach (var r in rw.Runes) Runewords.SocketRune(it, r, new Rng(1));
            return it;
        }

        [Test] public void 룬_24종_효과와_표시_문구()
        {
            Assert.AreEqual(24, GameData.RUNES.Count);
            foreach (var r in GameData.RUNES)
            {
                Assert.IsTrue(Items.RuneImplemented(r.Id), r.Id);
                Assert.Greater(r.Weapon.Count + r.Armor.Count, 0);
                foreach (var e in r.Weapon.Concat(r.Armor)) Assert.IsTrue(StatCalc.STAT_LABELS.ContainsKey(e.Stat), $"{r.Id}.{e.Stat}");
            }
        }
        [Test] public void 상급_룬은_같은_스탯에서_하급보다_강하다()
        {
            double V(string id, string stat) => GameData.RUNES.First(r => r.Id == id).Weapon.FirstOrDefault(e => e.Stat == stat)?.Value ?? 0;
            Assert.Greater(V("kings_spear", "critChance"), 0);
            Assert.Greater(V("feathered_serpent", "moveSpeedPct"), GameData.RUNES.First(r => r.Id == "falcon").Armor.First(e => e.Stat == "moveSpeedPct").Value);
        }
        [Test] public void 룬워드_룬_개수_효과_범위_베이스()
        {
            Assert.AreEqual(11, GameData.RUNEWORDS.Count);
            foreach (var rw in GameData.RUNEWORDS)
            {
                Assert.AreEqual(rw.Sockets, rw.Runes.Count);
                foreach (var e in rw.Effects) { Assert.LessOrEqual(e.Value[0], e.Value[1]); Assert.IsTrue(StatCalc.STAT_LABELS.ContainsKey(e.Stat)); }
                Assert.IsTrue(GameData.BASES.Any(b => b.Slot == rw.Slot && b.MaxSockets >= rw.Sockets), rw.Id);
            }
            T.Eq(new[] { "moon", "wing", "moon" }, GameData.GetRuneword("moon_oath").Runes);
        }
        [Test] public void 새_스탯이_computeStats에_반영된다()
        {
            var eq = Save.EmptyEquipment();
            var a = Items.CreateItem("leather_vest");
            a.Affixes = new List<AffixRoll> { new AffixRoll { Stat = "allRes", Value = 20 }, new AffixRoll { Stat = "hpRegenPct", Value = 100 }, new AffixRoll { Stat = "damageReductionPct", Value = 90 } };
            eq["armor"] = a;
            var s = StatCalc.ComputeStats(new StatInput { Level = 1, Equipment = eq });
            Assert.AreEqual(20, s.FireRes); Assert.AreEqual(20, s.ColdRes);
            T.Close(2.8, s.HpRegen, 5);
            Assert.AreEqual(50, s.DamageReductionPct);
        }
        [Test] public void 품질_확률()
        {
            var rng = new Rng(11); var counts = new Dictionary<string, int>();
            for (int i = 0; i < N; i++) { var q = Items.RollQuality(rng); counts[q] = (counts.TryGetValue(q, out var v) ? v : 0) + 1; }
            var total = GameData.QUALITIES.Sum(q => q.Chance);
            foreach (var q in GameData.QUALITIES) Assert.LessOrEqual(Math.Abs(counts[q.Id] / (double)N * 100 - q.Chance / total * 100), 1);
        }
        [Test] public void 품질_배율과_정교_소켓()
        {
            double Pd(string q) { var w = Items.CreateItem("dig_pickaxe"); w.Quality = q; var eq = Save.EmptyEquipment(); eq["weapon"] = w; return StatCalc.ComputeStats(new StatInput { Level = 1, Equipment = eq }).MaxDamage; }
            Assert.Less(Pd("crude"), Pd("normal"));
            Assert.Greater(Pd("elite"), Pd("superior"));
            var e = Items.CreateItem("dig_pickaxe"); e.Quality = "elite";
            Assert.AreEqual(5, Items.MaxSocketsFor(e));
        }
        [Test] public void 생성된_아이템에_품질이_붙는다()
        {
            var rng = new Rng(4);
            for (int i = 0; i < 200; i++) Assert.IsNotNull(Items.GenerateItem(rng).Quality);
        }
        [Test] public void 완성_시_굴린_값은_범위_안()
        {
            var rng = new Rng(21);
            foreach (var q in new[] { "normal", "superior", "elite" })
            {
                var it = RwItem("sun_ember", q);
                for (int k = 0; k < 2000; k++)
                {
                    Runewords.RollRunewordValues(it, rng);
                    var effs = GameData.GetRuneword("sun_ember").Effects;
                    for (int i = 0; i < effs.Count; i++)
                    {
                        var (lo, hi) = Runewords.RollRange(it, i);
                        Assert.GreaterOrEqual(it.RwRolls[i], lo); Assert.LessOrEqual(it.RwRolls[i], hi);
                        Assert.AreEqual(effs[i].Value[1], hi);
                        if (q == "normal") Assert.AreEqual(effs[i].Value[0], lo); else Assert.Greater(lo, effs[i].Value[0]);
                    }
                }
            }
        }
        [Test] public void 모든_값이_최대면_완벽()
        {
            var it = RwItem("sun_ember");
            it.RwRolls = GameData.GetRuneword("sun_ember").Effects.Select(e => e.Value[1]).ToList();
            Assert.IsTrue(Runewords.IsPerfectRuneword(it));
            it.RwRolls[0]--;
            Assert.IsFalse(Runewords.IsPerfectRuneword(it));
        }
        [Test] public void 소켓_뚫기()
        {
            var p = Save.DefaultProfile(); p.Gold = 1e6;
            var it = Items.CreateItem("rusty_machete", "normal", 0);
            double prev = 0;
            while (Blacksmith.CanPunch(it) == null) { var c = Blacksmith.SocketPunchCost(it); Assert.Greater(c, prev); prev = c; Assert.IsTrue(Blacksmith.PunchSocket(p, it).Ok); }
            Assert.AreEqual(Items.MaxSocketsFor(it), it.Sockets);
            Assert.IsFalse(Blacksmith.PunchSocket(p, it).Ok);
            Assert.IsNotNull(Blacksmith.CanPunch(Items.CreateItem("rusty_machete", "magic")));
            Assert.IsFalse(Blacksmith.PunchSocket(Save.DefaultProfile(), Items.CreateItem("dig_pickaxe")).Ok);
        }
        [Test] public void 품질_올리기()
        {
            var rng = new Rng(5); int ok = 0, failN = 0;
            for (int i = 0; i < 2000; i++)
            {
                var p = Save.DefaultProfile(); p.Gold = 10000;
                var it = Items.CreateItem("pith_helmet"); it.Quality = "normal";
                var r = Blacksmith.UpgradeQuality(p, it, rng);
                Assert.AreEqual(10000 - B("qualityUpgrade", "cost", "normal"), p.Gold);
                if (r.Ok && r.Success == true) { ok++; Assert.AreEqual("superior", it.Quality); } else { failN++; Assert.AreEqual("normal", it.Quality); }
            }
            Assert.Less(Math.Abs(ok / 2000.0 - B("qualityUpgrade", "chance", "normal")), 0.04);
            Assert.Greater(failN, 0);
            var top = Items.CreateItem("pith_helmet"); top.Quality = "elite";
            Assert.IsFalse(Blacksmith.UpgradeQuality(Save.DefaultProfile(), top, rng).Ok);
        }
        [Test] public void 룬워드_해체()
        {
            T.Eq(new[] { 1, 1, 1, 2, 2 }, new double[] { 1, 2, 3, 4, 5 }.Select(Blacksmith.DismantleRecoverCount).ToArray());
            var rng = new Rng(8);
            var p = Save.DefaultProfile(); p.Gold = 1000;
            var it = RwItem("storm_gate");
            var before = new List<string>(it.Socketed);
            Assert.IsTrue(Blacksmith.Dismantle(p, it, rng).Ok);
            Assert.IsNull(it.Runeword); Assert.AreEqual(0, it.Socketed.Count); Assert.AreEqual(4, it.Sockets);
            var got = p.RuneStorage.SelectMany(kv => Enumerable.Repeat(kv.Key, (int)kv.Value)).ToList();
            Assert.AreEqual(2, got.Count);
            foreach (var g in got) CollectionAssert.Contains(before, g);
            Assert.AreEqual(1000 - B("dismantle", "cost"), p.Gold);
        }
        [Test] public void 재련()
        {
            var rng = new Rng(9);
            var p = Save.DefaultProfile(); p.Gold = 1000;
            var it = RwItem("sun_ember");
            Assert.IsFalse(Blacksmith.Reroll(p, it, rng).Ok);
            Assert.AreEqual(1000, p.Gold);
            Save.AddRunes(p, new[] { "flame", "flame" });
            Assert.IsTrue(Blacksmith.Reroll(p, it, rng).Ok);
            Assert.AreEqual(1000 - B("reroll", "cost"), p.Gold);
            Assert.AreEqual(1, p.RuneStorage["flame"]);
        }
        [Test] public void 창고_확장()
        {
            var p = Save.DefaultProfile(); p.Gold = 1e7;
            var rows0 = p.Stash.Rows; double prev = 0; var max = B("stashExpand", "maxPurchases");
            for (int i = 0; i < max; i++) { var c = Blacksmith.StashExpandCost(p).Value; Assert.Greater(c, prev); prev = c; Assert.IsTrue(Blacksmith.ExpandStash(p).Ok); }
            Assert.AreEqual(rows0 + max, p.Stash.Rows);
            Assert.IsNull(Blacksmith.StashExpandCost(p));
            Assert.IsFalse(Blacksmith.ExpandStash(p).Ok);
        }
    }

    /// <summary>tests/extraction.test.ts</summary>
    public class ExtractionTests
    {
        const int N = 100_000;
        [SetUp] public void Init() => T.Reset();
        static RunHaul Haul()
        {
            var eq = Save.EmptyEquipment(); eq["weapon"] = Items.CreateItem("dig_pickaxe", "rare"); eq["armor"] = Items.CreateItem("leather_vest", "normal", 2);
            return new RunHaul { Equipment = eq, Bag = new Inventory(10, 6), Safe = new Inventory(GameData.ECONOMY.SafePouch.Cols, GameData.ECONOMY.SafePouch.Rows), Gold = 123 };
        }
        static List<string> EquipBases(Inventory inv) => inv.AllItems().Select(i => i is EquipItem e ? e.BaseId : null).ToList();

        [Test] public void v1에서_v2_마이그레이션()
        {
            var kv = new MemorySaveStore();
            kv.SetItem(Save.SAVE_KEY_V1, new JObject
            {
                ["version"] = 1, ["runeStorage"] = new JObject { ["scarab"] = 2 }, ["codex"] = new JArray("sun_ember"), ["hints"] = new JObject { ["moon_oath"] = 2 }, ["fragments"] = 4, ["pouch"] = new JArray("scarab", "flame"),
                ["stats"] = new JObject { ["runs"] = 7, ["bossKills"] = 2, ["deaths"] = 3 }, ["settings"] = new JObject { ["controlMode"] = "classic" },
            }.ToString());
            var p = Save.LoadProfile(kv);
            Assert.AreEqual(2, p.Version);
            T.Eq(new { scarab = 3, flame = 1 }, p.RuneStorage);
            Assert.AreEqual(0, p.Pouch.Count);
            T.Eq(new[] { "sun_ember" }, p.Codex);
            T.Eq(new { moon_oath = 2 }, p.Hints);
            Assert.AreEqual(4, p.Fragments);
            T.Match(new { runs = 7, bossKills = 2, deaths = 3, maxDepth = 0, extracts = 0 }, p.Stats);
            Assert.AreEqual("classic", p.Settings.ControlMode);
            Assert.AreEqual(0, p.Gold);
            Assert.AreEqual(GameData.ECONOMY.Stash.Cols, p.Stash.Cols); Assert.AreEqual(GameData.ECONOMY.Stash.Rows, p.Stash.Rows);
            Assert.IsNotNull(kv.GetItem(Save.SAVE_KEY));
        }
        [Test] public void 아이템_직렬화_왕복()
        {
            var rng = new Rng(3);
            for (int i = 0; i < 300; i++)
            {
                var it = Items.GenerateItem(rng, new GenOptions { Depth = 1 + (i % 4) });
                var back = Items.DeserializeItem(Items.SerializeItem(it));
                Assert.AreNotEqual(it.Uid, back.Uid);
                var a = (JObject)Json.From(back); var b = (JObject)Json.From(it); a.Remove("uid"); b.Remove("uid");
                T.Eq(b, a);
            }
        }
        [Test] public void 프로필_왕복()
        {
            var kv = new MemorySaveStore();
            var p = Save.DefaultProfile();
            p.Gold = 500;
            p.Loadout["weapon"] = Items.CreateItem("dig_pickaxe", "magic");
            for (int i = 0; i < 5; i++) p.Stash.Add(Items.CreateItem("pith_helmet", "normal", 2));
            Save.SaveProfile(p, kv);
            var q = Save.LoadProfile(kv);
            Assert.AreEqual(500, q.Gold);
            Assert.AreEqual("dig_pickaxe", q.Loadout.Weapon?.BaseId);
            T.Eq(p.Stash.Entries.Select(e => new[] { e.X, e.Y }).ToArray(), q.Stash.Entries.Select(e => new[] { e.X, e.Y }).ToArray());
            var uids = new[] { q.Loadout.Weapon.Uid }.Concat(q.Stash.Entries.Select(e => e.Item.Uid)).ToList();
            Assert.AreEqual(uids.Count, uids.Distinct().Count());
        }
        [Test] public void 탈출_전부_계정으로()
        {
            var p = Save.DefaultProfile(); var h = Haul();
            h.Bag.Add(Items.CreateItem("pith_helmet", "magic")); h.Bag.Add(Items.CreateRune("flame"));
            h.Safe.Add(Items.CreateRune("scarab"));
            var s = Extraction.SettleExtract(p, h);
            Assert.AreEqual("dig_pickaxe", p.Loadout.Weapon?.BaseId);
            Assert.AreEqual("leather_vest", p.Loadout["armor"]?.BaseId);
            T.Eq(new[] { "pith_helmet" }, EquipBases(p.Stash));
            T.Eq(new { flame = 1, scarab = 1 }, p.RuneStorage);
            Assert.AreEqual(123, p.Gold);
            Assert.AreEqual(0, s.Lost.Count);
            Assert.AreEqual(5, s.Kept.Count);
            Assert.AreEqual(1, p.Stats.Extracts);
        }
        [Test] public void 사망_안전_주머니만_남는다()
        {
            var p = Save.DefaultProfile(); var h = Haul();
            h.Bag.Add(Items.CreateItem("pith_helmet", "magic")); h.Bag.Add(Items.CreateRune("flame"));
            h.Safe.Add(Items.CreateItem("leather_gloves", "rare"));
            Assert.IsFalse(h.Safe.Add(Items.CreateRune("scarab")));
            var s = Extraction.SettleDeath(p, h);
            Assert.IsNull(p.Loadout.Weapon);
            Assert.AreEqual(0, p.RuneStorage.Count);
            T.Eq(new[] { "leather_gloves" }, EquipBases(p.Stash));
            Assert.AreEqual(0, p.Gold);
            Assert.AreEqual(123, s.GoldLost);
            Assert.AreEqual(4, s.Lost.Count);
            Assert.AreEqual(1, p.Stats.Deaths);
        }
        [Test] public void 창고가_가득_차면_임시_보관함으로()
        {
            var p = Save.DefaultProfile();
            while (p.Stash.Add(Items.CreateItem("pith_helmet", "normal"))) { }
            var h = Haul();
            h.Bag.Add(Items.CreateItem("pith_helmet", "rare"));
            var s = Extraction.SettleExtract(p, h);
            Assert.AreEqual(0, s.AutoSold.Count);
            Assert.GreaterOrEqual(s.Overflow.Count, 1);
            Assert.AreEqual(s.Overflow.Count, p.Overflow.Count);
            Assert.AreEqual(123, p.Gold);
            Assert.IsTrue(Salvage.OverflowBlocksDeparture(p));
        }
        [Test] public void 기본_보급()
        {
            var p = Save.DefaultProfile();
            var dep = Extraction.DepartLoadout(p);
            Assert.IsTrue(dep.AutoKit);
            Assert.AreEqual("rusty_machete", dep.Equipment.Weapon?.BaseId);
            Assert.AreEqual("khaki_coveralls", dep.Equipment["armor"]?.BaseId);
            Assert.AreEqual("leather_shield", dep.Equipment.Shield?.BaseId);
            for (int i = 0; i < 20; i++) { p.Loadout = Save.EmptyEquipment(); Assert.AreEqual(3, Extraction.GrantBasicKit(p)); }
            Assert.AreEqual("rusty_machete", p.Loadout.Weapon?.BaseId);
        }
        [Test] public void 출발_시_안전_주머니에_남은_것은_창고로()
        {
            var p = Save.DefaultProfile();
            p.SafePouch.Add(Items.CreateRune("bull")); p.SafePouch.Add(Items.CreateRune("flame"));
            Extraction.DepartLoadout(p);
            Assert.AreEqual(0, p.SafePouch.Entries.Count);
            T.Eq(new { bull = 1, flame = 1 }, p.RuneStorage);
            p.SafePouch.Add(Items.CreateItem("leather_gloves", "normal"));
            Extraction.DepartLoadout(p);
            Assert.AreEqual(1, p.Stash.AllItems().Count);
        }
        [Test] public void storeItem_룬은_룬_창고_장비는_창고()
        {
            var p = Save.DefaultProfile();
            Assert.IsTrue(Save.StoreItem(p, Items.CreateRune("moon")));
            Assert.IsTrue(Save.StoreItem(p, Items.CreateItem("leather_shield")));
            Assert.AreEqual(1, p.RuneStorage["moon"]);
            Assert.AreEqual(1, p.Stash.AllItems().Count);
        }
        [Test] public void 깊이_공식()
        {
            T.Eq(new[] { 1, 1.3, 1.6, 1.9, 2.5 }, new[] { 1, 2, 3, 4, 6 }.Select(d => double.Parse(JsFmt.Fixed(GameData.GetDepth(d).MonsterMul, 2), System.Globalization.CultureInfo.InvariantCulture)).ToArray());
            Assert.AreEqual(GameData.GetDepth(4).MaxSockets, GameData.GetDepth(6).MaxSockets);
        }
        [Test] public void 룬_등급_분포()
        {
            foreach (var depth in new[] { 1, 2, 3, 4 })
            {
                var rng = new Rng(100 + depth); var counts = new Dictionary<string, int>();
                for (int i = 0; i < N; i++) { var t = GameData.GetRune(Items.RollRune(rng, depth)).Tier; counts[t] = (counts.TryGetValue(t, out var v) ? v : 0) + 1; }
                var w = Items.RuneTierWeights(depth); var total = w.Values.Sum();
                foreach (var kv in w) Assert.LessOrEqual(Math.Abs((counts.TryGetValue(kv.Key, out var v) ? v : 0) / (double)N * 100 - kv.Value / total * 100), 1);
                foreach (var t in counts.Keys) Assert.Greater(w.Get(t, 0), 0);
            }
        }
        [Test] public void 효과가_없는_룬은_드랍되지_않는다()
        {
            var rng = new Rng(9);
            for (int i = 0; i < 20000; i++) Assert.IsTrue(Items.RuneImplemented(Items.RollRune(rng, 4)));
        }
        [Test] public void 소켓_상한_깊이별_maxSockets_이하()
        {
            foreach (var depth in new[] { 1, 2, 3 })
            {
                var rng = new Rng(50 + depth);
                for (int i = 0; i < 20000; i++) Assert.LessOrEqual(Items.GenerateItem(rng, new GenOptions { Depth = depth, Rarity = "normal", BaseId = "canvas_duster" }).Sockets, GameData.GetDepth(depth).MaxSockets);
            }
        }
        [Test] public void 심층_전용_유니크는_깊이_4_이상에서만()
        {
            var deep = GameData.UNIQUES.Where(u => (u.MinDepth ?? 1) >= 4).Select(u => u.Id).ToList();
            Assert.GreaterOrEqual(deep.Count, 1);
            var rng = new Rng(77); bool seenDeep = false;
            for (int i = 0; i < 4000; i++)
            {
                CollectionAssert.DoesNotContain(deep, Items.GenerateItem(rng, new GenOptions { Rarity = "unique", Depth = 3 }).UniqueId);
                if (deep.Contains(Items.GenerateItem(rng, new GenOptions { Rarity = "unique", Depth = 4 }).UniqueId)) seenDeep = true;
            }
            Assert.IsTrue(seenDeep);
        }
        [Test] public void 깊이_3_이상_체력_구슬_고문서_조각()
        {
            double Rate(int depth, string type) { var rng = new Rng(depth * 13); int n = 0; const int M = 40000; for (int i = 0; i < M; i++) if (Items.RollDrops(rng, "elite", new DropContext { Depth = depth }).Any(d => d.Type == type)) n++; return n / (double)M; }
            T.Close(0.5, Rate(3, "globe"), 1);
            T.Close(0.35, Rate(1, "fragment"), 1);
            T.Close(0.7, Rate(3, "fragment"), 1);
        }
    }
}
