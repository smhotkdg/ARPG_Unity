// u0.18.0 새 유물 14종(무기 6 · 장비 8): 데이터 · 드랍 풀 · 동작 훅.
using System.Linq;
using Game.Core;
using NUnit.Framework;
using static Game.Sim.Tests.InteractionTests;

namespace Game.Sim.Tests
{
    public class RelicMechanicsTests
    {
        [SetUp] public void Init() { Items.ResetUid(); Actor.ResetIds(); InteractEngine.Disabled = false; }

        static readonly string[] NEW = { "shu_whirl_harpoon", "set_storm_pick", "locust_khopesh", "ra_prism_gun", "hail_shotgun", "blood_river_trident",
            "eye_of_storm_helm", "lightning_rod_coat", "plague_scroll", "thundercloud_boots", "oil_belt", "prism_gloves", "void_lantern", "storm_ring" };

        static void Equip(World w, string id)
        {
            w.Cascade.ItemIds.Add(id);
            w.Cascade.Items.Add(CascadeEngine.Parse(id, GameData.GetUnique(id).Mechanics));
        }

        [Test]
        public void 새_유물_14종은_유물_규칙을_따른다()
        {
            foreach (var id in NEW)
            {
                var u = GameData.GetUnique(id);
                Assert.That(u.Relic, Is.True, id);
                Assert.That(u.MinDepth ?? 1, Is.GreaterThanOrEqualTo(2), id);
                Assert.That(GameData.GetBase(u.Base), Is.Not.Null, id);
                Assert.That((string)u.Mechanics["special"], Is.Not.Empty, id);
                Assert.That((string)u.Mechanics["text"], Is.Not.Empty, id);
            }
            Assert.That(Items.RelicPool(2).Select(u => u.Id), Is.SupersetOf(NEW));
            Assert.That(Items.UniquePool(10).Select(u => u.Id).Intersect(NEW), Is.Empty);
            foreach (var id in NEW) Assert.That(Items.IsRelic(Items.CreateRelic(new Rng(1), 10, id)), Is.True, id);
        }

        [Test]
        public void 슈의_회오리_작살_찌르면_작은_회오리가_원소를_흡수()
        {
            var s = Arena(2); var w = s.World; var m = w.Monsters[0];
            Equip(w, "shu_whirl_harpoon");
            w.ApplyBurn(m, 5);
            w.Interact.OnMainHit(m);
            var t = w.Interact.Objects.Single(o => o.Kind == "tornado");
            Assert.That(t.Source, Is.EqualTo("shu_whirl_harpoon"));
            Assert.That(t.Variants, Does.Contain("fire_tornado"));
            w.Interact.OnMainHit(m);
            Assert.That(w.Interact.CountOf("tornado"), Is.EqualTo(1), "재사용 대기");
        }

