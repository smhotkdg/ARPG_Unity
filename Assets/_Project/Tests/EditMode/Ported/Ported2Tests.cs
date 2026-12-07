// 웹 tests/*.test.ts 이식 (2): stats · movement · controls
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests.Ported
{
    /// <summary>tests/stats.test.ts</summary>
    public class StatsTests
    {
        [SetUp] public void Init() => T.Reset();
        static Stats Calc(double level, Equipment eq, List<Effect> buffs = null) => StatCalc.ComputeStats(new StatInput { Level = level, Equipment = eq, Buffs = buffs });

        [Test] public void 맨손_기본값()
        {
            var s = Calc(1, Save.EmptyEquipment());
            Assert.AreEqual(StatCalc.PLAYER_BASE.unarmedMin, s.MinDamage);
            Assert.AreEqual(StatCalc.PLAYER_BASE.unarmedMax, s.MaxDamage);
            Assert.AreEqual(StatCalc.PLAYER_BASE.maxHp, s.MaxHp);
        }
        [Test] public void 무기_베이스_피해_피해퍼센트_고정피해()
        {
            var eq = Save.EmptyEquipment();
            var w = Items.CreateItem("dig_pickaxe");
            w.Affixes = new List<AffixRoll> { new AffixRoll { Stat = "damagePct", Value = 20 }, new AffixRoll { Stat = "flatDamage", Value = 3 } };
            eq["weapon"] = w;
            var s = Calc(1, eq);
            Assert.AreEqual(JsMath.Round((10 + 3) * 1.2), s.MinDamage);
            Assert.AreEqual(JsMath.Round((19 + 3) * 1.2), s.MaxDamage);
            T.Close(1.0, s.AttacksPerSecond);
        }
        [Test] public void 무기_소켓은_무기효과_방어구_소켓은_방어구효과()
        {
            var eq = Save.EmptyEquipment();
            var w = Items.CreateItem("rusty_machete", "normal", 2); w.Socketed = new List<string> { "bull" };
            var h = Items.CreateItem("pith_helmet", "normal", 3); h.Socketed = new List<string> { "bull", "flame" };
            eq["weapon"] = w; eq["helm"] = h;
            var s = Calc(1, eq);
            Assert.AreEqual(8, s.DamagePct);
            Assert.AreEqual(StatCalc.PLAYER_BASE.maxHp + 20, s.MaxHp);
            Assert.AreEqual(15, s.FireRes);
            Assert.AreEqual(0, s.FireDamage);
        }
        [Test] public void 룬워드_효과와_개별_룬_효과_모두_적용()
        {
            var eq = Save.EmptyEquipment();
            var w = Items.CreateItem("rusty_machete", "normal", 2); w.Socketed = new List<string> { "flame", "falcon" }; w.Runeword = "sun_ember"; w.RwRolls = new List<double> { 11, 9 };
            eq["weapon"] = w;
            var s = Calc(1, eq);
            Assert.AreEqual(6, s.FireDamage);
            Assert.AreEqual(8, s.AttackSpeedPct);
            Assert.AreEqual(11, s.FireExplodeChance);
            Assert.AreEqual(9, s.MoveSpeedPct);
        }
        [Test] public void 저항_상한_75()
        {
            var eq = Save.EmptyEquipment();
            var a = Items.CreateItem("leather_vest"); a.Affixes = new List<AffixRoll> { new AffixRoll { Stat = "fireRes", Value = 200 } };
            eq["armor"] = a;
            Assert.AreEqual(StatCalc.RES_CAP, Calc(1, eq).FireRes);
        }
        [Test] public void 레벨당_체력_마나_증가_버프_반영()
        {
            var s1 = Calc(1, Save.EmptyEquipment());
            var s5 = Calc(5, Save.EmptyEquipment(), new List<Effect> { new Effect("damagePct", 30) });
            Assert.Greater(s5.MaxHp, s1.MaxHp);
            Assert.Greater(s5.DamagePct, 30);
        }
        [Test] public void 비교_장비_교체_시_스탯_차이()
        {
            var eq = Save.EmptyEquipment();
            var before = Calc(1, eq);
            var eq2 = eq.Clone(); eq2["helm"] = Items.CreateItem("leaders_pith");
            var after = Calc(1, eq2);
            Assert.AreEqual(12, StatCalc.DiffStats(before, after).FirstOrDefault(d => d.Label == "방어도")?.Delta);
        }
        [Test] public void itemEffects_유니크_고정_옵션_포함()
        {
            var it2 = Items.CreateItem("leaders_pith", "unique"); it2.UniqueId = "vanished_leader_helm";
            Assert.IsTrue(StatCalc.ItemEffects(it2).Any(e => e.Stat == "magicFind" && e.Value == 35));
        }
    }

    /// <summary>tests/movement.test.ts</summary>
    public class MovementTests
    {
        const double PLAYER_R = 0.28 * 0.85;

        [Test] public void 모든_방이_시작_방과_연결_묘비를_놓아도_유지()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                var m = MapGen.GenerateField(new Rng(seed));
                foreach (var r in m.Rooms) foreach (var c in MapGen.DecorationSpots(m, r)) m.Set(c.X, c.Y, 0);
                var d = MapGen.BfsDistances(m, m.Start);
                foreach (var r in m.Rooms)
                {
                    var c = m.RoomCenter(r);
                    Assert.GreaterOrEqual(d[(int)(c.Y * m.Width + c.X)], 0, $"seed {seed}");
                }
                Assert.Greater(d[(int)(m.Exit.Y * m.Width + m.Exit.X)], 0);
            }
        }
        [Test] public void 통로는_최소_3칸_폭()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                var m = MapGen.GenerateField(new Rng(seed));
                for (int y = 0; y < m.Height; y++) for (int x = 0; x < m.Width; x++)
                    {
                        if (!m.IsFloor(x, y)) continue;
                        int h = 1; for (int k = 1; m.IsFloor(x - k, y); k++) h++; for (int k = 1; m.IsFloor(x + k, y); k++) h++;
                        int v = 1; for (int k = 1; m.IsFloor(x, y - k); k++) v++; for (int k = 1; m.IsFloor(x, y + k); k++) v++;
                        Assert.GreaterOrEqual(Math.Max(h, v), 3, $"seed {seed} ({x},{y})");
                    }
            }
        }
        [Test] public void 보스_아레나_연결()
        {
            var m = MapGen.GenerateBossArena();
            Assert.Greater(MapGen.BfsDistances(m, m.Start)[(int)(m.Exit.Y * m.Width + m.Exit.X)], 0);
        }

        static GameMap Box()
        {
            var m = new GameMap(12, 12);
            for (int y = 1; y <= 10; y++) for (int x = 1; x <= 10; x++) m.Set(x, y, 1);
            return m;
        }
        [Test] public void 벽을_통과하지_않는다_빠른_대시_포함()
        {
            var p = Collision.SweepCircle(Box(), 5, 5, 20, 0, PLAYER_R);
            Assert.LessOrEqual(p.X, 10.5 - PLAYER_R + 1e-6);
        }
        [Test] public void 벽에_비스듬히_부딪히면_미끄러진다()
        {
            var p = Collision.SweepCircle(Box(), 10.5 - PLAYER_R, 5, 0.5, 0.5, PLAYER_R);
            Assert.Greater(p.Y, 5.45);
            Assert.LessOrEqual(p.X, 10.5 - PLAYER_R + 1e-6);
        }
        [Test] public void 볼록한_모서리를_둥글게_돌아_나간다()
        {
            var m = new GameMap(12, 12);
            for (int y = 1; y <= 3; y++) for (int x = 1; x <= 10; x++) m.Set(x, y, 1);
            for (int y = 1; y <= 10; y++) for (int x = 8; x <= 10; x++) m.Set(x, y, 1);
            var p = new Vec(6, 3);
            for (int i = 0; i < 60; i++) p = Collision.SweepCircle(m, p.X, p.Y, 0.07, 0.07, PLAYER_R);
            Assert.Greater(p.Y, 5);
            Assert.IsTrue(m.IsFloor(JsMath.Round(p.X), JsMath.Round(p.Y)));
        }
        [Test] public void 벽_안에_겹쳐_있으면_밀려난다()
        {
            var p = Collision.ResolveWalls(Box(), 10.6, 5, PLAYER_R);
            Assert.LessOrEqual(p.X, 10.5 - PLAYER_R + 1e-6);
        }
    }

    /// <summary>tests/controls.test.ts</summary>
    public class ControlsTests
    {
        [SetUp] public void Init() => T.Reset();
        static readonly string[] SK = { "skill1", "skill2", "skill3", "skill4" };

        [Test] public void 키설정_기본값()
        {
            T.Eq(new[] { "Q", "E", "R", "F" }, SK.Select(a => Keybinds.DefaultKeymap("action")[a]).ToArray());
            T.Eq(new[] { "Q", "W", "E", "R" }, SK.Select(a => Keybinds.DefaultKeymap("classic")[a]).ToArray());
            var k = Keybinds.DefaultKeymap("action");
            T.Eq(new[] { "SPACE", "G", "TAB", "I", "K", "M" }, new[] { k["dash"], k["pickup"], k["nearby"], k["inventory"], k["codex"], k["map"] });
        }
        [Test] public void 물리_키_코드에서_키_이름()
        {
            Assert.AreEqual("Q", Keybinds.CodeToKey("KeyQ")); Assert.AreEqual("3", Keybinds.CodeToKey("Digit3")); Assert.AreEqual("SPACE", Keybinds.CodeToKey("Space"));
            Assert.AreEqual("TAB", Keybinds.CodeToKey("Tab")); Assert.AreEqual("ESCAPE", Keybinds.CodeToKey("Escape")); Assert.AreEqual("F5", Keybinds.CodeToKey("F5"));
        }
        [Test] public void 다시_지정_맞바꿈_예약키_되돌리기()
        {
            var ov = new JsDict<JsDict<string>>();
            T.Eq(new { ok = true, swappedWith = (string)null }, Keybinds.Rebind(ov, "action", "inventory", "B"));
            Assert.AreEqual("B", Keybinds.KeymapOf("action", ov)["inventory"]);
            T.Eq(new { ok = true, swappedWith = "pickup" }, Keybinds.Rebind(ov, "action", "skill1", "G"));
            var km = Keybinds.KeymapOf("action", ov);
            Assert.AreEqual("G", km["skill1"]); Assert.AreEqual("Q", km["pickup"]);
            Assert.AreEqual("pickup", Keybinds.ActionOfKey(km, "Q"));
            Assert.IsFalse(Keybinds.Rebind(ov, "action", "skill2", "W").Ok);
            Assert.IsTrue(Keybinds.Rebind(ov, "classic", "skill2", "W").Ok);
            Assert.IsFalse(Keybinds.Rebind(ov, "action", "dash", "ESCAPE").Ok);
            Keybinds.ResetKeybinds(ov, "action");
            T.Eq(Keybinds.DefaultKeymap("action"), Keybinds.KeymapOf("action", ov));
            Assert.AreEqual("W", Keybinds.KeymapOf("classic", ov)["skill2"]);
        }
        [Test] public void 키와_설정은_세이브에_저장되고_다시_불러와진다()
        {
            var p = Save.DefaultProfile();
            Keybinds.Rebind(p.Settings.Keybinds, "action", "inventory", "B");
            p.Settings.AutoPickup = false; p.Settings.CastMode = "release";
            var q = Save.FromSaved(JObject.Parse(Save.ToSaved(p).ToString()));
            Assert.AreEqual("B", Keybinds.KeymapOf("action", q.Settings.Keybinds)["inventory"]);
            Assert.IsFalse(q.Settings.AutoPickup); Assert.AreEqual("release", q.Settings.CastMode);
            var old = Save.FromSaved(new JObject { ["settings"] = new JObject { ["controlMode"] = "classic" } });
            T.Match(new { controlMode = "classic", autoPickup = true, alwaysLabels = false, minimap = true, keybinds = new { } }, old.Settings);
        }

        static PickCandidate C(int id, double x, double rank, string kind = "item") => new PickCandidate { Id = id, X = x, Y = 0, Kind = kind, Rank = rank };
        [Test] public void 빠른_줍기_반경_안에서는_등급_우선()
        {
            var items = new List<PickCandidate> { C(1, 0.5, 1), C(2, 1.5, 6), C(3, 1.0, 6), C(4, 3, 9) };
            T.Eq(new { id = 3, walk = false }, Controls.QuickPickTarget(items, new Vec(0, 0)));
        }
        [Test] public void 반경_밖이면_가장_가까운_것으로_걸어간다()
        {
            T.Eq(new { id = 2, walk = true }, Controls.QuickPickTarget(new List<PickCandidate> { C(1, 5, 1), C(2, 4, 0, "gold") }, new Vec(0, 0)));
            Assert.IsNull(Controls.QuickPickTarget(new List<PickCandidate> { C(1, (double)Controls.CONTROLS["quickPickupWalkRange"] + 1, 9) }, new Vec(0, 0)));
            Assert.IsNull(Controls.QuickPickTarget(new List<PickCandidate> { C(1, 0.2, 9, "globe") }, new Vec(0, 0)));
        }
        [Test] public void 자동_줍기_대상()
        {
            T.Eq(new[] { "rune", "fragment" }, Controls.AutoPickKinds(true));
            T.Eq(new string[0], Controls.AutoPickKinds(false));
        }
        [Test] public void 주변_목록_반경_안만_등급_순()
        {
            var r = Controls.SortNearby(new List<PickCandidate> { C(1, 1, 1), C(2, 2, 8), C(3, 3, 9), C(4, 0.5, 4) }, new Vec(0, 0));
            T.Eq(new[] { 2, 4, 1 }, r.Select(x => x.Id).ToArray());
        }
        [Test] public void UI_스택_ESC()
        {
            var st = new Game.Sim.UiStack(); var closed = new List<string>();
            st.Push(new Game.Sim.UiEntry { Id = "inventory", Close = () => closed.Add("inventory") });
            st.Push(new Game.Sim.UiEntry { Id = "codex", Close = () => closed.Add("codex") });
            Assert.That(st.CloseTop(), Is.True); T.Eq(new[] { "codex" }, closed.ToArray()); T.Eq(new[] { "inventory" }, st.Ids().ToArray());
            st.Push(new Game.Sim.UiEntry { Id = "codex", Close = () => closed.Add("codex") });
            st.Push(new Game.Sim.UiEntry { Id = "inventory", Close = () => closed.Add("inventory") });   // 다시 열면 맨 위로
            T.Eq(new[] { "codex", "inventory" }, st.Ids().ToArray());
            st.CloseTop(); st.CloseTop();
            T.Eq(new[] { "codex", "inventory", "codex" }, closed.ToArray());
            Assert.That(st.CloseTop(), Is.False);   // 아무것도 없으면 false → 일시정지 메뉴
        }
    }
}
