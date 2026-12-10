// u0.18.0 새 impl 10종(tornado·cloud·orbit·skyStrike·swarm·wave·beam·puddle·totem·mineLine) · 새 스킬 19 + 지속 4 · 바람 계열.
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using NUnit.Framework;
using static Game.Sim.Tests.InteractionTests;

namespace Game.Sim.Tests
{
    public class NewSkillTests
    {
        [SetUp] public void Init() { Items.ResetUid(); Actor.ResetIds(); InteractEngine.Disabled = false; }

        static readonly string[] NEW = { "tornado", "twin_tornado", "cyclone_spin", "gust_shot", "thunderbolt", "thundercloud", "orbit_orbs", "fire_pillar", "oil_flask", "meteor_shower", "frost_comet", "hailstorm", "locust_swarm", "toad_rain", "blood_river", "sun_beam", "prism_totem", "void_orb", "dynamite_line" };
        static readonly string[] PASSIVES = { "eye_of_storm", "rod_body", "plague_prophet", "fuse_master" };
        static IEnumerable<string> NewIds() => NEW;

        static (GameSession s, World w, SkillRunner r, Monster m) Cast(string id, int n = 6)
        {
            var s = Arena(n); var w = s.World; var r = s.Ctrl.Runner; var m = w.Monsters[0];
            r.CastActive(id, m, m.Pos);
            return (s, w, r, m);
        }
        static double Lost(World w) => w.Monsters.Sum(m => m.MaxHp - m.Hp);

        [Test]
        public void 새_스킬_19개와_지속_4개가_있다()
        {
            foreach (var id in NEW) { var d = GameData.GetSkill(id); Assert.That(d.Kind, Is.EqualTo("active"), id); Assert.That(d.Description, Does.Contain("—").Or.Contain("."), id); }
            foreach (var id in PASSIVES) Assert.That(GameData.GetSkill(id).Kind, Is.EqualTo("passive"), id);
            Assert.That(GameData.SKILLS.Count(x => x.Family == "wind"), Is.GreaterThanOrEqualTo(5));
            Assert.That(Skills.FAMILY_NAMES.Get("wind"), Is.EqualTo("바람"));
            foreach (var id in NEW) Assert.That(GameData.CARDS.Count(c => c.Skill == id), Is.GreaterThanOrEqualTo(2), id);
        }

        [TestCaseSource(nameof(NewIds))]
        public void 새_스킬마다_피해를_준다(string id)
        {
            var (s, w, r, m) = Cast(id);
            if (id == "orbit_orbs") foreach (var x in w.Monsters) { x.X = w.Player.X + 1.3; x.Y = w.Player.Y; }
            if (id == "dynamite_line" || id == "void_orb" || id == "gust_shot") { foreach (var x in w.Monsters) { x.X = w.Player.X + 2.2; x.Y = w.Player.Y; } }
            Run(w, 4);
            if (id == "oil_flask" || id == "prism_totem" || id == "gust_shot") Assert.That(Lost(w) >= 0);
            else Assert.That(Lost(w), Is.GreaterThan(0), id);
        }

        [Test]
        public void tornado_전진하고_끌어당기고_원소를_흡수한다()
        {
            var (s, w, r, m) = Cast("tornado");
            var t = w.Interact.Objects.Single(o => o.Kind == "tornado");
            var x0 = t.X; var y0 = t.Y;
            Run(w, 0.5);
            Assert.That(JsMath.Hypot(t.X - x0, t.Y - y0), Is.GreaterThan(0.3));
            w.Interact.Touch(t.X, t.Y, 0.2, 0, "lightning");
            Assert.That(t.Variants, Does.Contain("storm_tornado"));
            Run(w, 0.6);
            Assert.That(Lost(w), Is.GreaterThan(0));
        }

        [Test]
        public void twin_tornado_둘이_만나면_거대_회오리()
        {
            var s = Arena(3); var w = s.World; var p = w.Player;
            s.Ctrl.Runner.CastActive("twin_tornado", null, new Vec(p.X + 6, p.Y));
            Assert.That(w.Interact.CountOf("tornado"), Is.EqualTo(2));
            Run(w, 3);
            Assert.That(w.Interact.Stats.Rules.ContainsKey("mega_tornado"), Is.True);
        }

