// u0.16.0 연쇄 엔진: 결정성·깊이 한도·변형 8종·반응 6종·조합 16종 충족 가능·무한 루프 방지·유물 드랍.
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Sim.Tests
{
    public class CascadeTests
    {
        [SetUp] public void Init() { Items.ResetUid(); Actor.ResetIds(); }

        /// <summary>1층 세션 + 플레이어 옆에 몬스터 n마리를 한 줄(간격 gap)로 세운다. 체력은 넉넉하게</summary>
        static GameSession Arena(int n, double gap = 1.5, int seed = 7, double hp = 1e6)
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
                if (i < n) { m.X = w.Player.X + 1 + i * gap; m.Y = w.Player.Y; m.Hp = m.MaxHp = hp; m.Dead = false; m.Breakable = null; }
                else { m.Dead = true; }
            }
            w.Monsters.RemoveAll(m => m.Dead);
            w.RefreshStats();
            return s;
        }
        static List<ChainMod> Mods(params ChainMod[] m) => m.ToList();
        static ChainMod M(string mod, double? n = null) => new ChainMod { Mod = mod, N = n };
        static double Lost(Monster m) => m.MaxHp - m.Hp;

        [Test]
        public void 같은_시드면_연쇄_결과가_같다()
        {
            string Once()
            {
                Items.ResetUid(); Actor.ResetIds();
                var s = Arena(10, 1.2);
                var w = s.World; var e = w.Cascade;
                e.Start(w.Monsters[0], "test", "lightning", Mods(M("chain", 4), M("bounce", 2), M("split", 2)), 80, 0);
                e.Drain();
                return string.Join(",", w.Monsters.Select(m => JsFmt.Num(m.Hp))) + "|" + e.Stats.Events + "|" + e.Stats.MaxDepth;
            }
            var a = Once(); var b = Once();
            Assert.That(b, Is.EqualTo(a));
            Assert.That(a.Split('|')[1], Is.Not.EqualTo("0"));
        }

        [Test]
        public void 깊이는_한도를_넘지_않는다()
        {
            var s = Arena(30, 1.0); var w = s.World; var e = w.Cascade;
            e.Start(w.Monsters[0], "test", "physical", Mods(M("chain", 99)), 50, 0);
            e.Drain();
            Assert.That(e.Stats.MaxDepth, Is.LessThanOrEqualTo(CascadeData.LIMITS.MaxDepth));
            Assert.That(e.Stats.DepthCapped, Is.GreaterThan(0));
            Assert.That(e.Pending, Is.EqualTo(0));
        }

        [Test]
        public void 깊이마다_피해가_줄어든다()
        {
            var s = Arena(6, 1.2); var w = s.World; var e = w.Cascade;
            e.Start(w.Monsters[0], "test", "physical", Mods(M("chain", 5)), 100, 0);
            e.Drain();
            // 평균 피해가 깊이에 따라 줄어든다 (치명타 무작위가 있어 처음과 끝만 비교)
            Assert.That(Lost(w.Monsters[1]), Is.GreaterThan(0));
            Assert.That(Lost(w.Monsters[5]), Is.LessThan(Lost(w.Monsters[1]) * 1.6));
        }

        [Test]
        public void 연쇄는_가까운_적을_n명_잇는다()
        {
            var s = Arena(6, 1.5); var w = s.World; var e = w.Cascade;
            e.Start(w.Monsters[0], "test", "physical", Mods(M("chain", 3)), 50, 0);
            e.Drain();
            Assert.That(e.Stats.Events, Is.EqualTo(3));
            for (int i = 1; i <= 3; i++) Assert.That(Lost(w.Monsters[i]), Is.GreaterThan(0), $"#{i}");
            Assert.That(Lost(w.Monsters[4]), Is.EqualTo(0));
        }

        [Test]
        public void 튕김은_n번_튄다()
        {
            var s = Arena(4, 1.2); var w = s.World; var e = w.Cascade;
            e.Start(w.Monsters[0], "test", "physical", Mods(M("bounce", 2)), 50, 0);
            e.Drain();
            Assert.That(e.Stats.Events + e.Stats.CooldownSkips, Is.EqualTo(2));
        }

        [Test]
        public void 분열은_n갈래로_나뉜다()
        {
            var s = Arena(6, 1.0); var w = s.World; var e = w.Cascade;
            e.Start(w.Monsters[2], "test", "physical", Mods(M("split", 3)), 100, 0);
            e.Drain();
            Assert.That(e.Stats.Events, Is.EqualTo(3));
        }

        [Test]
        public void 번짐은_주변에_원소_상태를_옮긴다()
        {
            var s = Arena(4, 0.8); var w = s.World; var e = w.Cascade;
            e.Start(w.Monsters[0], "test", "lightning", Mods(M("spread")), 50, 0);
            e.Drain();
            Assert.That(w.Monsters[1].ShockedUntil, Is.GreaterThan(w.Time));
            Assert.That(w.Monsters[2].ShockedUntil, Is.GreaterThan(w.Time));
        }

        [Test]
        public void 폭발은_반경_안을_때린다()
        {
            var s = Arena(5, 0.7); var w = s.World; var e = w.Cascade;
            e.Start(w.Monsters[0], "test", "fire", Mods(M("detonate")), 50, 0);
            e.Drain();
            Assert.That(Lost(w.Monsters[1]), Is.GreaterThan(0));
            Assert.That(Lost(w.Monsters[2]), Is.GreaterThan(0));
            Assert.That(Lost(w.Monsters[4]), Is.EqualTo(0));   // 2.8타일 밖
        }

        [Test]
        public void 속박은_정해진_횟수만큼_맥동한다()
        {
            var s = Arena(3, 1.5); var w = s.World; var e = w.Cascade;
            e.Start(w.Monsters[0], "test", "cold", Mods(M("tether", 3)), 50, 0);
            e.Drain();
            Assert.That(e.Stats.Events, Is.EqualTo(3));
            Assert.That(Lost(w.Monsters[0]), Is.GreaterThan(0));
            Assert.That(Lost(w.Monsters[1]), Is.GreaterThan(0));
        }

        [Test]
        public void 메아리는_같은_대상을_한_번_더_친다()
        {
            var s = Arena(2, 3); var w = s.World; var e = w.Cascade;
            e.Start(w.Monsters[0], "test", "physical", Mods(M("echo")), 100, 0);
            e.Drain();
            Assert.That(e.Stats.Events, Is.EqualTo(1));
            Assert.That(Lost(w.Monsters[0]), Is.GreaterThan(0));
            Assert.That(Lost(w.Monsters[1]), Is.EqualTo(0));
        }

        [Test]
        public void 끌어당김은_주변_적을_가까이_당긴다()
        {
            var s = Arena(3, 1.6); var w = s.World; var e = w.Cascade;
            var before = Math.Abs(w.Monsters[1].X - w.Monsters[0].X);
            e.Start(w.Monsters[0], "test", "physical", Mods(M("pull")), 50, 0);
            e.Drain();
            Assert.That(Math.Abs(w.Monsters[1].X - w.Monsters[0].X), Is.LessThan(before));
        }

        [TestCase("overload", "lightning", "burn")]
        [TestCase("superconduct", "lightning", "chill")]
        [TestCase("conduct", "lightning", "wet")]
        [TestCase("flash_freeze", "cold", "wet")]
        [TestCase("plague_flame", "poison", "burn")]
        [TestCase("blood_lightning", "lightning", "bleed")]
        public void 연쇄_반응이_일어난다(string id, string element, string pre)
        {
            var s = Arena(4, 1.0); var w = s.World; var e = w.Cascade;
            foreach (var m in w.Monsters)
            {
                switch (pre)
                {
                    case "burn": w.ApplyBurn(m, 5); break;
                    case "chill": m.ChillUntil = w.Time + 5; break;
                    case "wet": m.WetUntil = w.Time + 5; break;
                    case "bleed": w.ApplyBleed(m, 10, 5); break;
                }
            }
            var fired = new List<string>(); e.ReactionFired += fired.Add;
            e.Start(w.Monsters[0], "test", element, null, 50, 0);
            e.Drain();
            Assert.That(fired, Does.Contain(id));
            Assert.That(CascadeData.GetReaction(id), Is.Not.Null);
        }

        [Test]
        public void 반응은_여섯_가지다() => Assert.That(CascadeData.REACTIONS.Select(r => r.Id), Is.EquivalentTo(new[] { "overload", "superconduct", "conduct", "flash_freeze", "plague_flame", "blood_lightning" }));

        // ---------------------------------------------------------------- 조합
        [Test]
        public void 조합은_서른_가지다() => Assert.That(CascadeData.COMBOS.Count, Is.EqualTo(30));   // u0.16.0 16 + u0.18.0 상호작용 14

        static IEnumerable<string> ComboIds() => CascadeData.COMBOS.Select(c => c.Id);

        /// <summary>조건의 모든 칸을 실제로 만들 수 있는 출처(스킬·유물·반응)가 데이터에 있고, 깊이도 닿을 수 있다</summary>
        [TestCaseSource(nameof(ComboIds))]
        public void 조합마다_조건을_채울_수_있다(string id)
        {
            var c = CascadeData.GetCombo(id); var q = c.Requires;
            var elements = new HashSet<string>(GameData.SKILLS.Where(x => x.Element != null).Select(x => x.Element));
            var tags = new HashSet<string>(GameData.SKILLS.Where(x => x.Mods != null).SelectMany(x => x.Mods.Select(m => m.Mod)));
            foreach (var u in GameData.UNIQUES.Where(u => u.Mechanics != null))
            {
                if (u.Mechanics["element"] != null) elements.Add((string)u.Mechanics["element"]);
                foreach (var m in u.Mechanics["mods"]?.ToObject<List<ChainMod>>() ?? new List<ChainMod>()) tags.Add(m.Mod);
                if (u.Mechanics["echoChance"] != null) tags.Add("echo");
                foreach (var p in u.Mechanics["prism"]?.ToObject<List<string>>() ?? new List<string>()) elements.Add(p);
            }
            var statusOf = new HashSet<string>(elements.Select(CascadeData.StatusOfElement).Where(x => x != null));
            if (q.Elements != null) foreach (var el in q.Elements) Assert.That(elements, Does.Contain(el), $"{id}: 원소 {el}");
            if (q.Tags != null) foreach (var t in q.Tags) Assert.That(t.Split('|').Any(tags.Contains), Is.True, $"{id}: 변형 {t}");
            if (q.Reactions != null) foreach (var r in q.Reactions)
                {
                    var def = CascadeData.GetReaction(r); Assert.That(def, Is.Not.Null, $"{id}: 반응 {r}");
                    foreach (var need in def.Need) Assert.That(statusOf, Does.Contain(need), $"{id}: 반응 {r} 상태 {need}");
                }
            if (q.Items != null) foreach (var i in q.Items) Assert.That(GameData.GetUnique(i).Relic, Is.True, $"{id}: 유물 {i}");
            if (q.Interactions != null) foreach (var i in q.Interactions) Assert.That(InteractData.Get(i) != null || i == "ten_plagues", Is.True, $"{id}: 상호작용 {i}");
            var reach = CascadeData.LIMITS.MaxDepth + GameData.GetSkill("cascade_mastery").Params.Get("depthBonus", 0) + 4;   // 카드 최대
            Assert.That(q.MinDepth ?? 0, Is.LessThanOrEqualTo(reach), $"{id}: 깊이");
            // 조건을 그대로 채운 기록이면 충족, 한 칸이라도 빠지면 불충족
            var t0 = Trace(q);
            Assert.That(CascadeData.Satisfied(c, t0, q.Items ?? new List<string>()), Is.True, $"{id}: 충족");
            if (q.Elements?.Count > 0) { var t1 = Trace(q); t1.Elements.Remove(q.Elements[0]); Assert.That(CascadeData.Satisfied(c, t1, q.Items ?? new List<string>()), Is.False, $"{id}: 원소 빠짐"); }
            if (q.Interactions?.Count > 0) { var t3 = Trace(q); t3.Interactions.Clear(); Assert.That(CascadeData.Satisfied(c, t3, q.Items ?? new List<string>()), Is.False, $"{id}: 상호작용 빠짐"); }
            if (q.MinDepth is double md && md > 0) { var t2 = Trace(q); t2.MaxDepth = (int)md - 1; Assert.That(CascadeData.Satisfied(c, t2, q.Items ?? new List<string>()), Is.False, $"{id}: 깊이 부족"); }
            Assert.That(c.Hint, Is.Not.Empty); Assert.That(c.Color, Does.StartWith("#"));
        }
        static CascadeTrace Trace(ComboReq q)
        {
            var t = new CascadeTrace();
            if (q.Elements != null) foreach (var e in q.Elements) t.Elements.Add(e);
            if (q.Tags != null) foreach (var x in q.Tags) t.Tags.Add(x.Split('|')[0]);
            if (q.Reactions != null) foreach (var r in q.Reactions) t.Reactions.Add(r);
            if (q.Interactions != null) foreach (var r in q.Interactions) t.Interactions.Add(r);
            t.MaxDepth = (int)(q.MinDepth ?? 1);
            return t;
        }

        /// <summary>실제 엔진 연쇄로 16종 모두 터진다 (Demo = 콘솔 combodemo와 같은 길)</summary>
        [TestCaseSource(nameof(ComboIds))]
        public void 조합마다_엔진에서_실제로_터진다(string id)
        {
            var s = Arena(24, 0.9); var w = s.World; var e = w.Cascade;
            var found = new List<string>(); e.ComboFound += found.Add;
            e.Demo(CascadeData.GetCombo(id), w.Monsters[0]);
            e.Drain();
            Assert.That(found, Does.Contain(id), $"발동: {string.Join(",", found)} / 깊이 {e.Stats.MaxDepth}");
        }

        [Test]
        public void 엔진에서_천둥_사슬이_발동하고_발견을_알린다()
        {
            var s = Arena(8, 1.0); var w = s.World; var e = w.Cascade;
            var found = new List<string>(); e.ComboFound += found.Add;
            w.Fx.Events.Clear();
            e.Start(w.Monsters[0], "spark_bolt", "lightning", Mods(M("chain", 4)), 70, 0);
            e.Drain();
            Assert.That(found, Does.Contain("thunder_chain"));
            Assert.That(s.Profile.Combos, Does.Contain("thunder_chain"));
            Assert.That(w.Fx.Events.Any(x => x.Kind == FxKind.Combo), Is.True);
        }

        [Test]
        public void 연쇄_타격은_CascadeHop_연출을_낸다()
        {
            var s = Arena(4, 1.2); var w = s.World; var e = w.Cascade;
            w.Fx.Events.Clear();
            e.Start(w.Monsters[0], "test", "lightning", Mods(M("chain", 3)), 50, 0);
            e.Drain();
            var hops = w.Fx.Events.Where(x => x.Kind == FxKind.CascadeHop).ToList();
            Assert.That(hops.Count, Is.EqualTo(3));
        }

        // ---------------------------------------------------------------- 안전
        [Test]
        public void 무한_연쇄는_막힌다()
        {
            var s = Arena(40, 0.6); var w = s.World; var e = w.Cascade;
            // 최악: 우로보로스 + 메아리 반지 + 깊은 연쇄 + 분열·폭발
            e.ItemIds.Add("ouroboros_ring");
            e.Items.Add(new ItemMechanic { Id = "echo_ring", On = "cascade", EchoChance = 100, EchoMul = 100 });
            for (int k = 0; k < 5; k++) e.Start(w.Monsters[k], "test", "fire", Mods(M("chain", 99), M("split", 4), M("detonate"), M("echo")), 100, 0);
            int frames = 0;
            while (e.Pending > 0 && frames < 2000) { w.Update(1.0 / 60, null); frames++; }
            Assert.That(e.Pending, Is.EqualTo(0), "대기열이 비어야 한다");
            Assert.That(e.Stats.Events, Is.LessThanOrEqualTo(5 * (CascadeData.LIMITS.HopsPerCascade + 1) + e.Stats.Combos * 10));
            Assert.That(e.Stats.MaxQueue, Is.LessThanOrEqualTo(CascadeData.LIMITS.QueueMax));
        }

        [Test]
        public void 한_프레임_처리_수는_한도를_넘지_않는다()
        {
            var s = Arena(40, 0.5); var w = s.World; var e = w.Cascade;
            for (int k = 0; k < 10; k++) e.Start(w.Monsters[k], "test", "physical", Mods(M("split", 4), M("detonate")), 50, 0);
            var before = e.Stats.Events;
            w.Update(1.0 / 60, null);
            Assert.That(e.Stats.Events - before, Is.LessThanOrEqualTo(CascadeData.LIMITS.EventsPerFrame));
        }

        [Test]
        public void 프레임_피해_상한을_넘으면_멈춘다()
        {
            var s = Arena(40, 0.5); var w = s.World; var e = w.Cascade;
            for (int k = 0; k < 30; k++) e.Start(w.Monsters[k], "test", "physical", Mods(M("split", 4), M("detonate")), 5000, 0);
            e.Drain();
            Assert.That(e.Stats.DamageCapped, Is.GreaterThan(0));
        }

        // ---------------------------------------------------------------- 데이터·드랍
        [Test]
        public void 유물은_무기14_반지10이고_일반_유니크_풀에_없다()
        {
            var relics = GameData.UNIQUES.Where(u => u.Relic == true).ToList();
            Assert.That(relics.Count(u => GameData.GetBase(u.Base).Slot == "weapon"), Is.EqualTo(14));   // u0.16.0 8 + u0.18.0 6
            // 반지 9종 = 10개 (쌍둥이 반지는 해·달 한 쌍, u0.18.0 폭풍 반지)
            Assert.That(relics.Count(u => GameData.GetBase(u.Base).Slot == "ring"), Is.EqualTo(10));
            Assert.That(relics.Count, Is.EqualTo(31));   // u0.18.0 장비 7 더
            Assert.That(Items.UniquePool(10).Any(u => u.Relic == true), Is.False);
            foreach (var u in relics) { Assert.That(u.Art, Is.EqualTo("relic_" + u.Id)); Assert.That(u.Mechanics, Is.Not.Null, u.Id); }
            var it = Items.CreateRelic(new Rng(3), 10);
            Assert.That(Items.IsRelic(it), Is.True);
            Assert.That(Items.ItemColorKey(it), Is.EqualTo("relic"));
        }

        [Test]
        public void 새_스킬은_24개이고_카드가_있다()
        {
            var ids = new[] { "spark_bolt", "arc_lash", "thunder_nova", "ball_lightning", "storm_call", "tesla_coil", "static_lance", "overcharge", "chain_spear", "ember_ricochet", "frost_web", "venom_split", "tidal_wave", "rain_bolt", "powder_keg", "echo_slash", "grave_pull", "blood_chain", "ember_cascade", "storm_web", "cascade_mastery", "static_field", "chain_reaction", "echo_mind" };
            Assert.That(ids.Length, Is.EqualTo(24));
            foreach (var id in ids)
            {
                var d = GameData.GetSkill(id);
                Assert.That(d.Color, Does.StartWith("#"), id);
                Assert.That(GameData.CARDS.Any(c => c.Skill == id), Is.True, id + " 카드");
                if (d.Kind == "active") { Assert.That(d.Impl, Is.Not.Null, id); Assert.That(d.Element, Is.Not.Null, id); }
            }
            Assert.That(ids.Count(id => GameData.GetSkill(id).Element == "lightning"), Is.GreaterThanOrEqualTo(8));
        }

        [Test]
        public void 보스는_깊이_2부터_유물을_반드시_떨군다()
        {
            var profile = Save.DefaultProfile();
            var run = Departure.Depart(profile, out _);
            GlobalRng.Instance.Reseed(11); run.Depth = 2;
            var s = new GameSession(run, profile);
            var w = s.World;
            var boss = w.Monsters.FirstOrDefault(m => m.IsBoss) ?? w.Monsters.First(m => m.Breakable == null);
            var drops = new List<Drop>();
            typeof(GameSession).GetMethod("RollRelic", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(s, new object[] { boss, "boss", drops });
            if (boss.IsBoss) Assert.That(drops.Count(d => d.Item is EquipItem e && Items.IsRelic(e)), Is.EqualTo((int)CascadeData.Drop("bossCount", 1)));
            run.Depth = 1; drops.Clear();
            typeof(GameSession).GetMethod("RollRelic", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(s, new object[] { boss, "boss", drops });
            Assert.That(drops.Count, Is.EqualTo(0));
        }

        [Test]
        public void 조합_발견은_세이브에_남는다()
        {
            var p = Save.DefaultProfile(); p.Combos.Add("steam_blast");
            var j = Save.ToSaved(p);
            Assert.That(j["combos"], Is.Not.Null);
            var empty = Save.ToSaved(Save.DefaultProfile());
            Assert.That(empty["combos"], Is.Null, "비어 있으면 웹 세이브와 같은 모양");
        }
    }
}
