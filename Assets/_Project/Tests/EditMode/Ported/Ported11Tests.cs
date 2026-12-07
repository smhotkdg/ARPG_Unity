// 웹 tests/*.test.ts 이식 (11): v018
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests.Ported
{
    /// <summary>tests/v018.test.ts</summary>
    public class V018Tests
    {
        const int N = 100_000;
        [SetUp] public void Init() => T.Reset();
        static double Dg(string k) => (double)Dig.DIG[k];
        static double DgA(string k, int i) => (double)Dig.DIG[k][i];
        static string Rc(bool dig, string wt, bool two, string off) => RightClick.ResolveRightClick(new RcContext { DigInReach = dig, WeaponType = wt, TwoHanded = two, Offhand = off });

        [Test] public void 우클릭_우선순위()
        {
            Assert.AreEqual("dig", Rc(true, "machete", false, "shield"));
            Assert.AreEqual("dig", Rc(true, "firearm", true, null));
            Assert.AreEqual("block", Rc(false, "machete", false, "shield"));
            Assert.AreEqual("light", Rc(false, "machete", false, "lantern"));
            Assert.AreEqual("charge", Rc(false, "cleaver", true, null));
            Assert.AreEqual("charge", Rc(false, "pickaxe", true, null));
            Assert.AreEqual("pull", Rc(false, "harpoon", true, null));
            Assert.AreEqual("aim", Rc(false, "firearm", true, null));
            Assert.AreEqual("aim", Rc(false, "firearm", true, "shield"));
            Assert.AreEqual("kick", Rc(false, "machete", false, null));
            Assert.AreEqual("kick", Rc(false, null, false, null));
        }
        [Test] public void 보조구_종류()
        {
            Assert.AreEqual("shield", RightClick.OffhandKind(Items.CreateItem("leather_shield")));
            Assert.AreEqual("shield", RightClick.OffhandKind(Items.CreateItem("iron_plate_shield")));
            foreach (var id in new[] { "storm_lantern", "miners_lantern", "oil_lantern" }) Assert.AreEqual("lantern", RightClick.OffhandKind(Items.CreateItem(id)));
            Assert.IsNull(RightClick.OffhandKind(null));
            var eq = Save.EmptyEquipment(); eq["weapon"] = Items.CreateItem("rusty_machete"); eq["shield"] = Items.CreateItem("storm_lantern");
            Assert.AreEqual("light", RightClick.RcActionFor(eq, "machete", false));
            var eq2 = Save.EmptyEquipment(); eq2["weapon"] = Items.CreateItem("six_shooter");
            Assert.AreEqual("aim", RightClick.RcActionFor(eq2, "firearm", true));
        }
        [Test] public void 패링_시간창()
        {
            var w = (double)RightClick.RC["block"]["parryWindow"];
            Assert.AreEqual(0.15, w);
            Assert.IsTrue(RightClick.IsParry(10, 10));
            Assert.IsTrue(RightClick.IsParry(10, 10 + w));
            Assert.IsFalse(RightClick.IsParry(10, 10 + w + 0.001));
            Assert.IsFalse(RightClick.IsParry(10, 9.99));
        }
        [Test] public void 정면_120도_피해_감소()
        {
            Assert.IsTrue(RightClick.InFrontArc(0, 59 * Math.PI / 180));
            Assert.IsFalse(RightClick.InFrontArc(0, 61 * Math.PI / 180));
            Assert.IsTrue(RightClick.InFrontArc(Math.PI, -Math.PI + 0.1));
            T.Close(30, RightClick.BlockedDamage(100));
            T.Close(20, RightClick.BlockedDamage(100, 10));
            T.Close(10, RightClick.BlockedDamage(100, 50));
        }
        [Test] public void 차지_단계()
        {
            Assert.AreEqual(0, RightClick.ChargeStage(0)); Assert.AreEqual(0, RightClick.ChargeStage(0.39));
            Assert.AreEqual(1, RightClick.ChargeStage(0.4)); Assert.AreEqual(1, RightClick.ChargeStage(0.79));
            Assert.AreEqual(2, RightClick.ChargeStage(0.8)); Assert.AreEqual(2, RightClick.ChargeStage(1.19));
            Assert.AreEqual(3, RightClick.ChargeStage(1.2)); Assert.AreEqual(3, RightClick.ChargeStage(5));
            Assert.AreEqual(2, RightClick.ChargeStage(0.7, 20));
        }
        [Test] public void 최대_차지()
        {
            var s = new[] { 0, 1, 2, 3 }.Select(RightClick.ChargeStrike).ToArray();
            Assert.AreEqual(3, s[3].StaggerMul); Assert.IsTrue(s[3].Knockdown); Assert.IsFalse(s[2].Knockdown);
            for (int i = 1; i < 4; i++) { Assert.Greater(s[i].DamagePct, s[i - 1].DamagePct); Assert.GreaterOrEqual(s[i].Radius, s[i - 1].Radius); }
        }
        [Test] public void 정조준_안정화()
        {
            var a = RightClick.RC["aim"]; double sway = (double)a["swayDeg"], settle = (double)a["settleSec"];
            T.Close(sway, RightClick.AimSwayAmp(0));
            T.Close(sway / 2, RightClick.AimSwayAmp(settle / 2));
            Assert.AreEqual(0, RightClick.AimSwayAmp(settle));
            Assert.AreEqual(0, RightClick.AimSwayAmp(3));
            var b0 = RightClick.AimBonus(0); var b1 = RightClick.AimBonus(1, 30);
            Assert.IsFalse(b0.Settled); T.Close(1, b0.SpreadMul);
            Assert.IsTrue(b1.Settled); Assert.AreEqual(0, b1.SpreadMul);
            T.Close(1.3, b1.RangeMul); Assert.AreEqual(25, b1.CritBonus); Assert.AreEqual(30, b1.CritDamagePct);
        }
        [Test] public void 끌어당기기()
        {
            double d = 5, full = d - (double)RightClick.RC["pull"]["stopDist"];
            T.Eq(new { who = "target", dist = full }, RightClick.PullPlan(d, "normal"));
            T.Close(full * (double)RightClick.RC["pull"]["eliteFrac"], RightClick.PullPlan(d, "elite").Dist);
            T.Eq(new { who = "player", dist = full }, RightClick.PullPlan(d, "boss"));
            Assert.AreEqual(0, RightClick.PullPlan(0.5, "normal").Dist);
        }
        [Test] public void 바늘_한_바퀴()
        {
            var ns = Dg("needleSec");
            Assert.AreEqual(0, Dig.NeedleAngle(0));
            T.Close(180, Dig.NeedleAngle(ns / 2).Value);
            Assert.IsNull(Dig.NeedleAngle(ns + 0.01));
            Assert.IsFalse(Dig.NeedleHit(null, new NeedleZone { Start = 0, Width = 360 }));
        }
        [Test] public void 좋은_구간_경계_포함()
        {
            var z = new NeedleZone { Start = 120, Width = 60 };
            double? At(double deg) => Dig.NeedleAngle(deg / 360 * Dg("needleSec"));
            Assert.IsTrue(Dig.NeedleHit(At(120), z)); Assert.IsTrue(Dig.NeedleHit(At(150), z)); Assert.IsTrue(Dig.NeedleHit(At(180), z));
            Assert.IsFalse(Dig.NeedleHit(At(119), z)); Assert.IsFalse(Dig.NeedleHit(At(181), z));
        }
        [Test] public void 구간_폭과_보정()
        {
            var r = new Rng(3);
            var w = new[] { 0, 1, 2 }.Select(k => Dig.NeedleZoneFor(r, k).Width).ToArray();
            Assert.Greater(w[0], w[1]); Assert.Greater(w[1], w[2]);
            T.Close(DgA("zoneDeg", 0) * Dg("assistMul"), Dig.NeedleZoneFor(r, 0, assist: true).Width);
            T.Close(DgA("zoneDeg", 2) * Dg("pickaxeZoneMul"), Dig.NeedleZoneFor(r, 2, pickaxe: true).Width);
            T.Close(DgA("zoneDeg", 1) * 1.2, Dig.NeedleZoneFor(r, 1, luckPct: 20).Width);
            for (int i = 0; i < 2000; i++)
            {
                var z = Dig.NeedleZoneFor(r, i % 3, assist: i % 2 == 0, pickaxe: i % 5 == 0);
                Assert.GreaterOrEqual(z.Start, Dg("zoneStartMin")); Assert.LessOrEqual(z.Start + z.Width, 360);
            }
        }
        [Test] public void 무작위로_떼면_성공률_구간폭()
        {
            var r = new Rng(11); int hit = 0;
            for (int i = 0; i < N; i++) { var z = Dig.NeedleZoneFor(r, 1); if (Dig.NeedleHit(Dig.NeedleAngle(r.Range(0, Dg("needleSec"))), z)) hit++; }
            Assert.Less(Math.Abs(hit / (double)N - DgA("zoneDeg", 1) / 360), 0.01);
        }
        [TestCase(1)][TestCase(2)][TestCase(3)]
        public void 보상_분포(int succ)
        {
            var w = (JObject)Dig.DIG["rewards"][succ.ToString()]["outcomes"]; var tot = w.Properties().Sum(p => (double)p.Value);
            var r = new Rng(100 + succ); var cnt = new Dictionary<string, int>();
            for (int i = 0; i < N; i++) { var o = Dig.RollDigOutcome(r, succ, 2); cnt[o] = (cnt.TryGetValue(o, out var v) ? v : 0) + 1; }
            foreach (var p in w.Properties()) Assert.Less(Math.Abs((cnt.TryGetValue(p.Name, out var c) ? c : 0) / (double)N - (double)p.Value / tot), 0.01, p.Name);
            Assert.IsTrue(cnt.Keys.All(k => w.ContainsKey(k)));
        }
        [Test] public void 무너짐_스카라베_확률()
        {
            foreach (var depth in new[] { 1, 2, 3, 4 })
            {
                var r = new Rng(depth * 7); int sc = 0, other = 0;
                for (int i = 0; i < N; i++) { var o = Dig.RollDigOutcome(r, 0, depth); if (o == "scarabs") sc++; else if (o != "cave_in") other++; }
                Assert.AreEqual(0, other);
                Assert.Less(Math.Abs(sc / (double)N - DgA("scarabChance", depth - 1)), 0.01);
            }
        }
        [Test] public void 등급별_보상()
        {
            var r = new Rng(5);
            List<string> Types(int succ, string o) => Dig.DigDrops(r, succ, o, 2).Select(d => d.Type == "item" ? $"item:{((EquipItem)d.Item).Rarity}" : d.Type == "consumable" ? $"c:{((ConsumableItem)d.Item).Cid}" : d.Type).ToList();
            T.Eq(new[] { "gold", "gold" }, Types(1, "gold"));
            T.Eq(new[] { "fragment", "gold" }, Types(1, "fragment"));
            T.Eq(new[] { "rune", "gold" }, Types(2, "rune"));
            T.Eq(new[] { "c:relic", "gold" }, Types(2, "relic"));
            StringAssert.IsMatch("item:(rare|unique)", Types(3, "rareItem")[0]);
            T.Eq(new[] { "c:relic", "c:relic", "gold" }, Types(3, "relicPair"));
            var jp = Types(3, "jackpot");
            CollectionAssert.Contains(jp, "item:unique"); CollectionAssert.Contains(jp, "c:sealed_chest"); Assert.AreEqual(2, jp.Count(t => t == "gold"));
            Assert.AreEqual(0, Dig.DigDrops(r, 0, "cave_in", 2).Count);
            var w3 = (JObject)Dig.DIG["rewards"]["3"]["outcomes"];
            Assert.LessOrEqual((double)w3["jackpot"] / w3.Properties().Sum(p => (double)p.Value), 0.08);
        }
        [Test] public void 층마다_흔적_개수()
        {
            var rows = (JArray)Dig.DIG["perFloorByDepth"];
            for (int depth = 1; depth <= 5; depth++)
            {
                var row = rows[Math.Min(depth, rows.Count) - 1]; double lo = (double)row[0], hi = (double)row[1];
                var r = new Rng(depth);
                for (int i = 0; i < 300; i++)
                {
                    var plan = Dig.DigPlanForFloor(r, depth); var t = plan.Sum();
                    Assert.AreEqual(3, plan.Count); Assert.GreaterOrEqual(t, lo); Assert.LessOrEqual(t, hi);
                }
            }
        }
        [Test] public void 흔적_자리_배치()
        {
            int hidden = 0, total = 0;
            for (int seed = 1; seed <= 300; seed++)
            {
                var r = new Rng(seed); var m = MapGen.GenerateField(r);
                var sites = Dig.PlaceDigSites(m, r, 3);
                foreach (var s in sites)
                {
                    Assert.IsTrue(m.WalkableR(s.X, s.Y, 0.9));
                    Assert.GreaterOrEqual(JsMath.Hypot(s.X - m.Start.X, s.Y - m.Start.Y), Dg("startClearance"));
                    Assert.GreaterOrEqual(JsMath.Hypot(s.X - m.Exit.X, s.Y - m.Exit.Y), Dg("startClearance"));
                    foreach (var o in sites) if (o != s) Assert.GreaterOrEqual(JsMath.Hypot(o.X - s.X, o.Y - s.Y), Dg("minSpacing"));
                    total++; if (s.Hidden) hidden++;
                }
            }
            Assert.Greater(total, 800);
            Assert.Less(Math.Abs(hidden / (double)total - Dg("hiddenChance")), 0.05);
        }
        [Test] public void 소음_반경()
        {
            var R = Dg("noiseRadius");
            var ms = new List<(int id, double x, double y, bool dead, bool br)> { (1, R, 0, false, false), (2, R + 0.01, 0, false, false), (3, 1, 1, true, false), (4, 2, 0, false, true), (5, -3, 4, false, false) };
            var got = Dig.DigNoiseTargets(ms, new Vec(0, 0), m => (m.x, m.y, m.dead, m.br)).Select(m => m.id).OrderBy(x => x).ToArray();
            T.Eq(new[] { 1, 5 }, got);
        }
        [Test] public void 공격_중_방향_고정()
        {
            var L = new Game.Sim.AttackFacingLock();
            object sw1 = new object(), sw2 = new object();
            void Eq(Vec a, double x, double y) { Assert.That(a.X, Is.EqualTo(x)); Assert.That(a.Y, Is.EqualTo(y)); }
            Eq(L.Update(null, null, new Vec(1, 0)), 1, 0);
            Eq(L.Update(sw1, new Vec(0, 1), new Vec(1, 0)), 0, 1);
            Eq(L.Update(sw1, new Vec(9, 9), new Vec(-1, 0)), 0, 1);   // 진행 중: 시작 방향 그대로
            Assert.That(L.Locked, Is.True); Assert.That(L.Ignored, Is.GreaterThan(0));
            Eq(L.Update(null, null, new Vec(-1, 0)), -1, 0);           // 끝: 원하는 방향
            Assert.That(L.Locked, Is.False);
            Eq(L.Update(sw2, new Vec(-1, 0), new Vec(0, -1)), -1, 0);  // 새 공격
            L.Release(); Assert.That(L.Locked, Is.False);
        }
        [Test] public void 우클릭_자세_표()
        {
            var P = Game.Sim.AnimRules.RC_POSES;
            Assert.That((P["block"].Anim, P["block"].Frame), Is.EqualTo(("cast", 1))); Assert.That((P["light"].Anim, P["light"].Frame), Is.EqualTo(("cast", 1)));
            Assert.That((P["charge"].Anim, P["charge"].Frame), Is.EqualTo(("heavy", 0))); Assert.That(P["charge"].Shake, Is.GreaterThan(0));
            Assert.That((P["aim"].Anim, P["aim"].Frame), Is.EqualTo(("shoot", 1))); Assert.That(P["pull"].Anim, Is.EqualTo("thrust"));
            Assert.That(P["dig"].Anim, Is.EqualTo("heavy")); Assert.That(P["dig"].LoopFps, Is.GreaterThan(0));
        }
        [Test] public void 키_설정_우클릭()
        {
            CollectionAssert.Contains(Keybinds.BIND_ACTIONS, "rightClick");
            Assert.AreEqual("MOUSE2", Keybinds.DefaultKeymap("action")["rightClick"]); Assert.AreEqual("MOUSE2", Keybinds.DefaultKeymap("classic")["rightClick"]);
            Assert.AreEqual("MOUSE2", Keybinds.MouseButtonKey(2)); Assert.IsNull(Keybinds.MouseButtonKey(0)); Assert.AreEqual("MOUSE4", Keybinds.MouseButtonKey(3));
            Assert.AreEqual("우클릭", Keybinds.KeyLabel("MOUSE2"));
            var ov = new JsDict<JsDict<string>>();
            var r = Keybinds.Rebind(ov, "action", "rightClick", "Q");
            Assert.IsTrue(r.Ok); Assert.AreEqual("skill1", r.SwappedWith);
            Assert.AreEqual("MOUSE2", Keybinds.KeymapOf("action", ov)["skill1"]); Assert.AreEqual("Q", Keybinds.KeymapOf("action", ov)["rightClick"]);
            var ov2 = new JsDict<JsDict<string>>(); Keybinds.Rebind(ov2, "action", "rightClick", "MOUSE4");
            Assert.AreEqual("MOUSE4", Keybinds.KeymapOf("action", ov2)["rightClick"]);
        }
        [Test] public void 우클릭_강화_옵션()
        {
            var stats = new[] { "parryHealPct", "blockDrPct", "lightDamagePct", "oilEfficiencyPct", "chargeStaggerPct", "chargeSpeedPct", "pullStunSec", "pullCdPct", "aimCritDamagePct", "kickPushPct", "digLuckPct" };
            Assert.GreaterOrEqual(GameData.AFFIXES.Count(a => stats.Contains(a.Stat)), 6);
            var it0 = Items.CreateItem("leather_shield", "magic"); it0.Affixes = new List<AffixRoll> { new AffixRoll { Stat = "parryHealPct", Value = 5 }, new AffixRoll { Stat = "armor", Value = 3 } };
            T.Eq(new[] { new { action = "block", stat = "parryHealPct", value = 5 } }, RightClick.RcLinks(it0));
        }
        [Test] public void 의뢰_발굴_N회()
        {
            var p = Save.DefaultProfile();
            p.Quests = new List<Quest> { new Quest { Id = 1, Type = "digs", Count = 2 } };
            StringAssert.Contains("발굴 2회", Hideout.DescribeQuest(p.Quests[0]));
            RunReport Rep(string outcome, string via, double digs) => new RunReport { Outcome = outcome, Via = via, Depth = 1, Elites = 0, Value = 0, Digs = digs };
            Assert.AreEqual(0, Hideout.EvaluateQuests(p, Rep("extract", "sealed", 1)).Count);
            Assert.AreEqual(0, Hideout.EvaluateQuests(p, Rep("death", "sealed", 5)).Count);
            Assert.AreEqual(1, Hideout.EvaluateQuests(p, Rep("extract", "boss", 2)).Count);
        }
    }
}
