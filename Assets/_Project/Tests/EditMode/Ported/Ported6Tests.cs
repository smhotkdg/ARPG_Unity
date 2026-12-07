// 웹 tests/*.test.ts 이식 (6): resonance · combat
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests.Ported
{
    /// <summary>tests/resonance.test.ts</summary>
    public class ResonanceTests
    {
        [SetUp] public void Init() => T.Reset();

        static EquipItem Make(string rwId)
        {
            var rw = GameData.GetRuneword(rwId);
            var b = GameData.BASES.First(x => x.Slot == rw.Slot && x.MaxSockets >= rw.Sockets);
            var it = Items.CreateItem(b.Id, "normal", rw.Sockets);
            foreach (var r in rw.Runes) Runewords.SocketRune(it, r, new Rng(2));
            Assert.AreEqual(rwId, it.Runeword);
            return it;
        }
        static Equipment Wear(params string[] ids)
        {
            var eq = Save.EmptyEquipment();
            foreach (var id in ids) { var it = Make(id); eq[Slots.EquipSlotFor(GameData.GetBase(it.BaseId).Slot, eq)] = it; }
            return eq;
        }
        static List<string> Act(Equipment eq) => Resonance.ActiveResonances(eq).Select(r => r.Id).ToList();

        [Test] public void 공명_데이터()
        {
            Assert.AreEqual(6, Resonance.RESONANCES.Count);
            var ids = new HashSet<string>(GameData.RUNEWORDS.Select(r => r.Id));
            foreach (var r in Resonance.RESONANCES)
            {
                Assert.AreEqual(2, r.Runewords.Count);
                foreach (var id in r.Runewords) Assert.IsTrue(ids.Contains(id), $"{r.Id}:{id}");
                Assert.AreNotEqual(GameData.GetRuneword(r.Runewords[0]).Slot, GameData.GetRuneword(r.Runewords[1]).Slot);
                foreach (var e in r.Effects) Assert.IsTrue(StatCalc.STAT_LABELS.ContainsKey(e.Stat), e.Stat);
            }
            Assert.AreEqual(6, Resonance.RESONANCES.Select(r => string.Join("+", r.Runewords.OrderBy(x => x, StringComparer.Ordinal))).Distinct().Count());
        }
        [Test] public void 두_룬워드를_동시에_착용해야만_활성()
        {
            Assert.AreEqual(0, Act(Wear("sun_ember")).Count);
            var eq = Wear("sun_ember", "moon_oath");
            T.Eq(new[] { "sun_moon_clash" }, Act(eq));
            var s = StatCalc.ComputeStats(new StatInput { Level = 1, Equipment = eq });
            T.Eq(new[] { "sun_moon_clash" }, s.Resonances);
            var without = StatCalc.ComputeStats(new StatInput { Level = 1, Equipment = Wear("sun_ember") });
            Assert.GreaterOrEqual(s.FireDamage - without.FireDamage, 4);
        }
        [Test] public void 여러_공명이_동시에_활성()
        {
            CollectionAssert.AreEqual(new[] { "endless_night", "moonlit_treasury" }, Act(Wear("storm_gate", "moon_oath", "pharaoh_wealth")).OrderBy(x => x, StringComparer.Ordinal));
        }
        [Test] public void 도감_등록은_처음_한_번만()
        {
            var p = Save.DefaultProfile();
            Assert.IsTrue(Resonance.DiscoverResonance(p, "sun_moon_clash"));
            Assert.IsFalse(Resonance.DiscoverResonance(p, "sun_moon_clash"));
            T.Eq(new[] { "sun_moon_clash" }, p.Resonances);
        }
        [Test] public void 등록_수와_총_수()
        {
            var p = Save.DefaultProfile();
            Save.DiscoverRuneword(p, "sun_ember"); Resonance.DiscoverResonance(p, "sun_moon_clash");
            Assert.AreEqual(2, Resonance.CodexCount(p));
            Assert.AreEqual(17, Resonance.CodexTotal());
            T.Eq(new[] { 2, 4, 6, 9, 12 }, Resonance.MILESTONES.Select(m => m.Count).ToArray());
        }
        [Test] public void 단계별_해금()
        {
            var p = Save.DefaultProfile();
            var all = GameData.RUNEWORDS.Select(r => ("rw", r.Id)).Concat(Resonance.RESONANCES.Select(r => ("res", r.Id))).ToList();
            void Add(int n) { while (Resonance.CodexCount(p) < n) { var (k, id) = all[Resonance.CodexCount(p)]; if (k == "rw") Save.DiscoverRuneword(p, id); else Resonance.DiscoverResonance(p, id); } Resonance.ApplyMilestones(p); }
            Assert.AreEqual(4, p.SafePouch.Cols * p.SafePouch.Rows);
            Assert.AreEqual(3, Save.PouchSize(p));
            Add(2); Assert.AreEqual((2, 3), (p.SafePouch.Cols, p.SafePouch.Rows));
            Add(4); Assert.AreEqual(4, Save.PouchSize(p));
            var rows = p.Stash.Rows;
            Add(6); Assert.AreEqual(rows + 2, p.Stash.Rows);
            Add(9); Assert.AreEqual((3, 3), (p.SafePouch.Cols, p.SafePouch.Rows));
            Assert.IsNull(p.Title);
            Add(12); Assert.AreEqual("고대어 해독자", p.Title);
            Assert.IsNull(Resonance.NextMilestone(p));
            Resonance.ApplyMilestones(p); Resonance.ApplyMilestones(p);
            Assert.AreEqual(rows + 2, p.Stash.Rows);
            Assert.AreEqual(1, Resonance.GetMilestoneBonuses(p).RunePouch);
        }
        [Test] public void applyMilestones_prev는_새로_열린_것만()
        {
            var p = Save.DefaultProfile();
            Save.DiscoverRuneword(p, "sun_ember");
            var before = Resonance.CodexCount(p);
            Save.DiscoverRuneword(p, "morning_star");
            T.Eq(new[] { 2 }, Resonance.ApplyMilestones(p, before).Select(m => m.Count).ToArray());
            Assert.AreEqual(0, Resonance.ApplyMilestones(p, Resonance.CodexCount(p)).Count);
        }
        [Test] public void 저장_불러오기_후에도_유지()
        {
            var kv = new MemorySaveStore();
            var p = Save.DefaultProfile();
            foreach (var id in new[] { "sun_ember", "morning_star", "sun_disc_spear", "moon_oath" }) Save.DiscoverRuneword(p, id);
            Resonance.DiscoverResonance(p, "sun_moon_clash"); Resonance.DiscoverResonance(p, "first_light");
            p.ResonanceHints["stinging_dawn"] = 1;
            Resonance.ApplyMilestones(p);
            Save.SaveProfile(p, kv);
            var q = Save.LoadProfile(kv);
            T.Eq(new[] { "sun_moon_clash", "first_light" }, q.Resonances);
            Assert.AreEqual(1, q.ResonanceHints["stinging_dawn"]);
            Assert.AreEqual(p.Stash.Rows, q.Stash.Rows);
            Assert.AreEqual((2, 3), (q.SafePouch.Cols, q.SafePouch.Rows));
        }
        [Test] public void 룬워드를_다_알면_공명_힌트()
        {
            var p = Save.DefaultProfile();
            foreach (var rw in GameData.RUNEWORDS) Save.DiscoverRuneword(p, rw.Id);
            var a = Save.AddFragment(p); var b = Save.AddFragment(p);
            Assert.IsNotNull(a.ResonanceId);
            Assert.AreEqual(a.ResonanceId, b.ResonanceId);
            T.Eq(new[] { 1, 2 }, new[] { a.Level, b.Level });
            var c = Save.AddFragment(p);
            Assert.AreNotEqual(a.ResonanceId, c.ResonanceId);
            foreach (var r in Resonance.RESONANCES) Resonance.DiscoverResonance(p, r.Id);
            Assert.IsNull(Save.AddFragment(p));
        }
    }

    /// <summary>tests/combat.test.ts</summary>
    public class CombatTests
    {
        static double R(string k) => (double)Combat.COMBAT_CFG["resource"][k];
        static double Cfg(params string[] path) { Newtonsoft.Json.Linq.JToken t = Combat.COMBAT_CFG; foreach (var k in path) t = t[k]; return (double)t; }

        [Test] public void 첫_대상_perHit_추가_대상은_적게_휘두름당_상한()
        {
            Assert.AreEqual(R("perHit"), Combat.ManaFromHit(0, 0));
            Assert.AreEqual(R("perExtraTarget"), Combat.ManaFromHit(1, R("perHit")));
            double got = 0; for (int i = 0; i < 20; i++) got += Combat.ManaFromHit(i, got);
            T.Close(R("maxPerSwing"), got, 5);
        }
        [Test] public void 원거리는_배율_기력_생성은_양과_상한을_함께()
        {
            T.Close(R("perHit") * R("rangedMul"), Combat.ManaFromHit(0, 0, ranged: true));
            T.Close(R("perHit") * 1.5, Combat.ManaFromHit(0, 0, genPct: 50));
            double got = 0; for (int i = 0; i < 30; i++) got += Combat.ManaFromHit(i, got, genPct: 50);
            T.Close(R("maxPerSwing") * 1.5, got, 5);
        }
        [Test] public void 자연_회복은_크게_줄었다()
        {
            var s = StatCalc.ComputeStats(new StatInput { Level = 1, Equipment = new Equipment() });
            T.Close(R("manaRegen"), s.ManaRegen);
            Assert.Less(s.ManaRegen, 1);
        }
        [Test] public void 주력_3_5회에_액티브_1회_리듬()
        {
            var perSwing = Combat.ManaFromHit(0, 0) + Combat.ManaFromHit(1, R("perHit"));
            Assert.GreaterOrEqual(15 / perSwing, 3);
            Assert.LessOrEqual(20 / perSwing, 5);
        }
        [Test] public void 무력화_쌓이면_무력화_중엔_쌓이지_않음()
        {
            var s = Combat.NewStagger(1000, "elite");
            T.Close(1000 * Cfg("stagger", "hpRatio", "elite"), s.Max);
            Assert.IsFalse(Combat.AddStagger(s, s.Max * 0.5, 1, "elite"));
            T.Close(s.Max * 0.5, s.Value);
            Assert.IsTrue(Combat.AddStagger(s, s.Max * 0.6, 2, "elite"));
            Assert.IsTrue(Combat.IsStaggered(s, 2.1));
            Assert.AreEqual(0, s.Value);
            Assert.IsFalse(Combat.AddStagger(s, 999, 2.5, "elite"));
            Assert.AreEqual(0, s.Value);
            Assert.IsFalse(Combat.IsStaggered(s, 2 + Cfg("stagger", "duration", "elite") + 0.01));
        }
        [Test] public void 끝난_뒤_면역_기간엔_조금만_쌓임()
        {
            var s = Combat.NewStagger(1000, "boss");
            Combat.AddStagger(s, s.Max, 0, "boss");
            Combat.AddStagger(s, s.Max * 0.5, s.Until + 0.1, "boss");
            T.Close(s.Max * 0.5 * Cfg("stagger", "immuneGainMul"), s.Value);
            var v0 = s.Value;
            Combat.AddStagger(s, s.Max * 0.1, s.ImmuneUntil + 0.1, "boss");
            T.Close(v0 + s.Max * 0.1, s.Value);
        }
        [Test] public void 한동안_안_맞으면_감쇠()
        {
            var s = Combat.NewStagger(1000, "elite");
            Combat.AddStagger(s, s.Max * 0.5, 0, "elite");
            Combat.DecayStagger(s, 1, 1); T.Close(s.Max * 0.5, s.Value);
            Combat.DecayStagger(s, 10, 1); T.Close(s.Max * (0.5 - Cfg("stagger", "decayPerSec")), s.Value);
        }
        [Test] public void 피격_반응_단계()
        {
            double C(string k) => Cfg("reactions", k);
            Assert.AreEqual("none", Combat.HitTier(C("flinch") * 50, 100));
            Assert.AreEqual("flinch", Combat.HitTier(C("flinch") * 100 + 0.1, 100));
            Assert.AreEqual("push", Combat.HitTier(C("push") * 100 + 0.1, 100));
            Assert.AreEqual("knockdown", Combat.HitTier(C("knockdown") * 100 + 0.1, 100));
            Assert.AreEqual("push", Combat.HitTier(C("knockdown") * 100 + 0.1, 100, canFall: false));
            Assert.AreEqual("knockdown", Combat.HitTier(C("knockdown") * C("strongKnockdownMul") * 100 + 0.1, 100, strong: true));
        }
        [Test] public void 오버킬_남은_체력의_2배_이상()
        {
            Assert.IsTrue(Combat.IsOverkill(20, 10));
            Assert.IsFalse(Combat.IsOverkill(19, 10));
        }

        static List<string> Ids(StatusSet st, HitFlags hit) => Combat.ReactionsFor(st, hit).Select(r => r.Id).ToList();
        [Test] public void 빙결_강한_타격_파쇄()
        {
            CollectionAssert.Contains(Ids(new StatusSet { Frozen = true }, new HitFlags { Strong = true }), "shatter");
            CollectionAssert.DoesNotContain(Ids(new StatusSet { Frozen = true }, new HitFlags()), "shatter");
        }
        [Test] public void 출혈_치명타_동맥_절단() => T.Eq(new[] { "arterial" }, Ids(new StatusSet { Bleed = true }, new HitFlags { Crit = true }));
        [Test] public void 화염_독_독연_폭발()
        {
            CollectionAssert.Contains(Ids(new StatusSet { Burn = true, Poison = true }, new HitFlags()), "toxic_blast");
            Assert.AreEqual(0, Ids(new StatusSet { Burn = true }, new HitFlags()).Count);
        }
        [Test] public void 기절_무력화_처형_확정_치명타()
        {
            CollectionAssert.Contains(Ids(new StatusSet { Stun = true }, new HitFlags { Execute = true }), "sure_crit");
            CollectionAssert.Contains(Ids(new StatusSet { Staggered = true }, new HitFlags { Execute = true }), "sure_crit");
            Assert.AreEqual(0, Ids(new StatusSet(), new HitFlags { Execute = true }).Count);
        }
        [Test] public void 넘어짐_함정_넘어진_시간_2배() => T.Eq(new[] { "trap_fall" }, Ids(new StatusSet { Knockdown = true }, new HitFlags { Trap = true }));

        [Test] public void 같은_대상_피해는_하나로()
        {
            var m = new DamageMerger(0.3);
            Assert.AreEqual("new", m.Add(1, 10, 0).Action);
            var u = m.Add(1, 5, 0.2, crit: true);
            Assert.AreEqual("update", u.Action); Assert.AreEqual(15, u.Entry.Total); Assert.IsTrue(u.Entry.Crit);
            Assert.AreEqual("new", m.Add(1, 5, 0.35).Action);
            Assert.AreEqual("new", m.Add(2, 5, 0.36).Action);
        }
        [Test] public void 반응_피해는_따로()
        {
            var m = new DamageMerger(0.3);
            m.Add(1, 10, 0);
            Assert.AreEqual("new", m.Add(1, 30, 0.1, kind: "reaction").Action);
        }
        [Test] public void 표시_설정()
        {
            Assert.IsFalse(Combat.ShowDamageNumber("off"));
            Assert.IsFalse(Combat.ShowDamageNumber("crit"));
            Assert.IsTrue(Combat.ShowDamageNumber("crit", crit: true));
            Assert.IsTrue(Combat.ShowDamageNumber("crit", kind: "reaction"));
            Assert.IsTrue(Combat.ShowDamageNumber("merged"));
        }
        [Test] public void 학살_연쇄()
        {
            var c = new MassacreChain(); var x = Cfg("massacre", "xpPerKillPct");
            Assert.AreEqual(0, c.Kill(0)); Assert.AreEqual(0, c.Kill(1));
            Assert.AreEqual(x, c.Kill(2));
            Assert.AreEqual(x * 2, c.Kill(3.5));
            Assert.IsNull(c.Expire(4));
            Assert.AreEqual(4, c.Expire(6));
            Assert.AreEqual(0, c.Kill(7));
        }
    }
}