        [Test]
        public void 세트의_폭풍_곡괭이_낙뢰와_뇌운()
        {
            var s = Arena(2); var w = s.World; var m = w.Monsters[0];
            Equip(w, "set_storm_pick");
            for (int i = 0; i < 20 && w.Interact.CountOf("cloud") == 0; i++) w.Interact.OnMainHit(m);
            Assert.That(w.Interact.CountOf("cloud"), Is.EqualTo(1));
            Run(w, 0.6);
            Assert.That(w.Interact.Stats.Strikes, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void 메뚜기_코페시_처치하면_메뚜기_최대_12()
        {
            var s = Arena(2); var w = s.World; var m = w.Monsters[0];
            Equip(w, "locust_khopesh");
            for (int i = 0; i < 6; i++) w.Interact.OnKill(m);
            Assert.That(w.Interact.Objects.Where(o => o.Kind == "swarm" && !o.Dead).Sum(o => o.Size), Is.LessThanOrEqualTo(12));
            Assert.That(w.Interact.CountOf("swarm"), Is.EqualTo(4));
        }

        [Test]
        public void 라의_프리즘_총_세갈래_프리즘_근처면_다섯()
        {
            var s = Arena(6); var w = s.World; var m = w.Monsters[0];
            Equip(w, "ra_prism_gun");
            w.Interact.OnMainHit(m);
            Assert.That(w.Interact.Objects.Count(o => o.Kind == "beam"), Is.EqualTo(3));
            w.Time += 1;
            w.Interact.SpawnPrism("prism_totem", w.Player.X + 1, w.Player.Y, 5, 0.8, 30, 1.5);
            Equip(w, "prism_gloves");
            w.Interact.OnMainHit(m);
            Assert.That(w.Interact.Objects.Count(o => o.Kind == "beam" && o.Born == w.Time), Is.EqualTo(6));
        }

        [Test]
        public void 우박_산탄총_냉기_적에_파편()
        {
            var s = Arena(3); var w = s.World; var m = w.Monsters[0];
            Equip(w, "hail_shotgun");
            w.Interact.OnMainHit(m);
            Assert.That(m.ChillUntil, Is.GreaterThan(w.Time));
            var c0 = w.Cascade.Stats.Cascades;
            w.Interact.OnMainHit(m);
            Assert.That(w.Cascade.Stats.Cascades, Is.GreaterThan(c0));
        }

        [Test]
        public void 피의_강_삼지창_짧은_물결()
        {
            var s = Arena(2); var w = s.World; var m = w.Monsters[0];
            Equip(w, "blood_river_trident");
            for (int i = 0; i < 30 && w.Interact.CountOf("wave") == 0; i++) w.Interact.OnMainHit(m);
            var wv = w.Interact.Objects.Single(o => o.Kind == "wave");
            Assert.That(wv.Len, Is.EqualTo(3));
        }

        [Test]
        public void 폭풍의_눈_투구_흡수와_지속()
        {
            var s = Arena(1); var w = s.World;
            Equip(w, "eye_of_storm_helm");
            var t = w.Interact.SpawnTornado("tornado", w.Player.X, w.Player.Y, new Vec(1, 0), 10, 1, 0, 4, 0, 1);
            Assert.That(w.Interact.AbsorbCap(t), Is.EqualTo(2));
            Assert.That(t.Until - w.Time, Is.EqualTo(5).Within(1e-9));
        }

        [Test]
        public void 피뢰침_외투_낙뢰가_가끔_한번_더()
        {
            var s = Arena(2); var w = s.World; var m = w.Monsters[0];
            Equip(w, "lightning_rod_coat");
            for (int i = 0; i < 20; i++) w.Interact.Strike(m.X, m.Y, 0.5, 10, "thunderbolt", 0);
            Run(w, 0.3);
            Assert.That(w.Interact.Stats.Strikes, Is.GreaterThan(20));
        }

        [Test]
        public void 재앙의_두루마리_쿨타임_감소()
        {
            var s = Arena(1); var w = s.World; var r = s.Ctrl.Runner;
            var cd = r.Cooldown("hailstorm");
            Equip(w, "plague_scroll");
            Assert.That(r.Cooldown("hailstorm"), Is.EqualTo(cd * 0.8).Within(1e-9));
            Assert.That(r.Cooldown("tornado"), Is.EqualTo(GameData.GetSkill("tornado").Cooldown * (1 - w.Player.Stats.CooldownReduction / 100)).Within(1e-9));
        }

        [Test]
        public void 뇌운_장화_구르면_낙뢰_셋()
        {
            var s = Arena(2); var w = s.World;
            Equip(w, "thundercloud_boots");
            w.Interact.OnDash();
            Run(w, 0.5);
            Assert.That(w.Interact.Stats.Strikes, Is.EqualTo(3));
        }

        [Test]
        public void 기름_탄띠_구급_상자에_기름()
        {
            var s = Arena(1); var w = s.World;
            Equip(w, "oil_belt");
            w.Interact.OnPotion();
            Assert.That(w.Interact.CountOf("puddle_oil"), Is.EqualTo(1));
        }

        [Test]
        public void 공허_랜턴_흡수_상한과_당기기()
        {
            var s = Arena(1); var w = s.World; var m = w.Monsters[0];
            Equip(w, "void_lantern");
            var v = w.Interact.SpawnVoid("void_orb", w.Player.Pos, new Vec(w.Player.X + 2, w.Player.Y), 8, 2, 3, 2.2, 100, 10, 10);
            Assert.That(v.Data["maxAbsorb"], Is.EqualTo(15));
            m.X = w.Player.X + 2.2; m.Speed = 0;
            var d0 = JsMath.Hypot(m.X - w.Player.X, m.Y - w.Player.Y);
            Run(w, 0.5);
            Assert.That(m.KnockT > 0 || JsMath.Hypot(m.X - w.Player.X, m.Y - w.Player.Y) < d0, Is.True);
        }

        [Test]
        public void 폭풍_반지_회오리가_구름을_끌어와_슈퍼셀()
        {
            var s = Arena(1); var w = s.World; var p = w.Player;
            Equip(w, "storm_ring");
            w.Interact.SpawnTornado("tornado", p.X + 3, p.Y, new Vec(0, 0), 10, 1, 0, 5, 0, 1);
            var c = w.Interact.SpawnCloud("thundercloud", 10, 5, 1, 4);
            Run(w, 1.2);
            Assert.That(w.Interact.Stats.Rules.ContainsKey("supercell"), Is.True);
        }
    }
}
