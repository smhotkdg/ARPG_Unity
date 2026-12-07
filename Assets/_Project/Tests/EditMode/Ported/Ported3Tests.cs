// 웹 tests/*.test.ts 이식 (3): labels · drops · accessories
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests.Ported
{
    /// <summary>tests/labels.test.ts</summary>
    public class LabelsTests
    {
        static LabelInput Mk(int id, double tx, double ty, double rank = 1, bool notable = false, double w = 90)
        {
            var s = Iso.TileToScreen(tx, ty);
            return new LabelInput { Id = id, Tx = tx, Ty = ty, Sx = s.X, Sy = s.Y, W = w, H = 17, Rank = rank, Notable = notable };
        }
        static bool NoOverlap(IList<PlacedLabel> ls)
        {
            for (int i = 0; i < ls.Count; i++) for (int j = i + 1; j < ls.Count; j++)
                {
                    var a = ls[i]; var b = ls[j];
                    if (a.X < b.X + b.W && a.X + a.W > b.X && a.Y < b.Y + b.H && a.Y + a.H > b.Y) return false;
                }
            return true;
        }
        static LabelOptions O(bool showAll, int? revealed, Rect4 viewport = null) => new LabelOptions { ShowAll = showAll, Revealed = revealed, Viewport = viewport };

        [Test] public void 더미_0_6타일_안은_한_더미()
        {
            var piles = LabelLayout.BuildPiles(new List<LabelInput> { Mk(5, 0, 0), Mk(3, 0.5, 0), Mk(9, 1.0, 0), Mk(2, 4, 4) });
            T.Eq(new object[] { new object[] { 2, new[] { 2 } }, new object[] { 3, new[] { 3, 5, 9 } } }, piles.Select(p => new object[] { p.Id, p.Members }).ToArray().Select(x => JArray.FromObject(x)).ToList());
        }
        [Test] public void 같은_입력이면_항상_같은_출력()
        {
            var r = new Rng(1);
            var items = Enumerable.Range(0, 20).Select(i => { var tx = r.Range(0, 6); var ty = r.Range(0, 6); var rank = r.Int(0, 8); var nb = r.Chance(0.4); return Mk(i + 1, tx, ty, rank, nb); }).ToList();
            var a = LabelLayout.LayoutLabels(items, O(true, null));
            var rev = new List<LabelInput>(items); rev.Reverse();
            T.Eq(a, LabelLayout.LayoutLabels(rev, O(true, null)));
        }
        [Test] public void hover는_입력이_아니다()
        {
            var items = new List<LabelInput> { Mk(1, 0, 0, 1), Mk(2, 0.2, 0.1, 4), Mk(3, 0.1, 0.3, 1) };
            var a = LabelLayout.LayoutLabels(items, O(false, 1));
            T.Eq(a, LabelLayout.LayoutLabels(items, O(false, 1)));
            T.Eq(new[] { 1, 2, 3 }, a.Labels.Select(l => l.Id).ToArray());
            var hidden = LabelLayout.LayoutLabels(new List<LabelInput> { Mk(1, 0, 0, 1), Mk(2, 0.2, 0.1, 6, true) }, O(false, null));
            T.Eq(new[] { 2 }, hidden.Labels.Select(l => l.Id).ToArray());
        }
        [Test] public void 더미_안은_등급_높은_순으로_위에서부터()
        {
            var res = LabelLayout.LayoutLabels(new List<LabelInput> { Mk(1, 0, 0, 1), Mk(2, 0.1, 0, 8), Mk(3, 0.2, 0, 4) }, O(true, null));
            var y = res.Labels.ToDictionary(l => l.Id, l => l.Y);
            Assert.Greater(y[2], y[3]); Assert.Greater(y[3], y[1]);
        }
        [Test] public void 네개_이상_더미는_접힌_라벨_하나_공개하면_펼침()
        {
            var items = new[] { 1, 2, 3, 4, 5 }.Select(i => Mk(i, i * 0.1, 0, i == 3 ? 6 : 1, i == 3)).ToList();
            var c = LabelLayout.LayoutLabels(items, O(false, null));
            Assert.AreEqual(1, c.Collapsed.Count); T.Match(new { count = 5, notable = 1 }, c.Collapsed[0]); Assert.AreEqual(0, c.Labels.Count);
            var o = LabelLayout.LayoutLabels(items, O(false, 1));
            Assert.AreEqual(0, o.Collapsed.Count); Assert.AreEqual(5, o.Labels.Count);
        }
        [Test] public void 라벨끼리_겹치지_않음()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                var r = new Rng(seed);
                int n = r.IntI(5, 40);
                var items = Enumerable.Range(0, n).Select(i => { var tx = r.Range(0, 5); var ty = r.Range(0, 5); var rank = r.Int(0, 8); var nb = r.Chance(0.3); var w = r.Int(50, 160); return Mk(i + 1, tx, ty, rank, nb, w); }).ToList();
                var res = LabelLayout.LayoutLabels(items, O(true, null));
                Assert.IsTrue(NoOverlap(res.Labels.Concat(res.Collapsed).ToList()), $"seed {seed}");
            }
            var big = Enumerable.Range(0, 30).Select(i => Mk(i + 1, (i % 5) * 0.08, Math.Floor(i / 5.0) * 0.08, i % 7, false, 120)).ToList();
            var res2 = LabelLayout.LayoutLabels(big, O(true, null));
            Assert.AreEqual(30, res2.Labels.Count); Assert.IsTrue(NoOverlap(res2.Labels));
        }
        [Test] public void 화면_밖_라벨은_안으로_끌어온다()
        {
            var res = LabelLayout.LayoutLabels(new List<LabelInput> { Mk(1, 0, 0, 1, true) }, O(false, null, new Rect4(-20, -5, 400, 300)));
            Assert.GreaterOrEqual(res.Labels[0].Y, -5);
        }
        [Test] public void 드랍_분산_서로_0_45타일_이상_이동_가능한_곳만()
        {
            var spots = LabelLayout.SpreadDrops(5, 5, 12, new List<Vec> { new Vec(5, 5) }, (x, y) => x > 3 && x < 7 && y > 3 && y < 7);
            for (int i = 0; i < spots.Count; i++) for (int j = i + 1; j < spots.Count; j++) Assert.GreaterOrEqual(JsMath.Hypot(spots[i].X - spots[j].X, spots[i].Y - spots[j].Y), 0.45 - 1e-9);
            foreach (var s in spots) { Assert.IsTrue(s.X > 3 && s.X < 7 && s.Y > 3 && s.Y < 7); Assert.GreaterOrEqual(JsMath.Hypot(s.X - 5, s.Y - 5), 0.45 - 1e-9); }
        }
        [Test] public void 각인_홈_아이콘_안에_들어가고_겹치지_않음()
        {
            foreach (var (w, h) in new[] { (1, 1), (1, 2), (1, 3), (2, 1), (2, 2), (2, 3), (1, 4), (2, 4) })
            {
                int maxN = w == 1 ? Math.Min(h, 4) : Math.Min(6, w * h);
                for (int n = 1; n <= maxN; n++)
                {
                    var pos = SocketLayout.SocketPositions(w, h, n); var d = SocketLayout.SocketDiameter(w, h, n);
                    Assert.AreEqual(n, pos.Count, $"{w}x{h} n{n}");
                    foreach (var p in pos) { Assert.GreaterOrEqual(p.X - d / 2, -1e-9); Assert.LessOrEqual(p.X + d / 2, w + 1e-9); Assert.GreaterOrEqual(p.Y - d / 2, -1e-9); Assert.LessOrEqual(p.Y + d / 2, h + 1e-9); }
                    for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) Assert.GreaterOrEqual(JsMath.Hypot(pos[i].X - pos[j].X, pos[i].Y - pos[j].Y), d, $"{w}x{h} n{n}");
                }
            }
        }
        [Test] public void 디아블로2_배치()
        {
            Assert.AreEqual(2, SocketLayout.SocketPositions(2, 3, 4).Select(p => p.X).Distinct().Count());
            Assert.AreEqual(1, SocketLayout.SocketPositions(2, 3, 5)[2].X);
            Assert.AreEqual(1, SocketLayout.SocketPositions(1, 3, 3).Select(p => p.X).Distinct().Count());
        }
    }

    /// <summary>tests/drops.test.ts</summary>
    public class DropsTests
    {
        const int N = 100_000;
        static readonly string[] RAR = { "normal", "magic", "rare", "unique" };
        [SetUp] public void Init() => T.Reset();

        static Dictionary<string, double> Zero() => RAR.ToDictionary(r => r, r => 0.0);
        [Test] public void 등급_비율이_설정값_1퍼센트_이내()
        {
            var rng = new Rng(12345); var counts = Zero();
            for (int i = 0; i < N; i++) counts[Items.RollRarity(rng)]++;
            foreach (var r in RAR) Assert.LessOrEqual(Math.Abs(counts[r] / N * 100 - GameData.GetDepth(1).Rarity[r]), 1);
        }
        [Test] public void 깊이_2_5_등급_비율()
        {
            foreach (var depth in new[] { 2, 3, 4, 5 })
            {
                var rng = new Rng(777 + depth); var counts = Zero();
                for (int i = 0; i < N; i++) counts[Items.RollRarity(rng, depth)]++;
                foreach (var r in RAR) Assert.LessOrEqual(Math.Abs(counts[r] / N * 100 - GameData.GetDepth(depth).Rarity[r]), 1);
            }
        }
        [Test] public void generateItem_경유_등급_분포()
        {
            var rng = new Rng(99); var counts = Zero();
            for (int i = 0; i < N; i++) counts[Items.GenerateItem(rng).Rarity]++;
            foreach (var r in RAR) Assert.LessOrEqual(Math.Abs(counts[r] / N * 100 - GameData.GetDepth(1).Rarity[r]), 1);
        }
        [Test] public void 매직_발견은_마법_이상_확률을_올린다()
        {
            var a = new Rng(5); var b = new Rng(5); int bs = 0, mf = 0;
            for (int i = 0; i < 20000; i++) { if (Items.RollRarity(a) != "normal") bs++; if (Items.RollRarity(b, 1, 100) != "normal") mf++; }
            Assert.Greater(mf, bs * 1.3);
        }
        [Test] public void 소켓_일반_아이템만_15퍼센트()
        {
            var rng = new Rng(4242); int socketed = 0;
            for (int i = 0; i < N; i++) { var s = Items.RollSockets(rng, 5); if (s > 0) { socketed++; Assert.GreaterOrEqual(s, 2); Assert.LessOrEqual(s, 5); } }
            Assert.LessOrEqual(Math.Abs((double)socketed / N * 100 - GameData.DROPTABLES.Socket.Chance * 100), 1);
            for (int i = 0; i < 5000; i++)
            {
                var it = Items.GenerateItem(rng);
                if (it.Rarity != "normal") Assert.AreEqual(0, it.Sockets);
                else Assert.LessOrEqual(it.Sockets, Math.Min(Items.MaxSocketsFor(it), GameData.GetDepth(1).MaxSockets));
            }
        }
        [Test] public void 마법_1_2옵션_레어_3_6옵션_중복_없음()
        {
            var rng = new Rng(8);
            for (int i = 0; i < 3000; i++)
            {
                var m = Items.GenerateItem(rng, new GenOptions { Rarity = "magic" });
                Assert.GreaterOrEqual(m.Affixes.Count, 1); Assert.LessOrEqual(m.Affixes.Count, 2);
                var r = Items.GenerateItem(rng, new GenOptions { Rarity = "rare" });
                Assert.GreaterOrEqual(r.Affixes.Count, 3); Assert.LessOrEqual(r.Affixes.Count, 6);
                Assert.AreEqual(r.Affixes.Count, r.Affixes.Select(a => a.Stat).Distinct().Count());
            }
        }
        [Test] public void 룬_드랍_비율()
        {
            var rng = new Rng(31337);
            double Rate(string cat) { int n = 0; for (int i = 0; i < N; i++) if (Items.RollDrops(rng, cat).Any(d => d.Type == "rune")) n++; return (double)n / N * 100; }
            Assert.LessOrEqual(Math.Abs(Rate("normal") - 1.2), 0.5);
            Assert.LessOrEqual(Math.Abs(Rate("elite") - 8), 0.5);
            for (int i = 0; i < 200; i++) Assert.IsTrue(Items.RollDrops(rng, "goblin").Any(d => d.Type == "rune"));
            for (int i = 0; i < 200; i++)
            {
                var runes = Items.RollDrops(rng, "boss").Where(d => d.Type == "rune").Select(d => ((RuneItem)d.Item).RuneId).ToList();
                CollectionAssert.Contains(runes, "moon");
                Assert.AreEqual(2, runes.Count);
            }
        }
    }

    /// <summary>tests/accessories.test.ts</summary>
    public class AccessoriesTests
    {
        const int N = 100_000;
        [SetUp] public void Init() => T.Reset();
        static EquipItem Uniq(string id) { var u = GameData.UNIQUES.First(x => x.Id == id); var it = Items.CreateItem(u.Base, "unique"); it.UniqueId = u.Id; it.Name = u.Name; return it; }

        [Test] public void 반지_2칸_빈_칸_우선()
        {
            var eq = Save.EmptyEquipment();
            Assert.AreEqual("ring1", Slots.EquipSlotFor("ring", eq));
            eq["ring1"] = Items.CreateItem("signet_ring");
            Assert.AreEqual("ring2", Slots.EquipSlotFor("ring", eq));
            Assert.IsTrue(Slots.FitsSlot("ring", "ring2")); Assert.IsFalse(Slots.FitsSlot("ring", "amulet"));
            Assert.AreEqual("boots", Slots.EquipSlotFor("boots", eq));
        }
        [Test] public void 장신구_스탯이_합산된다()
        {
            var eq = Save.EmptyEquipment();
            eq["ring1"] = Items.CreateItem("signet_ring"); eq["ring2"] = Items.CreateItem("signet_ring"); eq["boots"] = Items.CreateItem("desert_boots");
            var s = StatCalc.ComputeStats(new StatInput { Level = 1, Equipment = eq });
            Assert.AreEqual(8, s.DamagePct); Assert.AreEqual(6, s.MoveSpeedPct);
        }
        [Test] public void 옛_세이브도_새_칸을_빈_칸으로_채운다()
        {
            var saved = JObject.Parse(Save.ToSaved(Save.DefaultProfile()).ToString());
            foreach (var k in new[] { "amulet", "ring1", "ring2", "belt", "boots" }) ((JObject)saved["loadout"]).Remove(k);
            var q = Save.FromSaved(saved);
            Assert.IsTrue(q.Loadout.ContainsKey("ring1")); Assert.IsNull(q.Loadout["ring1"]); Assert.IsNull(q.Loadout["boots"]);
        }
        [Test] public void 새_부위_드랍_비중()
        {
            var r = new Rng(12); var c = new Dictionary<string, int>();
            for (int i = 0; i < N; i++) { var it = Items.GenerateItem(r, new GenOptions { Rarity = "magic" }); var s = GameData.BASES.First(b => b.Id == it.BaseId).Slot; c[s] = (c.TryGetValue(s, out var v) ? v : 0) + 1; }
            foreach (var s in new[] { "amulet", "ring", "belt", "boots" })
            {
                var want = (double)GameData.BASES.Count(b => b.Slot == s) / GameData.BASES.Count * 100;
                Assert.LessOrEqual(Math.Abs((c.TryGetValue(s, out var v) ? v : 0) / (double)N * 100 - want), 1, s);
            }
        }
        [Test] public void 유니크_깊이_분포()
        {
            foreach (var depth in new[] { 1, 3 })
            {
                var pool = Items.UniquePool(depth); var r = new Rng(30 + depth); var c = new Dictionary<string, int>();
                for (int i = 0; i < N; i++) { var it = Items.GenerateItem(r, new GenOptions { Rarity = "unique", Depth = depth }); c[it.UniqueId] = (c.TryGetValue(it.UniqueId, out var v) ? v : 0) + 1; }
                CollectionAssert.AreEquivalent(pool.Select(u => u.Id), c.Keys);
                foreach (var u in pool) Assert.LessOrEqual(Math.Abs(c[u.Id] / (double)N * 100 - 100.0 / pool.Count), 1, u.Id);
            }
            Assert.Less(Items.UniquePool(1).Count, Items.UniquePool(4).Count);
        }
        [Test] public void 반지만_스킬_전용_옵션_2줄까지()
        {
            var r = new Rng(40); int ring2 = 0, other2 = 0;
            for (int i = 0; i < 4000; i++)
            {
                if (Items.GenerateItem(r, new GenOptions { Rarity = "rare", BaseId = "turquoise_ring" }).SkillMod2 != null) ring2++;
                if (Items.GenerateItem(r, new GenOptions { Rarity = "rare", BaseId = "pith_helmet" }).SkillMod2 != null) other2++;
            }
            Assert.Greater(ring2, 50); Assert.AreEqual(0, other2);
        }
        [Test] public void 장착_장비에서_발동_변환_변형부여_구급상자칸을_모은다()
        {
            var eq = Save.EmptyEquipment();
            eq["amulet"] = Uniq("priest_eye_charm"); eq["ring1"] = Uniq("robber_wedding_ring"); eq["belt"] = Items.CreateItem("bandolier");
            var sp = ItemSkills.GetEquipSpecials(eq);
            CollectionAssert.AreEqual(new[] { "mark.spread", "rend.burst" }, sp.Grants.Select(g => g.Card).OrderBy(x => x, StringComparer.Ordinal));
            CollectionAssert.AreEqual(new[] { "hit:proc_curse_chain", "kill:explosive_arrow" }, sp.Procs.Select(p => $"{p.Trigger}:{p.Skill}").OrderBy(x => x, StringComparer.Ordinal));
            Assert.AreEqual(3, sp.PotionSlots);
        }
        [Test] public void 변환_대상_판정_합계_100_상한()
        {
            var sp = new EquipSpecials { Converts = new List<ConvertEntry> { new ConvertEntry { Skill = "all", To = "fire", Pct = 30, Source = "a" }, new ConvertEntry { Skill = "ranged", To = "cold", Pct = 35, Source = "b" }, new ConvertEntry { Skill = "rend", To = "fire", Pct = 80, Source = "c" } } };
            Assert.AreEqual((30.0, 0.0), ItemSkills.ConvertFor(sp, "bash", "melee"));
            Assert.AreEqual((30.0, 35.0), ItemSkills.ConvertFor(sp, "rapid_shot", "ranged"));
            var r = ItemSkills.ConvertFor(sp, "rend", "melee"); Assert.AreEqual(100, JsMath.Round(r.fire + r.cold));
        }
        [Test] public void 아이템에서_연결_스킬_빌드_연결_판정()
        {
            var sh = Uniq("hunter_last_shotgun");
            Assert.IsTrue(ItemSkills.ItemSkillLinks(sh).Any(l => l.Skill == "spread_shot" && l.Kind == "variant"));
            Assert.AreEqual(1, ItemSkills.BuildLinks(sh, "spread_shot", new List<string>()).Count);
            Assert.AreEqual(0, ItemSkills.BuildLinks(sh, "bash", new List<string>()).Count);
            var unid = Items.GenerateItem(new Rng(1), new GenOptions { Rarity = "rare", Unidentified = true });
            Assert.AreEqual(0, ItemSkills.ItemSkillLinks(unid).Count);
        }
    }
}
