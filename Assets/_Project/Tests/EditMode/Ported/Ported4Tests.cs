// 웹 tests/*.test.ts 이식 (4): breakables · runewords · salvage
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests.Ported
{
    /// <summary>tests/breakables.test.ts</summary>
    public class BreakablesTests
    {
        const int N = 100_000;
        [SetUp] public void Init() => T.Reset();
        static Dictionary<string, double> Pct(IEnumerable<KeyValuePair<string, double>> w) { var l = w.ToList(); var t = l.Sum(x => x.Value); return l.ToDictionary(x => x.Key, x => x.Value / t * 100); }
        static IEnumerable<KeyValuePair<string, double>> Obj(JToken o) => ((JObject)o).Properties().Select(p => new KeyValuePair<string, double>(p.Name, (double)p.Value));

        [TestCase("common")][TestCase("uncommon")][TestCase("rare")]
        public void 결과_분포가_공개_가중치와_같다(string tier)
        {
            var r = new Rng(31 + tier.Length); var c = new Dictionary<string, int>();
            for (int i = 0; i < N; i++) { var o = Breakables.RollBreakableDrops(r, tier, 2).Outcome; c[o] = (c.TryGetValue(o, out var v) ? v : 0) + 1; }
            foreach (var kv in Pct(Obj(Breakables.BREAKABLES["drops"][tier]["outcomes"]))) Assert.LessOrEqual(Math.Abs((c.TryGetValue(kv.Key, out var v) ? v : 0) / (double)N * 100 - kv.Value), 1, kv.Key);
        }
        [Test] public void 드묾은_골드_항상_추가_흔함의_nothing은_빈손()
        {
            var r = new Rng(5);
            for (int i = 0; i < 300; i++)
            {
                Assert.IsTrue(Breakables.RollBreakableDrops(r, "rare", 3).Drops.Any(x => x.Type == "gold"));
                var c = Breakables.RollBreakableDrops(r, "common", 1);
                Assert.AreEqual(c.Outcome == "nothing" ? 0 : 1, c.Drops.Count);
            }
        }
        [TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)]
        public void 등급_위험_오브젝트_비율(int depth)
        {
            var r = new Rng(depth * 7); int hz = 0, normal = 0; var tc = new Dictionary<string, int>(); var kinds = new Dictionary<string, int>();
            for (int i = 0; i < N; i++)
            {
                var b = Breakables.RollBreakable(r, depth);
                if (b.Hazard != null) { hz++; kinds[b.Hazard] = (kinds.TryGetValue(b.Hazard, out var v) ? v : 0) + 1; Assert.AreEqual(true, b.Type.CanHazard); Assert.AreEqual("common", b.Type.Tier); continue; }
                normal++; tc[b.Type.Tier] = (tc.TryGetValue(b.Type.Tier, out var w) ? w : 0) + 1;
                Assert.AreEqual(Math.Min(depth, 4) - 1, b.Type.Biome);
            }
            Assert.LessOrEqual(Math.Abs((double)hz / N * 100 - Breakables.HazardChance(depth) * 100), 1);
            foreach (var kv in Pct(Breakables.TierWeights(depth))) Assert.LessOrEqual(Math.Abs((tc.TryGetValue(kv.Key, out var v) ? v : 0) / (double)normal * 100 - kv.Value), 1, kv.Key);
            Assert.LessOrEqual(Math.Abs((kinds.TryGetValue("cursed", out var cu) ? cu : 0) / (double)hz * 100 - 50), 3);
            Assert.Greater(Breakables.HazardChance(4), Breakables.HazardChance(1));
        }
        [Test] public void 모든_바이옴에_흔함_드묾_위장_가능()
        {
            for (int b = 0; b < 4; b++)
            {
                Assert.IsTrue(Breakables.BREAKABLE_TYPES.Any(t => t.Biome == b && t.Tier == "common" && t.CanHazard == true));
                Assert.IsTrue(Breakables.BREAKABLE_TYPES.Any(t => t.Biome == b && t.Tier == "rare"));
            }
            Assert.AreEqual("rare", Breakables.GetBreakableType("gilded_jar").Tier);
        }
        [Test] public void 배치는_통로를_막지_않는다_200개_시드()
        {
            var clearance = (double)Breakables.BREAKABLES["startClearance"];
            for (int seed = 1; seed <= 200; seed++)
            {
                var r = new Rng(seed);
                var m = MapGen.GenerateField(r);
                foreach (var room in m.Rooms) foreach (var c in MapGen.DecorationSpots(m, room)) m.Set(c.X, c.Y, 0);
                int depth = 1 + (seed % 4);
                var list = Breakables.PlaceBreakables(m, r, depth);
                var lo = (double)Breakables.BREAKABLES["perRoomByDepth"][depth - 1][0];
                Assert.GreaterOrEqual(list.Count, Math.Min(lo, 2) * m.Rooms.Count * 0.5, $"seed {seed}");
                var keys = new List<Vec> { m.Start, m.Exit }; if (m.Extract != null) keys.Add(m.Extract);
                foreach (var b in list)
                {
                    Assert.IsTrue(m.IsFloor(b.X, b.Y));
                    Assert.IsTrue(m.Rooms.Any(room => Breakables.EdgeSpots(m, room).Any(c => c.X == b.X && c.Y == b.Y)), $"seed {seed} ({b.X},{b.Y})");
                    foreach (var k in keys) Assert.GreaterOrEqual(JsMath.Hypot(k.X - b.X, k.Y - b.Y), clearance);
                }
                foreach (var b in list) m.Set(b.X, b.Y, 0);
                var d = MapGen.BfsDistances(m, m.Start);
                foreach (var room in m.Rooms) { var c = m.RoomCenter(room); Assert.GreaterOrEqual(d[(int)(c.Y * m.Width + c.X)], 0, $"seed {seed}"); }
                Assert.Greater(d[(int)(m.Exit.Y * m.Width + m.Exit.X)], 0);
                if (m.Extract != null) Assert.Greater(d[(int)(m.Extract.Y * m.Width + m.Extract.X)], 0);
                if (seed <= 50) for (int y = 0; y < m.Height; y++) for (int x = 0; x < m.Width; x++)
                        {
                            if (!m.IsFloor(x, y)) continue;
                            int h = 1; for (int k = 1; m.IsFloor(x - k, y); k++) h++; for (int k = 1; m.IsFloor(x + k, y); k++) h++;
                            int v = 1; for (int k = 1; m.IsFloor(x, y - k); k++) v++; for (int k = 1; m.IsFloor(x, y + k); k++) v++;
                            Assert.GreaterOrEqual(Math.Max(h, v), 3, $"seed {seed} ({x},{y})");
                        }
            }
        }
        [Test] public void 후원_재단_의뢰_파괴_오브젝트()
        {
            var p = Save.DefaultProfile();
            p.Quests = new List<Quest> { new Quest { Id = 1, Type = "breakables", Count = 12, Done = false }, new Quest { Id = 2, Type = "rareBreakable", Done = false } };
            RunReport Rep(string outcome, double brk, double rare) => new RunReport { Via = "boss", Depth = 1, Elites = 0, BowBoss = false, RunewordWorn = false, Value = 0, Outcome = outcome, Breakables = brk, RareOpened = rare };
            Assert.AreEqual(0, Hideout.EvaluateQuests(p, Rep("death", 30, 2)).Count);
            Assert.AreEqual(0, Hideout.EvaluateQuests(p, Rep("extract", 11, 0)).Count);
            var done = Hideout.EvaluateQuests(p, Rep("extract", 12, 1));
            T.Eq(new[] { "breakables", "rareBreakable" }, done.Select(q => q.Type).ToArray());
            StringAssert.Contains("파괴 오브젝트 12개", Hideout.DescribeQuest(p.Quests[0]));
        }
    }

    /// <summary>tests/runewords.test.ts</summary>
    public class RunewordsTests
    {
        [SetUp] public void Init() => T.Reset();

        [Test] public void 정확한_순서로_채우면_룬워드()
        {
            var w = Items.CreateItem("rusty_machete", "normal", 2);
            var r1 = Runewords.SocketRune(w, "flame"); Assert.IsTrue(r1.Ok); Assert.IsNull(r1.Runeword);
            var r = Runewords.SocketRune(w, "falcon");
            Assert.IsTrue(r.Ok); Assert.AreEqual("sun_ember", r.Runeword?.Id);
            Assert.AreEqual("sun_ember", w.Runeword);
            Assert.AreEqual("태양신의 불씨", w.Name);
        }
        [Test] public void 순서가_틀리면_룬워드_아님()
        {
            var w = Items.CreateItem("rusty_machete", "normal", 2);
            Runewords.SocketRune(w, "falcon"); Runewords.SocketRune(w, "flame");
            Assert.IsNull(w.Runeword);
            T.Eq(new[] { "falcon", "flame" }, w.Socketed);
        }
        [Test] public void 소켓_수가_다르면_룬워드_아님()
        {
            var w = Items.CreateItem("dig_pickaxe", "normal", 3);
            Runewords.SocketRune(w, "flame"); Runewords.SocketRune(w, "falcon");
            Assert.IsNull(Runewords.MatchRuneword(w));
            Runewords.SocketRune(w, "scarab");
            Assert.IsNull(w.Runeword);
        }
        [Test] public void 베이스_부위가_다르면_룬워드_아님()
        {
            var h = Items.CreateItem("iron_plate_shield", "normal", 3);
            foreach (var r in new[] { "scarab", "scales", "ankh" }) Runewords.SocketRune(h, r);
            Assert.IsNull(h.Runeword);
            var helm = Items.CreateItem("pith_helmet", "normal", 3);
            foreach (var r in new[] { "scarab", "scales", "ankh" }) Runewords.SocketRune(helm, r);
            Assert.AreEqual("pharaoh_wealth", helm.Runeword);
        }
        [Test] public void 가시_왕관_서리_맹세()
        {
            var s = Items.CreateItem("iron_plate_shield", "normal", 3);
            foreach (var r in new[] { "scorpion", "bull", "scorpion" }) Runewords.SocketRune(s, r);
            Assert.AreEqual("scorpion_crown", s.Runeword);
            var a = Items.CreateItem("leather_vest", "normal", 3);
            foreach (var r in new[] { "moon", "wing", "moon" }) Runewords.SocketRune(a, r);
            Assert.AreEqual("moon_oath", a.Runeword);
            var old = Items.CreateItem("leather_vest", "normal", 3);
            foreach (var r in new[] { "moon", "ankh", "moon" }) Runewords.SocketRune(old, r);
            Assert.IsNull(old.Runeword);
        }
        [Test] public void 일반_등급이_아니면_장착_불가_가득_차면_불가()
        {
            Assert.IsFalse(Runewords.SocketRune(Items.CreateItem("pith_helmet", "magic", 0), "scarab").Ok);
            var w = Items.CreateItem("rusty_machete", "normal", 2);
            Runewords.SocketRune(w, "scarab"); Runewords.SocketRune(w, "scarab");
            Assert.IsFalse(Runewords.SocketRune(w, "scarab").Ok);
        }
        [Test] public void 조각마다_힌트_단계_공개()
        {
            var p = Save.DefaultProfile();
            var a = Save.AddFragment(p); var b = Save.AddFragment(p); var c = Save.AddFragment(p);
            T.Eq(new[] { 1, 2, 3 }, new[] { a.Level, b.Level, c.Level });
            Assert.AreEqual(a.RunewordId, b.RunewordId);
            var d = Save.AddFragment(p);
            Assert.AreNotEqual(a.RunewordId, d.RunewordId);
            Assert.AreEqual(1, d.Level);
        }
        [Test] public void 발견한_룬워드는_힌트_대상에서_제외()
        {
            var p = Save.DefaultProfile();
            foreach (var rw in GameData.RUNEWORDS) Assert.IsTrue(Save.DiscoverRuneword(p, rw.Id));
            Assert.IsFalse(Save.DiscoverRuneword(p, "sun_ember"));
            Assert.IsNull(Save.AddFragment(p)?.RunewordId);
        }
        [Test] public void 저장_불러오기_왕복()
        {
            var kv = new MemorySaveStore();
            var p = Save.DefaultProfile();
            Save.AddRunes(p, new[] { "scarab", "scarab", "moon" }); Save.DiscoverRuneword(p, "sun_ember"); Save.AddFragment(p);
            Save.SaveProfile(p, kv);
            var q = Save.LoadProfile(kv);
            T.Eq(new { scarab = 2, moon = 1 }, q.RuneStorage);
            T.Eq(new[] { "sun_ember" }, q.Codex);
            Assert.AreEqual(1, q.Fragments);
        }
        [Test] public void 같은_룬_3개에서_다음_순번_1개()
        {
            var p = Save.DefaultProfile();
            Save.AddRunes(p, new[] { "scarab", "scarab", "scarab", "scarab" });
            Assert.AreEqual("bull", Save.Synthesize(p, "scarab"));
            T.Eq(new { scarab = 1, bull = 1 }, p.RuneStorage);
            Assert.IsNull(Save.Synthesize(p, "scarab"));
            Assert.AreEqual("storm", Save.SynthTarget("ankh")?.Id);
            Assert.AreEqual("abyss_gate", Save.SynthTarget("dawn_star")?.Id);
            Assert.IsNull(Save.SynthTarget("abyss_gate"));
        }
    }

    /// <summary>tests/salvage.test.ts</summary>
    public class SalvageTests
    {
        [SetUp] public void Init() => T.Reset();

        [Test] public void 등급별_재료()
        {
            var r = new Rng(1);
            T.Eq(new[] { "scrap" }, Salvage.SalvagePreview(Items.CreateItem("pith_helmet", "normal")).Mats.Keys.ToArray());
            Assert.IsNotNull(Salvage.SalvagePreview(Items.GenerateItem(r, new GenOptions { Rarity = "rare" })).Mats.Get("parts"));
            Assert.IsNotNull(Salvage.SalvagePreview(Items.GenerateItem(r, new GenOptions { Rarity = "unique" })).Mats.Get("essence"));
            var el = Items.CreateItem("pith_helmet", "normal"); el.Quality = "elite";
            Assert.AreEqual(1 + (double)Salvage.SALVAGE["qualityBonus"]["elite"], Salvage.SalvagePreview(el).Mats["scrap"][0]);
            Assert.IsNull(Salvage.SalvagePreview(new RuneItem { Uid = 1, RuneId = "flame" }));
        }
        [Test] public void 주문_장비_분해_석판_절반_회수()
        {
            var p = Save.DefaultProfile(); var r = new Rng(2);
            var sw = Items.CreateItem("rusty_machete", "normal", 2); Runewords.SocketRune(sw, "flame"); Runewords.SocketRune(sw, "falcon");
            Assert.IsFalse(string.IsNullOrEmpty(sw.Runeword));
            var res = Salvage.DoSalvage(p, sw, r);
            Assert.AreEqual(1, res.Runes.Count);
            Assert.AreEqual(1, p.Materials["essence"]);
            Assert.AreEqual(1, p.RuneStorage.Values.Sum());
        }
        [Test] public void 잠금_토글_세이브에_저장()
        {
            var p = Save.DefaultProfile(); var it = Items.CreateItem("pith_helmet", "magic"); p.Stash.Add(it);
            Assert.IsTrue(Salvage.ToggleLock(it));
            p.Materials["parts"] = 3;
            var q = Save.FromSaved(JObject.Parse(Save.ToSaved(p).ToString()));
            Assert.AreEqual(true, q.Stash.AllItems()[0].Locked);
            Assert.AreEqual(3, q.Materials["parts"]);
        }
        [Test] public void 일괄_정리_조건과_제외_이유()
        {
            var p = Save.DefaultProfile(); var r = new Rng(3);
            var junk = new List<EquipItem> { Items.CreateItem("pith_helmet", "normal"), Items.GenerateItem(r, new GenOptions { Rarity = "magic", BaseId = "leather_gloves" }) };
            var locked = Items.CreateItem("miners_cap", "normal"); locked.Locked = true;
            var rare = Items.GenerateItem(r, new GenOptions { Rarity = "rare" });
            var rw = Items.CreateItem("rusty_machete", "normal", 2); Runewords.SocketRune(rw, "flame"); Runewords.SocketRune(rw, "falcon");
            foreach (var it in junk.Concat(new[] { locked, rare, rw })) p.Stash.Add(it);
            var t = Salvage.BulkTargets(p, new BulkFilter { MaxRarity = "magic", MaxQuality = "any", UnrelatedOnly = false, NoSocketsOnly = false });
            CollectionAssert.AreEquivalent(junk.Select(x => x.Uid), t.Targets.Select(x => x.Uid));
            Assert.AreEqual(1, t.Excluded["잠금"]);
            Assert.AreEqual(1, t.Excluded["고대 주문·유니크"]);
            var res = Salvage.BulkApply(p, t.Targets, "sell", r);
            Assert.AreEqual(junk.Sum(x => Hideout.SellPrice(x)), res.Gold);
            Assert.AreEqual(3, p.Stash.AllItems().Count);
        }
        [Test] public void 지금_빌드와_관련_없는_것만()
        {
            var p = Save.DefaultProfile();
            p.Loadout["weapon"] = Items.CreateItem("rusty_machete", "normal");
            var same = Items.CreateItem("field_machete", "normal"); same.MainSkill = Weapons.MainSkillOf(p.Loadout);
            Assert.IsTrue(Salvage.RelatedToBuild(p, same));
            Assert.IsFalse(Salvage.RelatedToBuild(p, Items.CreateItem("pith_helmet", "normal")));
        }
        [Test] public void 고물상_수레()
        {
            var p = Save.DefaultProfile(); var r = new Rng(4);
            p.Stats.Extracts = 2; Assert.IsFalse(Salvage.MaybeJunkCart(p, r));
            p.Stats.Extracts = 3; Assert.IsTrue(Salvage.MaybeJunkCart(p, r));
            var o = p.JunkCart.Offers[0];
            var it = Items.GenerateItem(r, new GenOptions { Rarity = o.Rarity, BaseId = GameData.BASES.First(b => b.Slot == o.Slot).Id });
            p.Stash.Add(it);
            Assert.AreEqual(Salvage.JunkPrice(it), Salvage.SellToCart(p, 0, it));
            Assert.Greater(Salvage.JunkPrice(it), Hideout.SellPrice(it));
            Assert.AreEqual((double)Salvage.SALVAGE["junkCart"]["buysPerOffer"] - 1, o.Left);
        }
        [Test] public void 처분형_요청()
        {
            var p = Save.DefaultProfile(); var r = new Rng(5);
            var req = Salvage.MakeBulkRequest(r); req.Slot = "gloves"; req.Rarity = "magic"; req.Count = 2;
            p.Collector = new List<CollectorRequest> { req };
            var g = Enumerable.Range(0, 3).Select(_ => Items.GenerateItem(r, new GenOptions { Rarity = "magic", BaseId = "leather_gloves" })).ToList();
            g[0].Locked = true; foreach (var x in g) p.Stash.Add(x);
            CollectionAssert.DoesNotContain(Salvage.BulkCandidates(p, req).Select(x => x.Uid), g[0].Uid);
            Assert.IsTrue(Hideout.FulfillRequest(p, 0, r).Ok);
            Assert.AreEqual(1, p.Stash.AllItems().Count);
            Assert.AreEqual((double)Salvage.SALVAGE["bulk"]["reward"]["scrap"], p.Materials["scrap"]);
        }
        [Test] public void 정비_작업대_재료로_낼_수_있다()
        {
            var p = Save.DefaultProfile(); var it = Items.CreateItem("dig_pickaxe", "normal");
            var c = Salvage.AltCost("socketPunch", it);
            Assert.IsFalse(Blacksmith.PunchSocket(p, it, true).Ok);
            p.Materials["scrap"] = c.Get("scrap", 0); p.Materials["parts"] = c.Get("parts", 0);
            var g0 = p.Gold;
            Assert.IsTrue(Blacksmith.PunchSocket(p, it, true).Ok);
            Assert.AreEqual(g0, p.Gold);
            Assert.AreEqual(0, p.Materials["scrap"]);
            Assert.Greater(Blacksmith.SocketPunchCost(it), 0);
        }
    }
}
