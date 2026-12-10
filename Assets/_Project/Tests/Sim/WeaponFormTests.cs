// u0.17.0 무기 100종: 바탕 생성 · 기존 19개 불변 · DPS 띠 · 스킬 id · 고정 특성 실행 · 단계 드랍 · 카드 친화 · 도감 · 저장 호환
using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Sim;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Sim.Tests
{
    public class WeaponFormTests
    {
        [SetUp] public void Init() { Items.ResetUid(); Actor.ResetIds(); }

        static readonly Dictionary<string, (double min, double max, double spd, int w, int h, int sockets)> ORIGINAL = new Dictionary<string, (double, double, double, int, int, int)>
        {
            ["rusty_machete"] = (5, 10, 1.5, 1, 3, 2), ["field_machete"] = (6, 12, 1.4, 1, 3, 3), ["officers_sabre"] = (8, 14, 1.35, 1, 3, 4),
            ["rusty_cleaver"] = (8, 17, 1.1, 2, 3, 4), ["great_cleaver"] = (10, 20, 1.0, 2, 3, 5), ["hand_pick"] = (9, 15, 1.1, 1, 3, 3),
            ["dig_pickaxe"] = (10, 19, 1.0, 2, 3, 4), ["great_pickaxe"] = (13, 24, 0.9, 2, 3, 5), ["crowbar"] = (6, 13, 1.3, 1, 3, 3),
            ["harpoon"] = (8, 15, 1.2, 1, 3, 4), ["whaling_harpoon"] = (10, 19, 1.05, 2, 3, 5), ["six_shooter"] = (4, 9, 1.5, 1, 3, 3),
            ["lever_rifle"] = (6, 12, 1.35, 1, 3, 4), ["double_shotgun"] = (8, 15, 1.2, 2, 3, 5), ["kukri"] = (7, 13, 1.45, 1, 3, 3),
            ["expedition_cleaver"] = (12, 22, 0.95, 2, 3, 5), ["mining_pick"] = (11, 21, 0.95, 2, 3, 4), ["boat_hook"] = (9, 17, 1.15, 2, 3, 4),
            ["flare_pistol"] = (5, 11, 1.45, 1, 3, 3),
        };
        static List<BaseItemDef> Weapons100 => GameData.BASES.Where(b => b.Slot == "weapon").ToList();
        static double S(BaseItemDef b, string k) => b.Stats.First(e => e.Stat == k).Value;

        [Test]
        public void 바탕_100개_25형태_4단계()
        {
            var w = Weapons100;
            Assert.AreEqual(100, w.Count);
            Assert.AreEqual(25, w.Select(b => b.Form).Distinct().Count());
            foreach (var g in w.GroupBy(b => b.Form)) CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4 }, g.Select(b => b.Tier.Value), g.Key);
            Assert.AreEqual(5, w.Select(b => b.WeaponType).Distinct().Count());
            Assert.AreEqual(w.Count, w.Select(b => b.Id).Distinct().Count(), "id 중복");
        }

        [Test]
        public void 기존_19개_id와_수치는_그대로()
        {
            foreach (var kv in ORIGINAL)
            {
                var b = GameData.GetBase(kv.Key);
                Assert.AreEqual(kv.Value.min, S(b, "minDamage"), kv.Key); Assert.AreEqual(kv.Value.max, S(b, "maxDamage"), kv.Key);
                Assert.AreEqual(kv.Value.spd, S(b, "attackSpeed"), 1e-9, kv.Key);
                Assert.AreEqual(kv.Value.w, b.W, kv.Key); Assert.AreEqual(kv.Value.h, b.H, kv.Key); Assert.AreEqual(kv.Value.sockets, b.MaxSockets, kv.Key);
                Assert.NotNull(b.Form, kv.Key);
            }
        }

        [Test]
        public void 같은_계열_단계_DPS는_10퍼센트_안_새_바탕()
        {
            foreach (var g in Weapons100.GroupBy(b => (b.WeaponType, b.Tier)))
            {
                var avg = g.Average(WeaponForms.DpsOf);
                foreach (var b in g.Where(b => !ORIGINAL.ContainsKey(b.Id)))
                    Assert.That(Math.Abs(WeaponForms.DpsOf(b) / avg - 1), Is.LessThanOrEqualTo(0.10), $"{b.Id} {WeaponForms.DpsOf(b):0.0} / 평균 {avg:0.0}");
            }
        }

        [Test]
        public void 단계가_오르면_DPS와_소켓이_오른다()
        {
            foreach (var g in Weapons100.GroupBy(b => b.WeaponType))
            {
                var d = Enumerable.Range(1, 4).Select(t => g.Where(b => b.Tier == t).Average(WeaponForms.DpsOf)).ToList();
                for (int t = 1; t < 4; t++) Assert.Greater(d[t], d[t - 1] * 1.2, $"{g.Key} T{t + 1}");
            }
            foreach (var b in Weapons100.Where(b => !ORIGINAL.ContainsKey(b.Id)))
                Assert.AreEqual(new[] { 2, 3, 4, 5 }[b.Tier.Value - 1] - (b.Hands == 1 ? 1 : 0), b.MaxSockets, b.Id);
        }

        [Test]
        public void 주력과_카드_친화_스킬_id가_모두_있다()
        {
            foreach (var b in Weapons100)
            {
                Assert.IsNotEmpty(b.MainsOverride, b.Id);
                foreach (var k in b.MainsOverride.KeysInOrder()) Assert.AreEqual("main", GameData.GetSkill(k).Kind, $"{b.Id} 주력 {k}");
                foreach (var k in b.CardAffinity) Assert.NotNull(GameData.SKILLS.FirstOrDefault(s => s.Id == k), $"{b.Id} 친화 {k}");
                Assert.NotNull(b.Implicit?.Text, b.Id);
            }
        }

        [Test]
        public void 형태_주력은_형태_후보에서만()
        {
            var rng = new Rng(3);
            foreach (var b in Weapons100)
                for (int i = 0; i < 8; i++) Assert.IsTrue(b.MainsOverride.ContainsKey(Weapons.RollMainSkill(rng, b.WeaponType, null, b.Id)), b.Id);
        }

        [Test]
        public void 손_수는_바탕을_따른다()
        {
            Assert.IsFalse(Weapons.IsTwoHanded(Items.CreateItem("khopesh_t2", "normal")), "케페시 = 벌목도 계열이지만 한 손");
            Assert.IsTrue(Weapons.IsTwoHanded(Items.CreateItem("great_cleaver", "normal")));
            Assert.IsFalse(Weapons.IsTwoHanded(Items.CreateItem("hand_pick", "normal")), "손 곡괭이는 한 손");
        }

        static GameSession Arena(string baseId, int n = 6)
        {
            var profile = Save.DefaultProfile();
            var run = Departure.Depart(profile, out _);
            GlobalRng.Instance.Reseed(5);
            var s = new GameSession(run, profile);
            var w = s.World;
            while (w.Monsters.Count < n) w.Monsters.Add(new Monster(w.Monsters[0].Def, null, 1, 1));
            for (int i = 0; i < w.Monsters.Count; i++)
            {
                var m = w.Monsters[i];
                if (i < n) { m.X = w.Player.X + 1 + i * 0.9; m.Y = w.Player.Y; m.Hp = m.MaxHp = 1e6; m.Dead = false; m.Breakable = null; } else m.Dead = true;
            }
            w.Monsters.RemoveAll(m => m.Dead);
            Departure.EquipWeapon(run, baseId);
            w.RefreshStats();
            return s;
        }

        [Test]
        public void 고정_특성은_엔진에서_실행된다()
        {
            var ons = new HashSet<string> { "main", "kill", "struck", "crit", "block", "nth" };
            var mods = new HashSet<string>(((JObject)Db.Raw("cascade")["mods"]).Properties().Select(p => p.Name));
            int ran = 0;
            foreach (var b in Weapons100.Where(b => b.Implicit?.Mechanic != null))
            {
                var j = b.Implicit.Mechanic;
                Assert.IsTrue(ons.Contains((string)j["on"]), $"{b.Id} on");
                foreach (var m in (JArray)j["mods"]) Assert.IsTrue(mods.Contains((string)m["mod"]), $"{b.Id} mod {(string)m["mod"]}");
                Items.ResetUid(); Actor.ResetIds();
                var s = Arena(b.Id); var w = s.World; var e = w.Cascade;
                Assert.IsTrue(e.Items.Any(x => x.Id == "implicit:" + b.Id), $"{b.Id}: 장착해도 엔진에 없음");
                var it = e.Items.First(x => x.Id == "implicit:" + b.Id); it.Chance = 100;   // 확률은 빼고 실행만 본다
                var on = (string)j["on"];
                for (int k = 0; k < Math.Max(1, it.N); k++) e.OnItemTrigger(on == "nth" ? "main" : on, w.Monsters[0]);
                e.Drain();
                Assert.Greater(e.Stats.Events, 0, $"{b.Id} ({on}): 연쇄가 일어나지 않음");
                ran++;
            }
            Assert.Greater(ran, 60);
        }

        [Test]
        public void 고정_특성_스탯은_능력치에_들어간다()
        {
            var eq = new Equipment(); eq["weapon"] = Items.CreateItem("rifle_t4", "normal");
            var st = StatCalc.ComputeStats(new StatInput { Level = 1, Equipment = eq });
            var eq0 = new Equipment(); eq0["weapon"] = Items.CreateItem("rifle_t1", "normal");
            var st0 = StatCalc.ComputeStats(new StatInput { Level = 1, Equipment = eq0 });
            Assert.Greater(StatCalc.ItemEffects(eq["weapon"]).Where(e => e.Stat == "rangedSkillDamagePct").Sum(e => e.Value), StatCalc.ItemEffects(eq0["weapon"]).Where(e => e.Stat == "rangedSkillDamagePct").Sum(e => e.Value));
            Assert.NotNull(st); Assert.NotNull(st0);
        }

        [Test]
        public void 단계_드랍은_깊이를_따르고_무기_비중은_예전과_같다()
        {
            var rng = new Rng(11); int weapons = 0, n = 6000; var seenT4Boss = false;
            for (int i = 0; i < n; i++)
            {
                var b = WeaponForms.PickBase(rng, 1);
                if (b.Slot == "weapon") { weapons++; Assert.AreEqual(1, b.Tier, $"깊이 1에서 {b.Id}"); }
            }
            Assert.AreEqual(19.0 / 55, weapons / (double)n, 0.03, "무기 비중");
            for (int i = 0; i < 3000; i++) { var b = WeaponForms.PickBase(rng, 1, true); if (b.Tier == 4) seenT4Boss = true; Assert.IsFalse(b.Tier == 2 || b.Tier == 3, "보스 깊이 1: T1·T4만"); }
            Assert.IsTrue(seenT4Boss, "보스는 T4를 떨군다");
            var deep = Enumerable.Range(0, 4000).Select(_ => WeaponForms.PickBase(rng, 5)).Where(b => b.Tier.HasValue).GroupBy(b => b.Tier.Value).ToDictionary(g => g.Key, g => g.Count());
            for (int t = 1; t < 4; t++) Assert.Greater(deep[t], deep[t + 1], $"T{t} > T{t + 1}");
        }

        [Test]
        public void 카드_친화는_친화_스킬을_더_자주_보여준다()
        {
            var st = new BuildState { Skills = new List<string>(), Slots = new List<string> { null, null, null, null }, MainSkill = "bash", Tag = "melee" };
            int Count(List<string> aff)
            {
                st.Affinity = aff; var rng = new Rng(21); int hit = 0;
                for (int i = 0; i < 400; i++)
                    foreach (var c in Progression.RollChoices(rng, st, 3))
                    {
                        var id = Progression.ChoiceInfo(c).SkillId;
                        if (id == "battle_cry" || id == "echo_slash" || id == "kill_haste") hit++;
                    }
                return hit;
            }
            var aff = Count(new List<string> { "battle_cry", "echo_slash", "kill_haste" });
            var none = Count(null);
            Assert.Greater(aff, none * 1.15, $"친화 {aff} / 없음 {none}");
        }

        [Test]
        public void 도감_등록과_보상()
        {
            var p = Save.DefaultProfile(); var gold = p.Gold;
            var rowsBefore = p.Stash.Rows;
            var all = Weapons100;
            Assert.IsNull(WeaponCodex.Discover(p, Items.CreateItem("khaki_coveralls", "normal")), "무기가 아니면 등록 안 함");
            for (int i = 0; i < 25; i++) Assert.NotNull(WeaponCodex.Discover(p, Items.CreateItem(all[i].Id, "normal")));
            Assert.IsNull(WeaponCodex.Discover(p, Items.CreateItem(all[0].Id, "normal")), "두 번째는 무시");
            Assert.AreEqual(25, WeaponCodex.Count(p));
            Assert.AreEqual(rowsBefore + 1, p.Stash.Rows, "10종: 창고 +1줄");
            Assert.AreEqual(gold + 2500, p.Gold, "25종: 골드 한 번");
            for (int i = 25; i < 100; i++) WeaponCodex.Discover(p, Items.CreateItem(all[i].Id, "normal"));
            Assert.Greater(WeaponCodex.GambleDiscountPct(p), 0);
            Assert.IsTrue(WeaponCodex.Unlocked(p, "startWeapon"));
            p.StartWeapon = "kukri_t1"; Assert.AreEqual("kukri_t1", WeaponCodex.StartWeapon(p));
            p.StartWeapon = "kukri_t4"; Assert.IsNull(WeaponCodex.StartWeapon(p), "T1만 시작 무기");
            Assert.NotNull(WeaponCodex.Title(p));
        }

        [Test]
        public void 저장_호환_u0_16_0_세이브는_그대로_읽힌다()
        {
            // u0.16.0 모양: weapons·startWeapon 키 없음, 기존 무기 바탕
            var p = Save.DefaultProfile();
            p.Stash.Place(Items.CreateItem("six_shooter", "normal"), 0, 0);
            p.Loadout["weapon"] = Items.CreateItem("officers_sabre", "normal");
            var j = Save.ToSaved(p);
            Assert.IsNull(j["weapons"], "빈 도감은 저장하지 않는다 (예전 모양)");
            j.Remove("startWeapon");
            var q = Save.FromSaved((JObject)j.DeepClone());
            Assert.AreEqual("officers_sabre", ((EquipItem)q.Loadout["weapon"]).BaseId);
            Assert.AreEqual(GameData.GetBase("officers_sabre").Stats.Count, StatCalc.BaseStats((EquipItem)q.Loadout["weapon"]).Count);
            Assert.IsEmpty(q.Weapons);
            q.Weapons.Add("kukri"); q.StartWeapon = "kukri_t1";
            var r = Save.FromSaved(Save.ToSaved(q));
            CollectionAssert.AreEqual(new[] { "kukri" }, r.Weapons); Assert.AreEqual("kukri_t1", r.StartWeapon);
        }
    }
}
