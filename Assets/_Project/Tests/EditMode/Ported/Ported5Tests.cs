// 웹 tests/*.test.ts 이식 (5): expedition · v017
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests.Ported
{
    /// <summary>tests/expedition.test.ts</summary>
    public class ExpeditionTests
    {
        const int N = 100_000;
        [SetUp] public void Init() => T.Reset();
        static Dictionary<string, double> Norm(JsDict<double> w) { var t = w.Values.Sum(); return w.ToDictionary(x => x.Key, x => x.Value / t * 100); }

        [TestCase(1)][TestCase(2)][TestCase(4)]
        public void 문명_분포(int depth)
        {
            var r = new Rng(100 + depth); var c = new Dictionary<string, int>();
            for (int i = 0; i < N; i++) { var p = Relic.RollRelicProps(r, depth); c[p.Civ] = (c.TryGetValue(p.Civ, out var v) ? v : 0) + 1; }
            foreach (var kv in Norm(Relic.CivWeights(depth))) Assert.LessOrEqual(Math.Abs((c.TryGetValue(kv.Key, out var v) ? v : 0) / (double)N * 100 - kv.Value), 1, kv.Key);
        }
        [Test] public void 문명별_등급_등급별_진품률_진품_중_전설()
        {
            var r = new Rng(7);
            var civ = new Dictionary<string, Dictionary<string, int>>(); var auth = new Dictionary<string, int[]>(); var jp = new Dictionary<string, int[]>();
            for (int i = 0; i < N * 3; i++)
            {
                var p = Relic.RollRelicProps(r, 4);
                if (!civ.ContainsKey(p.Civ)) civ[p.Civ] = new Dictionary<string, int>();
                civ[p.Civ][p.Grade] = (civ[p.Civ].TryGetValue(p.Grade, out var v) ? v : 0) + 1;
                if (!auth.ContainsKey(p.Grade)) auth[p.Grade] = new int[2]; auth[p.Grade][1]++; if (p.Authentic) auth[p.Grade][0]++;
                if (p.Authentic) { if (!jp.ContainsKey(p.Grade)) jp[p.Grade] = new int[2]; jp[p.Grade][1]++; if (p.Jackpot) jp[p.Grade][0]++; }
            }
            foreach (var cw in Relic.RELIC.GradeByCiv)
            {
                double tot = civ[cw.Key].Values.Sum();
                foreach (var kv in Norm(cw.Value)) Assert.LessOrEqual(Math.Abs(civ[cw.Key][kv.Key] / tot * 100 - kv.Value), 1, $"{cw.Key}.{kv.Key}");
            }
            foreach (var kv in Relic.RELIC.AuthenticByGrade) Assert.LessOrEqual(Math.Abs((double)auth[kv.Key][0] / auth[kv.Key][1] * 100 - kv.Value * 100), 1, kv.Key);
            foreach (var kv in Relic.RELIC.JackpotIfAuthentic) Assert.LessOrEqual(Math.Abs((double)jp[kv.Key][0] / jp[kv.Key][1] * 100 - kv.Value * 100), 1.5, kv.Key);
        }
        [Test] public void 같은_유물은_항상_같은_속성_단계마다_더_드러난다()
        {
            var r = new Rng(3);
            var it = Relic.CreateRelic(r, 3);
            var copy = (ConsumableItem)Items.DeserializeItem(JObject.Parse(Json.Stringify(it)));
            T.Eq(Relic.RelicPropsOf(it), Relic.RelicPropsOf(copy));
            Assert.IsNull(Relic.Revealed(it).Civ);
            var p = Save.DefaultProfile(); p.Gold = 1e6;
            Assert.IsTrue(Relic.AppraiseRelic(p, it, r).Ok); Assert.AreEqual(Relic.RelicPropsOf(it).Civ, Relic.Revealed(it).Civ); Assert.IsNull(Relic.Revealed(it).Grade);
            Assert.IsTrue(Relic.AppraiseRelic(p, it, r).Ok); Assert.AreEqual(Relic.RelicPropsOf(it).Grade, Relic.Revealed(it).Grade); Assert.Greater(Relic.Revealed(it).AuthenticChance, 0);
            Assert.IsTrue(Relic.AppraiseRelic(p, it, r).Ok); Assert.AreEqual(Relic.RelicPropsOf(it).Authentic, Relic.Revealed(it).Authentic);
            Assert.IsFalse(Relic.AppraiseRelic(p, it, r).Ok);
            Assert.AreEqual(1e6 - Relic.RELIC.StageCost.Sum(), p.Gold);
        }
        [Test] public void 암시장_매입가()
        {
            var r = new Rng(5);
            for (int k = 0; k < 200; k++)
            {
                var it = Relic.CreateRelic(r, 2);
                var p = Save.DefaultProfile(); p.Gold = 1e6;
                for (int s = 0; s <= 3; s++)
                {
                    Assert.AreEqual(Math.Max(1, JsMath.Round(Relic.ExpectedValue(it) * Relic.RELIC.BlackMarketPct[s])), Relic.BlackMarketPrice(it));
                    if (s < 3) Relic.AppraiseRelic(p, it, r);
                }
                if (!Relic.RelicPropsOf(it).Authentic) Assert.AreEqual(Relic.RELIC.FakeValue, Relic.SellRelic(p, it));
            }
        }
        [Test] public void 미확인_유물_크기_이름_깊이별_빈도()
        {
            var r = new Rng(9);
            var sizes = new HashSet<int>();
            for (int i = 0; i < 200; i++) sizes.Add(Items.ItemSize(Relic.CreateRelic(r, 1)).w);
            CollectionAssert.AreEqual(new[] { 1, 2 }, sizes.OrderBy(x => x));
            Assert.AreEqual("미확인 유물", Items.ItemDisplayName(Relic.CreateRelic(r, 1)));
            int Count(int d) { int n = 0; var q = new Rng(11); for (int i = 0; i < 20000; i++) if (Items.RollDrops(q, "elite", new DropContext { Depth = d }).Any(x => x.Type == "consumable" && ((ConsumableItem)x.Item).Cid == "relic")) n++; return n; }
            Assert.Greater(Count(3), Count(1));
        }
        [Test] public void 박물관_진품만_기증_명성_단계_효과()
        {
            var r = new Rng(21); var p = Save.DefaultProfile(); p.Gold = 1e7;
            ConsumableItem auth = null, fake = null;
            while (auth == null || fake == null)
            {
                var it = Relic.CreateRelic(r, 4);
                Assert.IsNotNull(Relic.CanDonate(it));
                for (int s = 0; s < 3; s++) Relic.AppraiseRelic(p, it, r);
                if (Relic.FinalAuthentic(it)) auth = auth ?? it; else fake = fake ?? it;
            }
            Assert.IsNotNull(Relic.CanDonate(fake));
            Assert.IsNull(Relic.CanDonate(auth));
            Assert.AreEqual(0, Relic.MuseumTier(p));
            var d = Relic.Donate(p, auth, "진품");
            Assert.Greater(d.Fame, 0);
            Assert.AreEqual(1, p.Museum.Donations.Count);
            while (Relic.MuseumTier(p) < 2) Relic.Donate(p, Items.CreateItem("rusty_machete"), "마체테");
            Assert.AreEqual(Relic.MUSEUM.QuestRewardMul[2], Relic.MuseumEffect(p, "questRewardMul"));
            Assert.AreEqual(Relic.MUSEUM.DisplaySlots[2], Relic.MuseumEffect(p, "displaySlots"));
        }
        [Test] public void 함정_배치()
        {
            for (int seed = 1; seed <= 60; seed++)
            {
                var r = new Rng(seed);
                var m = MapGen.GenerateField(r);
                var before = (byte[])m.Tiles.Clone();
                var defs = Traps.PlaceTraps(m, r, 1 + (seed % 4));
                CollectionAssert.AreEqual(before, m.Tiles);
                var c = Traps.TrapCountsFor(1 + (seed % 4));
                Assert.LessOrEqual(defs.Count(d => d.Kind == "boulder"), c.Boulders);
                foreach (var d in defs)
                {
                    if (d.Kind == "arrowHole") { Assert.IsFalse(m.IsFloor(d.At.X, d.At.Y)); Assert.IsTrue(m.IsFloor(d.At.X + d.Dir.X, d.At.Y + d.Dir.Y)); }
                    if (d.Kind == "floor") { Assert.IsTrue(m.IsFloor(d.At.X, d.At.Y)); Assert.Greater(JsMath.Hypot(d.At.X - m.Start.X, d.At.Y - m.Start.Y), 8); }
                    if (d.Kind == "boulder") for (double t = 0; t <= 1; t += 0.1) Assert.IsTrue(m.Walkable(d.From.X + (d.To.X - d.From.X) * t, d.From.Y + (d.To.Y - d.From.Y) * t));
                }
                var dist = MapGen.BfsDistances(m, m.Start);
                foreach (var room in m.Rooms) { var cc = m.RoomCenter(room); Assert.GreaterOrEqual(dist[(int)(cc.Y * m.Width + cc.X)], 0); }
            }
        }
        [Test] public void 랜턴_스탯_표시_문구() => StringAssert.Contains("랜턴", StatCalc.STAT_LABELS["lanternSlow"](2));
    }

    /// <summary>tests/v017.test.ts</summary>
    public class V017Tests
    {
        [SetUp] public void Init() => T.Reset();
        static double Rig(string k) => (double)Facing.RIG[k];

        [Test] public void 화면_방향에서_타일_각도_가장_가까운_방향()
        {
            Assert.AreEqual("e", Facing.NearestDir(Facing.TileAngle(1, 0))); Assert.AreEqual("s", Facing.NearestDir(Facing.TileAngle(0, 1))); Assert.AreEqual("n", Facing.NearestDir(Facing.TileAngle(0, -1))); Assert.AreEqual("w", Facing.NearestDir(Facing.TileAngle(-1, 0)));
            Assert.AreEqual("se", Facing.NearestDir(Facing.TileAngle(64, 32))); Assert.AreEqual("ne", Facing.NearestDir(Facing.TileAngle(64, -32))); Assert.AreEqual("sw", Facing.NearestDir(Facing.TileAngle(-64, 32))); Assert.AreEqual("nw", Facing.NearestDir(Facing.TileAngle(-64, -32)));
            Assert.AreEqual(-20, Facing.AngDiff(170, -170));
        }
        [Test] public void 경계_근처에서_방향이_깜빡이지_않는다()
        {
            string d = "se"; int changes = 0;
            for (int i = 0; i < 200; i++) { var a = 22.5 + Math.Sin(i) * 4.5; var n = Facing.PickDir(a, d, 1); if (n != d) changes++; d = n; }
            Assert.AreEqual(0, changes);
            Assert.AreEqual("s", Facing.PickDir(22.5 + Rig("hysteresisDeg") + 1, "se", 1));
            Assert.AreEqual("se", Facing.PickDir(22.5 + Rig("hysteresisDeg") - 1, "se", 1));
            Assert.AreEqual("se", Facing.PickDir(Facing.TileAngle(64, 32), "e", 1));
        }
        [Test] public void 방향을_바꾼_직후_minHoldSec_동안은_유지()
        {
            Assert.AreEqual("se", Facing.PickDir(90, "se", Rig("minHoldSec") / 2));
            Assert.AreEqual("sw", Facing.PickDir(90, "se", Rig("minHoldSec") + 0.01));
        }
        [Test] public void 원을_그리며_돌면_8방향을_차례로()
        {
            string d = null; var seq = new List<string>(); double t = 1;
            for (int a = 0; a <= 360; a += 3) { var n = Facing.PickDir(a, d, t); if (n != d) { seq.Add(n); t = 0; } d = n; t += 0.05; }
            Assert.AreEqual(9, seq.Count);
            Assert.AreEqual(8, seq.Distinct().Count());
        }
        [Test] public void 그림_방향_반전과_대체()
        {
            var all = new HashSet<string> { "s", "se", "e", "ne", "n" };
            T.Eq(new { draw = "e", flip = true }, Facing.ResolveDir("w", all));
            T.Eq(new { draw = "se", flip = true }, Facing.ResolveDir("sw", all));
            T.Eq(new { draw = "s", flip = false }, Facing.ResolveDir("s", all));
            var two = new HashSet<string> { "se", "ne" };
            Assert.AreEqual("se", Facing.ResolveDir("s", two).Draw);
            Assert.AreEqual("ne", Facing.ResolveDir("n", two).Draw);
            StringAssert.IsMatch("se|ne", Facing.ResolveDir("e", two).Draw);
            Assert.IsTrue(Facing.ResolveDir("w", two).Flip);
        }
        [Test] public void 아틀라스_모든_동작에_5방향_그림()
        {
            var A = Db.Raw("weaponAnchors");
            foreach (var anim in new[] { "idle", "run", "slash", "heavy", "thrust", "shoot", "roll", "hit", "death", "cast" })
                foreach (var d in new[] { "s", "se", "e", "ne", "n" })
                    for (int i = 0; i < (int)A["anims"][anim]["frames"]; i++) Assert.IsNotNull(A["frames"][$"{anim}_{d}_{i}"], $"{anim}_{d}_{i}");
        }
        [Test] public void 공격_이동_판정()
        {
            Assert.AreEqual("inplace", Controls.ActionClick(true, true, true, true));
            Assert.AreEqual("chase", Controls.ActionClick(false, true, false, true));
            Assert.AreEqual("swing", Controls.ActionClick(false, false, true, true));
            Assert.AreEqual("walk", Controls.ActionClick(false, false, false, true));
            Assert.AreEqual("swing", Controls.ActionClick(false, false, false, false));
        }
        class M { public double X, Y; public int Id; }
        [Test] public void 커서_주변_보정_반경_안의_가장_가까운_적()
        {
            var ms = new List<M> { new M { X = 5, Y = 5, Id = 1 }, new M { X = 6.1, Y = 5, Id = 2 }, new M { X = 9, Y = 9, Id = 3 } };
            Assert.AreEqual(2, Controls.AssistTarget(ms, new Vec(5.9, 5), m => new Vec(m.X, m.Y))?.Id);
            Assert.IsNull(Controls.AssistTarget(ms, new Vec(7.5, 7.5), m => new Vec(m.X, m.Y)));
        }
        [Test] public void 사거리_판정()
        {
            var p = new Reachable { X = 0, Y = 0, Radius = 0.3 }; var m = new Reachable { X = 2, Y = 0, Radius = 0.4 };
            Assert.IsTrue(Controls.InReach(p, m, 1.5));
            Assert.IsFalse(Controls.InReach(p, m, 1.4));
        }

        static readonly GameMap map = MapGen.GenerateBossArena();
        static Room Arena => map.Rooms[1];
        static bool Walk(double x, double y) => map.WalkableR(x, y, 0.45);
        [Test] public void 포탈_두_개_아레나_안_서로_3타일_이상_전리품_반경_밖()
        {
            var arena = Arena;
            foreach (var death in new[] { map.Exit, new Vec(arena.X + 3, arena.Y + 3), new Vec(arena.X + arena.W - 3, arena.Y + arena.H - 4), new Vec(arena.X + 2, arena.Y + arena.H - 2) })
            {
                var (a, b) = Portals.PickPortalSpots(arena, death, Walk);
                foreach (var s in new[] { a, b })
                {
                    Assert.IsTrue(Walk(s.X, s.Y));
                    Assert.IsTrue(s.X >= arena.X && s.X < arena.X + arena.W && s.Y >= arena.Y && s.Y < arena.Y + arena.H);
                    Assert.Greater(JsMath.Hypot(s.X - death.X, s.Y - death.Y), 3.2);
                }
                Assert.GreaterOrEqual(JsMath.Hypot(a.X - b.X, a.Y - b.Y), 3);
            }
        }
        [Test] public void 보스_드랍은_포탈_자리를_피한다()
        {
            var death = map.Exit;
            var (a, b) = Portals.PickPortalSpots(Arena, death, Walk);
            var avoid = new[] { a, b }.Select(s => new AvoidCircle { X = s.X, Y = s.Y, R = 1.4 }).ToList();
            var drops = LabelLayout.SpreadDrops(death.X, death.Y, 40, new List<Vec>(), (x, y) => map.WalkableR(x, y, 0.2) && !Portals.InAvoid(x, y, avoid));
            foreach (var d in drops) Assert.IsFalse(Portals.InAvoid(d.X, d.Y, avoid));
        }
        [Test] public void 남은_아이템_요약_출구_확인_설정()
        {
            var s = Portals.LeftoverSummary(new[] { (1, "item"), (6, "item"), (7, "rune"), (0, "gold"), (3, "fragment") }.Select(x => new LeftoverCandidate { Rank = x.Item1, Kind = x.Item2 }));
            Assert.AreEqual((3, 2), s);
            Assert.IsTrue(Portals.ShouldAskExit("always", 0));
            Assert.IsFalse(Portals.ShouldAskExit("rare", 0));
            Assert.IsTrue(Portals.ShouldAskExit("rare", 1));
            Assert.IsFalse(Portals.ShouldAskExit("never", 5));
            Assert.AreEqual(67, Portals.ExploredPct(new double[] { 1, 0, 1, 1 }, i => i != 3));
        }
        [Test] public void 상호작용_키_문맥_키()
        {
            var km = Keybinds.DefaultKeymap("action");
            Assert.AreEqual("E", km["interact"]);
            Assert.AreEqual("skill2", Keybinds.ActionOfKey(km, "E"));
            var ov = new JsDict<JsDict<string>>();
            T.Eq(new { ok = true, swappedWith = (string)null }, Keybinds.Rebind(ov, "action", "interact", "Q"));
            Assert.AreEqual("Q", Keybinds.KeymapOf("action", ov)["skill1"]);
            Keybinds.Rebind(ov, "action", "interact", "X");
            Assert.AreEqual("interact", Keybinds.ActionOfKey(Keybinds.KeymapOf("action", ov), "X"));
            Assert.IsTrue(Keybinds.Rebind(ov, "action", "skill3", "X").Ok);
            Assert.AreEqual("X", Keybinds.KeymapOf("action", ov)["interact"]);
        }
    }
}
