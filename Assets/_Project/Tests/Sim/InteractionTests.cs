// u0.18.0 스킬 오브젝트 상호작용: 규칙 19종 각각 발동 · 조합 등록 · 상한 · 재발동 간격 · 깊이 한도 · 결정성.
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Sim.Tests
{
    public class InteractionTests
    {
        [SetUp] public void Init() { Items.ResetUid(); Actor.ResetIds(); InteractEngine.Disabled = false; CascadeEngine.Disabled = false; }

        /// <summary>1층 세션 + 플레이어 앞에 몬스터 n마리 (체력 넉넉)</summary>
        public static GameSession Arena(int n, double gap = 1.0, int seed = 7, double hp = 1e6)
        {
            var profile = Save.DefaultProfile();
            var run = Departure.Depart(profile, out _);
            GlobalRng.Instance.Reseed(seed);
            var s = new GameSession(run, profile);
            var w = s.World;
            while (w.Monsters.Count < n) w.Monsters.Add(new Monster(w.Monsters[0].Def, null, 1, 1));
            for (int i = 0; i < w.Monsters.Count; i++)
            {
                var m = w.Monsters[i];
                if (i < n) { m.X = w.Player.X + 2 + (i % 3) * gap; m.Y = w.Player.Y + (i / 3) * gap * 0.6; m.Hp = m.MaxHp = hp; m.Dead = false; m.Breakable = null; }
                else m.Dead = true;
            }
            w.Monsters.RemoveAll(m => m.Dead);
            foreach (var m in w.Monsters) m.Speed = 0;
            w.RefreshStats();
            return s;
        }
        public static void Run(World w, double sec) { for (double t = 0; t < sec; t += 1.0 / 60) w.Update(1.0 / 60, null); }
        static double Lost(World w) => w.Monsters.Sum(m => m.MaxHp - m.Hp);

        static IEnumerable<string> RuleIds() => InteractData.RULES.Select(r => r.Id);

        [Test] public void 규칙은_열아홉_가지다() => Assert.That(InteractData.RULES.Count, Is.EqualTo(19));

        [Test]
        public void 태그는_오브젝트_13종과_원소_8종이다()
        {
            Assert.That(InteractData.OBJECT_TAGS.Length, Is.EqualTo(13));
            Assert.That(InteractData.ELEMENT_TAGS.Length, Is.EqualTo(8));
            foreach (var r in InteractData.RULES) Assert.That(r.Name, Is.Not.Empty, r.Id);
        }

        [TestCaseSource(nameof(RuleIds))]
        public void 규칙마다_실제로_일어난다(string id)
        {
            var s = Arena(6); var w = s.World; var I = w.Interact;
            var fired = new List<string>(); I.Fired += fired.Add;
            var m = w.Monsters[0];
            Assert.That(I.Demo(id, m.X, m.Y), Is.True, $"{id}: 일어난 것 {string.Join(",", fired)}");
            Assert.That(fired, Does.Contain(id));
            Run(w, 1.0);   // 결과가 돌아가도 예외 없음
        }

        [TestCaseSource(nameof(RuleIds))]
        public void 처음_일어나면_조합이_발견된다(string id)
        {
            if (CascadeData.GetCombo(id) == null) { Assert.Pass("조합 없는 규칙"); return; }
            var s = Arena(6); var w = s.World;
            var found = new List<string>(); w.Cascade.ComboFound += found.Add;
            w.Interact.Demo(id, w.Monsters[0].X, w.Monsters[0].Y);
            Assert.That(found, Does.Contain(id));
            Assert.That(s.Profile.Combos, Does.Contain(id));
        }

        [Test]
        public void 상호작용_조합은_14가지이고_모두_규칙이나_열가지_재앙이다()
        {
            var ic = CascadeData.COMBOS.Where(c => c.Requires?.Interactions != null).ToList();
            Assert.That(ic.Count, Is.EqualTo(14));
            foreach (var c in ic) foreach (var i in c.Requires.Interactions) Assert.That(InteractData.Get(i) != null || i == "ten_plagues", Is.True, c.Id);
            var old = new[] { "blood_circus", "plague_storm", "prism_burst", "twin_storm" };
            foreach (var o in old) Assert.That(CascadeData.GetCombo(o).Requires.Interactions, Is.Null);
        }

        [TestCase("tornado", 6)]
        [TestCase("cloud", 3)]
        [TestCase("puddle", 12)]
        [TestCase("swarm", 4)]
        public void 동시에_있는_수는_상한을_넘지_않는다(string kind, int cap)
        {
            var s = Arena(1); var w = s.World; var I = w.Interact; var p = w.Player;
            for (int i = 0; i < cap + 5; i++)
            {
                if (kind == "tornado") I.SpawnTornado("tornado", p.X, p.Y, new Vec(1, 0), 10, 1, 0, 10, 0, 1);
                else if (kind == "cloud") I.SpawnCloud("thundercloud", 10, 10, 1, 4);
                else if (kind == "puddle") I.SpawnPuddle(i % 2 == 0 ? "puddle_oil" : "puddle_poison", "oil_flask", p.X + i * 3, p.Y + 40, 0.5, 10);
                else I.SpawnSwarm("locust_swarm", p.X, p.Y, 10, 10, 0, 0.5, 1);
            }
            Assert.That(I.Objects.Count(o => !o.Dead && InteractData.CapGroup(o.Kind) == kind), Is.EqualTo(cap));
            Assert.That(I.Stats.Evicted, Is.EqualTo(5));
            Assert.That(InteractData.Cap(kind), Is.EqualTo(cap));
        }

        [Test]
        public void 같은_쌍은_재발동_간격_안에_다시_일어나지_않는다()
        {
            var s = Arena(3); var w = s.World; var I = w.Interact; var m = w.Monsters[0];
            I.SpawnPuddle("puddle_water", "rain_bolt", m.X, m.Y, 1.5, 10);
            I.Touch(m.X, m.Y, 0.3, 0, "lightning");
            I.Touch(m.X, m.Y, 0.3, 0, "lightning");
            Assert.That(I.Stats.Rules["conduction_field"], Is.EqualTo(1));
            Assert.That(I.Stats.PairSkips, Is.GreaterThanOrEqualTo(1));
            w.Time += InteractData.PairCooldown + 0.01;
            I.Touch(m.X, m.Y, 0.3, 0, "lightning");
            Assert.That(I.Stats.Rules["conduction_field"], Is.EqualTo(2));
        }

        [Test]
        public void 상호작용은_연쇄_깊이를_하나씩_쓰고_한도에서_멈춘다()
        {
            var s = Arena(1); var w = s.World; var I = w.Interact; var m = w.Monsters[0];
            var t = I.SpawnTornado("tornado", m.X, m.Y, new Vec(1, 0), 10, 1, 0, 5, 0, 1);
            I.Touch(m.X, m.Y, 0.3, 0, "fire");
            Assert.That(t.Depth, Is.EqualTo(1));
            var u = I.SpawnTornado("tornado", m.X + 5, m.Y, new Vec(1, 0), 10, 1, 0, 5, 0, 1);
            u.Depth = I.MaxDepth();
            I.Touch(u.X, u.Y, 0.3, 0, "fire");
            Assert.That(u.Variants, Does.Not.Contain("fire_tornado"));
            Assert.That(I.Stats.DepthCapped, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void 회오리는_원소를_하나만_흡수한다_폭풍의_눈이면_둘()
        {
            var s = Arena(1); var w = s.World; var I = w.Interact; var m = w.Monsters[0];
            var t = I.SpawnTornado("tornado", m.X, m.Y, new Vec(1, 0), 10, 1, 0, 5, 0, 1);
            I.Touch(m.X, m.Y, 0.3, 0, "fire"); I.Touch(m.X, m.Y, 0.3, 0, "cold");
            Assert.That(t.Absorbed, Is.EqualTo(new[] { "fire" }));
            s.Run.Skills.Add("eye_of_storm");
            var u = I.SpawnTornado("tornado", m.X + 6, m.Y, new Vec(1, 0), 10, 1, 0, 5, 0, 1);
            Assert.That(u.R, Is.EqualTo(1.3).Within(1e-9));
            I.Touch(u.X, u.Y, 0.3, 0, "fire"); I.Touch(u.X, u.Y, 0.3, 0, "cold");
            Assert.That(u.Absorbed, Is.EquivalentTo(new[] { "fire", "cold" }));
        }

        [Test]
        public void 같은_시드면_결과가_같다()
        {
            double Once()
            {
                Items.ResetUid(); Actor.ResetIds();
                var s = Arena(9, 1.0, 11); var w = s.World; var r = s.Ctrl.Runner; var m = w.Monsters[0];
                r.CastActive("tornado", m, m.Pos);
                r.CastActive("meteor_shower", m, m.Pos);
                r.CastActive("thundercloud", m, m.Pos);
                r.CastActive("oil_flask", m, m.Pos);
                Run(w, 4);
                return Lost(w) + w.Interact.Stats.Fired * 1e-3;
            }
            var a = Once(); var b = Once();
            Assert.That(a, Is.GreaterThan(0));
            Assert.That(b, Is.EqualTo(a));
        }

        [Test]
        public void 끄면_일어나지_않는다()
        {
            var s = Arena(1); var w = s.World; var I = w.Interact; var m = w.Monsters[0];
            InteractEngine.Disabled = true;
            try { Assert.That(I.Demo("fire_tornado", m.X, m.Y), Is.False); }
            finally { InteractEngine.Disabled = false; }
        }

        [Test]
        public void 연쇄_번개가_물웅덩이에_닿으면_전도된다()
        {
            var s = Arena(4); var w = s.World; var I = w.Interact; var m = w.Monsters[0];
            I.SpawnPuddle("puddle_water", "rain_bolt", m.X, m.Y, 1.5, 10);
            w.Cascade.Start(w.Monsters[1], "spark_bolt", "lightning", new List<ChainMod> { new ChainMod { Mod = "chain", N = 3 } }, 60, 0);
            w.Cascade.Drain();
            Assert.That(I.Stats.Rules.ContainsKey("conduction_field"), Is.True);
        }
    }
}