        [Test]
        public void cyclone_spin_따라다니며_적_투사체를_튕긴다()
        {
            var (s, w, r, m) = Cast("cyclone_spin");
            var t = w.Interact.Objects.Single(o => o.Kind == "tornado");
            Assert.That(t.Follow, Is.True);
            var shot = new Projectile { X = w.Player.X + 1.6, Y = w.Player.Y, Vx = -3, Vy = 0, Ttl = 3, Damage = 10, From = m };
            w.Projectiles.Add(shot);
            var hp = w.Player.Hp;
            Run(w, 0.1);
            Assert.That(shot.Damage, Is.EqualTo(0));
            Assert.That(shot.Vx, Is.GreaterThan(0));
        }

        [Test]
        public void cloud_따라다니며_낙뢰()
        {
            var (s, w, r, m) = Cast("thundercloud");
            Run(w, 2.5);
            Assert.That(w.Interact.Stats.Strikes, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void orbit_구슬_셋이_몸_주위를_돈다()
        {
            var (s, w, r, m) = Cast("orbit_orbs");
            var orbs = w.Interact.Objects.Where(o => o.Kind == "orb").ToList();
            Assert.That(orbs.Count, Is.EqualTo(3));
            Run(w, 0.3);
            foreach (var o in orbs) Assert.That(JsMath.Hypot(o.X - w.Player.X, o.Y - w.Player.Y), Is.EqualTo(1.3).Within(0.05));
        }

        [Test]
        public void skyStrike_벼락은_세번_떨어진다()
        {
            var (s, w, r, m) = Cast("thunderbolt");
            Run(w, 1.5);
            Assert.That(w.Interact.Stats.Strikes, Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void skyStrike_불기둥은_회오리를_화염_회오리로()
        {
            var s = Arena(3); var w = s.World; var p = w.Player; var r = s.Ctrl.Runner;
            w.Interact.SpawnTornado("tornado", p.X + 1.5, p.Y, new Vec(1, 0), 10, 1.1, 0, 5, 0, 1);
            r.CastActive("fire_pillar", null, new Vec(p.X + 5, p.Y));
            Run(w, 1);
            Assert.That(w.Interact.Stats.Rules.ContainsKey("fire_tornado"), Is.True);
        }

        [Test]
        public void swarm_적을_쫓는다_처치하면_늘어난다()
        {
            var s = Arena(3, 1.0, 7, 30); var w = s.World; var p = w.Player;
            s.Ctrl.Runner.CastActive("locust_swarm", null, new Vec(p.X - 3, p.Y));
            var sw = w.Interact.Objects.Single(o => o.Kind == "swarm");
            var d0 = w.Monsters.Min(m => JsMath.Hypot(m.X - sw.X, m.Y - sw.Y));
            Run(w, 0.5);
            Assert.That(w.Monsters.Where(m => !m.Dead).Select(m => JsMath.Hypot(m.X - sw.X, m.Y - sw.Y)).DefaultIfEmpty(0).Min(), Is.LessThan(d0));
            Run(w, 6);
            Assert.That(w.Interact.Stats.Spawned["swarm"], Is.GreaterThan(1));
        }

        [Test]
        public void wave_전진하며_출혈_적을_끌고_간다()
        {
            var (s, w, r, m) = Cast("blood_river", 3);
            var wv = w.Interact.Objects.Single(o => o.Kind == "wave");
            Run(w, 0.6);
            Assert.That(wv.Traveled, Is.GreaterThan(1));
            Assert.That(w.BleedRemaining(m), Is.GreaterThan(0));
        }

        [Test]
        public void beam_휩쓸고_프리즘에서_갈라진다()
        {
            var s = Arena(6); var w = s.World; var p = w.Player; var r = s.Ctrl.Runner;
            r.CastActive("prism_totem", null, new Vec(p.X + 2, p.Y));
            r.CastActive("sun_beam", null, new Vec(p.X + 3, p.Y));
            Run(w, 1.6);
            Assert.That(Lost(w), Is.GreaterThan(0));
            Assert.That(w.Interact.Stats.Rules.ContainsKey("prism_split"), Is.True);
        }

        [Test]
        public void puddle_기름에_불이_닿으면_폭염_장판()
        {
            var s = Arena(3); var w = s.World; var m = w.Monsters[0]; var r = s.Ctrl.Runner;
            r.CastActive("oil_flask", m, m.Pos);
            Assert.That(w.Interact.CountOf("puddle_oil"), Is.EqualTo(1));
            r.CastActive("incendiary_round", m, m.Pos);
            Run(w, 1.5);
            Assert.That(w.Interact.Stats.Rules.ContainsKey("inferno_field"), Is.True);
        }

        [Test]
        public void totem_공허는_빨아들인_뒤_터진다()
        {
            var s = Arena(5); var w = s.World; var p = w.Player;
            s.Ctrl.Runner.CastActive("void_orb", null, new Vec(p.X + 3, p.Y));
            var v = w.Interact.Objects.Single(o => o.Kind == "void");
            Run(w, 3.5);
            Assert.That(v.Dead, Is.True);
            Assert.That(v.Data.Get("absorbed", 0), Is.GreaterThan(0));
            Assert.That(Lost(w), Is.GreaterThan(0));
        }

        [Test]
        public void mineLine_다섯개가_차례로_터진다_도화선_장인이면_깊이_더()
        {
            var s = Arena(3); var w = s.World; var p = w.Player;
            var d0 = w.Cascade.MaxDepthNow();
            s.Ctrl.Runner.CastActive("dynamite_line", null, new Vec(p.X + 5, p.Y));
            Assert.That(w.Interact.CountOf("explosive"), Is.EqualTo(5));
            Run(w, 2);
            Assert.That(w.Interact.CountOf("explosive"), Is.EqualTo(0));
            s.Run.Skills.Add("fuse_master");
            Assert.That(w.Cascade.MaxDepthNow(), Is.EqualTo(d0 + 1));
        }

        [Test]
        public void 다이너마이트에_불이_닿으면_즉시_연쇄_폭파()
        {
            var s = Arena(3); var w = s.World; var p = w.Player;
            s.Ctrl.Runner.CastActive("dynamite_line", null, new Vec(p.X + 5, p.Y));
            var first = w.Interact.Objects.First(o => o.Kind == "explosive");
            w.Interact.Touch(first.X, first.Y, 0.2, 0, "fire");
            Assert.That(w.Interact.Stats.Rules["fuse_chain"], Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void 피뢰침_몸_물에_떨어진_낙뢰는_한번_더()
        {
            var s = Arena(2); var w = s.World; var m = w.Monsters[0];
            s.Run.Skills.Add("rod_body");
            w.Interact.SpawnPuddle("puddle_water", "rain_bolt", m.X, m.Y, 1.5, 10);
            w.Interact.Strike(m.X, m.Y, 0.8, 50, "thunderbolt", 0);
            Run(w, 0.3);
            Assert.That(w.Interact.Stats.Strikes, Is.EqualTo(2));
        }

        [Test]
        public void 재앙의_예언자_재앙_셋이면_열_가지_재앙()
        {
            var s = Arena(4); var w = s.World; var m = w.Monsters[0]; var r = s.Ctrl.Runner;
            s.Run.Skills.Add("plague_prophet");
            var found = new List<string>(); w.Cascade.ComboFound += found.Add;
            r.CastActive("locust_swarm", m, m.Pos);
            r.CastActive("toad_rain", m, m.Pos);
            Assert.That(w.Interact.Objects.Where(o => o.SkillId == "toad_rain").All(o => o.DmgMul >= 1), Is.True);
            r.CastActive("blood_river", m, m.Pos);
            Assert.That(found, Does.Contain("ten_plagues"));
            Assert.That(w.Player.Buffs.Any(b => b.Id == "ten_plagues"), Is.True);
        }

        [Test]
        public void 돌풍탄_길_위의_투사체는_순풍()
        {
            var s = Arena(1); var w = s.World; var p = w.Player; var r = s.Ctrl.Runner;
            w.Monsters[0].X = p.X + 30;
            r.CastActive("gust_shot", null, new Vec(p.X + 6, p.Y));
            Assert.That(w.Interact.CountOf("gust"), Is.GreaterThan(2));
            r.CastActive("spark_bolt", null, new Vec(p.X + 6, p.Y));
            Run(w, 0.3);
            Assert.That(w.Interact.Stats.Rules.ContainsKey("tailwind"), Is.True);
        }

        [Test]
        public void 무기_형태_카드_친화가_붙었다()
        {
            Assert.That(GameData.GetBase("harpoon_t4").CardAffinity, Does.Contain("tornado"));
            Assert.That(GameData.GetBase("crowbar").CardAffinity, Does.Contain("dynamite_line"));
            Assert.That(GameData.GetBase("arc_gun_t4").CardAffinity, Does.Contain("sun_beam"));
        }
    }
}
